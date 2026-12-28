using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Anomalies;
using PulseWatch.Application.Options;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;
using PulseWatch.Domain.Telemetry;

namespace PulseWatch.Application.Services;

public sealed class AnomalyDetectionService : IAnomalyDetectionService
{
    private const string MetricName = "AvgResponseMs";
    private readonly IMonitoredEndpointRepository _endpoints;
    private readonly IMetricBucketRepository _buckets;
    private readonly IModelRunRepository _modelRuns;
    private readonly IAnomalyEventRepository _anomalies;
    private readonly IResponseTimeSpikeDetector _detector;
    private readonly IModelArtifactStore _artifacts;
    private readonly ResponseTimeAnomalyDetectionOptions _options;
    private readonly ILogger<AnomalyDetectionService> _logger;

    public AnomalyDetectionService(
        IMonitoredEndpointRepository endpoints,
        IMetricBucketRepository buckets,
        IModelRunRepository modelRuns,
        IAnomalyEventRepository anomalies,
        IResponseTimeSpikeDetector detector,
        IModelArtifactStore artifacts,
        IOptions<ResponseTimeAnomalyDetectionOptions> options,
        ILogger<AnomalyDetectionService> logger)
    {
        _endpoints = endpoints;
        _buckets = buckets;
        _modelRuns = modelRuns;
        _anomalies = anomalies;
        _detector = detector;
        _artifacts = artifacts;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AnomalyDetectionRunDto> DetectResponseTimeAsync(
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await _endpoints.GetByIdAsync(endpointId, cancellationToken)
            ?? throw new NotFoundException("The endpoint was not found.");

        if (!_options.Enabled)
        {
            throw new ValidationException(["Response-time anomaly detection is disabled."]);
        }

        var toUtc = DateTime.UtcNow.AddMinutes(1);
        var fromUtc = toUtc.AddMinutes(-Math.Max(_options.LookbackMinutes, _options.MinimumObservations));
        var buckets = await _buckets.ListRangeAsync(endpoint.Id, fromUtc, toUtc, cancellationToken);
        var points = buckets
            .OrderBy(bucket => bucket.BucketTime)
            .Select(bucket => new TimeSeriesPoint
            {
                TimestampUtc = bucket.BucketTime,
                Value = (float)bucket.AvgResponseMs
            })
            .ToList();

        var segments = TimeSeriesPreparation.SplitContiguousMinutes(points);
        var usable = segments
            .Where(segment => segment.Points.Count >= _options.MinimumObservations)
            .OrderByDescending(segment => segment.Points.Count)
            .FirstOrDefault();

        if (usable is null)
        {
            throw new ValidationException(
            [
                $"Not enough contiguous response-time observations for endpoint {endpoint.Name}. Missing intervals are not filled with zeros."
            ]);
        }

        var chronological = usable.Points
            .Select(point => new ResponseTimePoint { TimestampUtc = point.TimestampUtc, Value = point.Value })
            .ToList();

        var active = await _modelRuns.GetActiveAsync(ModelTypes.ResponseTimeAnomaly, endpoint.Id, cancellationToken);
        byte[]? existingState = null;
        DateTime? lastProcessed = null;

        if (active?.ModelPath is not null)
        {
            existingState = await _artifacts.LoadAsync(_artifacts.GetStatePath(endpoint.Id, active.ModelVersion), cancellationToken);
            lastProcessed = TryReadLastObservation(active.EvaluationMetrics);
        }

        var continuing = existingState is not null && lastProcessed is not null;
        var scoringPoints = continuing
            ? chronological.Where(point => point.TimestampUtc > lastProcessed!.Value).ToList()
            : chronological;

        if (continuing && scoringPoints.Count == 0 && active is not null)
        {
            return MapRun(active, chronological.Count, 0);
        }

        var startedAt = DateTime.UtcNow;
        var version = await _modelRuns.GetNextVersionAsync(ModelTypes.ResponseTimeAnomaly, endpoint.Id, cancellationToken);
        var modelRun = new ModelRun
        {
            Id = Guid.NewGuid(),
            ModelType = ModelTypes.ResponseTimeAnomaly,
            ModelVersion = version,
            TrainingStartedAt = startedAt,
            Status = ModelRunStatuses.Training,
            IsActive = false,
            EndpointId = endpoint.Id,
            CreatedAt = startedAt,
            EvaluationMetrics = JsonSerializer.Serialize(_options)
        };

        await _modelRuns.InsertAsync(modelRun, cancellationToken);

        try
        {
            var output = continuing
                ? _detector.Detect(scoringPoints, _options, existingState)
                : _detector.Detect(chronological, _options, existingStateArtifact: null);

            var modelPath = _artifacts.GetModelPath(endpoint.Id, version);
            var statePath = _artifacts.GetStatePath(endpoint.Id, version);
            var modelArtifact = output.ModelArtifact;
            if (continuing && modelArtifact.Length == 0 && active is not null)
            {
                modelArtifact = await _artifacts.LoadAsync(_artifacts.GetModelPath(endpoint.Id, active.ModelVersion), cancellationToken)
                    ?? output.StateArtifact;
            }

            await _artifacts.SaveAsync(modelPath, modelArtifact, cancellationToken);
            await _artifacts.SaveAsync(statePath, output.StateArtifact, cancellationToken);

            var anomalyCount = 0;
            foreach (var result in output.Results.Where(item => item.IsAnomaly))
            {
                if (await _anomalies.ExistsAsync(endpoint.Id, result.TimestampUtc, MetricName, DetectionSources.MlModel, cancellationToken))
                {
                    continue;
                }

                await _anomalies.InsertAsync(new AnomalyEvent
                {
                    Id = Guid.NewGuid(),
                    EndpointId = endpoint.Id,
                    ModelRunId = modelRun.Id,
                    DetectedAt = DateTime.UtcNow,
                    ObservationTime = result.TimestampUtc,
                    MetricName = MetricName,
                    ObservedValue = result.ObservedValue,
                    AnomalyScore = result.RawScore,
                    Severity = ResolveSeverity(result.PValue),
                    Description = $"SSA spike detected. P-value={result.PValue:0.######}. Score is not a probability of failure.",
                    Status = "Open",
                    DetectionSource = DetectionSources.MlModel,
                    ModelVersion = version
                }, cancellationToken);
                anomalyCount++;
            }

            await _modelRuns.DeactivateActiveAsync(ModelTypes.ResponseTimeAnomaly, endpoint.Id, cancellationToken);

            modelRun.ModelPath = statePath;
            modelRun.TrainingCompletedAt = DateTime.UtcNow;
            modelRun.TrainingRecordCount = output.TrainingRecordCount == 0 ? chronological.Count : output.TrainingRecordCount;
            modelRun.Status = ModelRunStatuses.Succeeded;
            modelRun.IsActive = true;
            modelRun.EvaluationMetrics = JsonSerializer.Serialize(new
            {
                configuration = _options,
                lastObservationTimeUtc = output.LastObservationTimeUtc,
                observationCount = chronological.Count,
                gapCount = segments.Sum(segment => segment.GapCountBefore),
                anomalyCount
            });
            await _modelRuns.UpdateAsync(modelRun, cancellationToken);

            _logger.LogInformation(
                "Response-time detection completed for endpoint {EndpointId}. Version={ModelVersion}, Observations={ObservationCount}, Anomalies={AnomalyCount}",
                endpoint.Id,
                version,
                chronological.Count,
                anomalyCount);

            return MapRun(modelRun, chronological.Count, anomalyCount);
        }
        catch (Exception ex)
        {
            modelRun.Status = ModelRunStatuses.Failed;
            modelRun.TrainingCompletedAt = DateTime.UtcNow;
            modelRun.IsActive = false;
            await _modelRuns.UpdateAsync(modelRun, cancellationToken);
            _logger.LogError(ex, "Response-time detection failed for endpoint {EndpointId}", endpoint.Id);
            throw;
        }
    }

    public async Task<IReadOnlyList<AnomalyEventDto>> ListRecentAsync(
        Guid? endpointId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await _anomalies.ListRecentAsync(endpointId, Math.Clamp(take, 1, 200), cancellationToken);
        return rows.Select(row => new AnomalyEventDto
        {
            Id = row.Id,
            EndpointId = row.EndpointId,
            DetectedAt = DateTime.SpecifyKind(row.DetectedAt, DateTimeKind.Utc),
            ObservationTime = DateTime.SpecifyKind(row.ObservationTime, DateTimeKind.Utc),
            MetricName = row.MetricName,
            ObservedValue = row.ObservedValue,
            AnomalyScore = row.AnomalyScore,
            Severity = row.Severity,
            ModelVersion = row.ModelVersion,
            Status = row.Status
        }).ToList();
    }

    private string ResolveSeverity(double pValue)
    {
        if (pValue <= _options.HighSeverityPValue)
        {
            return "High";
        }

        if (pValue <= _options.MediumSeverityPValue)
        {
            return "Medium";
        }

        return "Low";
    }

    private static DateTime? TryReadLastObservation(string? evaluationMetrics)
    {
        if (string.IsNullOrWhiteSpace(evaluationMetrics))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(evaluationMetrics);
            if (document.RootElement.TryGetProperty("lastObservationTimeUtc", out var value)
                && value.ValueKind == JsonValueKind.String
                && DateTime.TryParse(value.GetString(), out var parsed))
            {
                return DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static AnomalyDetectionRunDto MapRun(ModelRun modelRun, int observationCount, int anomalyCount) => new()
    {
        ModelRunId = modelRun.Id,
        EndpointId = modelRun.EndpointId ?? Guid.Empty,
        ModelType = modelRun.ModelType,
        ModelVersion = modelRun.ModelVersion,
        Status = modelRun.Status,
        TrainingRecordCount = modelRun.TrainingRecordCount ?? 0,
        ObservationCount = observationCount,
        AnomalyCount = anomalyCount,
        TrainingStartedAt = DateTime.SpecifyKind(modelRun.TrainingStartedAt, DateTimeKind.Utc),
        TrainingCompletedAt = modelRun.TrainingCompletedAt is null
            ? null
            : DateTime.SpecifyKind(modelRun.TrainingCompletedAt.Value, DateTimeKind.Utc)
    };
}
