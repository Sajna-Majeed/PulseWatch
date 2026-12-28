using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Forecasts;
using PulseWatch.Application.Options;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;
using PulseWatch.Domain.Models;
using PulseWatch.Domain.Telemetry;

namespace PulseWatch.Application.Services;

public sealed class TrafficForecastService : ITrafficForecastService
{
    private readonly IMonitoredEndpointRepository _endpoints;
    private readonly IMetricBucketRepository _buckets;
    private readonly IModelRunRepository _modelRuns;
    private readonly IForecastResultRepository _forecasts;
    private readonly ITrafficForecaster _forecaster;
    private readonly IModelArtifactStore _artifacts;
    private readonly TrafficForecastingOptions _options;
    private readonly ILogger<TrafficForecastService> _logger;

    public TrafficForecastService(
        IMonitoredEndpointRepository endpoints,
        IMetricBucketRepository buckets,
        IModelRunRepository modelRuns,
        IForecastResultRepository forecasts,
        ITrafficForecaster forecaster,
        IModelArtifactStore artifacts,
        IOptions<TrafficForecastingOptions> options,
        ILogger<TrafficForecastService> logger)
    {
        _endpoints = endpoints;
        _buckets = buckets;
        _modelRuns = modelRuns;
        _forecasts = forecasts;
        _forecaster = forecaster;
        _artifacts = artifacts;
        _options = options.Value;
        _logger = logger;
    }

    public Task<TrafficForecastRunDto> TrainAndForecastAsync(
        Guid endpointId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(endpointId, queuedRun: null, cancellationToken);

    public async Task<TrafficForecastRunDto> TrainQueuedAsync(
        Guid modelRunId,
        CancellationToken cancellationToken = default)
    {
        var queuedRun = await _modelRuns.GetByIdAsync(modelRunId, cancellationToken)
            ?? throw new NotFoundException("The training job was not found.");

        if (queuedRun.EndpointId is null || queuedRun.ModelType != ModelTypes.TrafficForecast)
        {
            throw new ValidationException(["The training job is not a traffic forecasting job."]);
        }

        return await ExecuteAsync(queuedRun.EndpointId.Value, queuedRun, cancellationToken);
    }

    private async Task<TrafficForecastRunDto> ExecuteAsync(
        Guid endpointId,
        ModelRun? queuedRun,
        CancellationToken cancellationToken)
    {
        var endpoint = await _endpoints.GetByIdAsync(endpointId, cancellationToken)
            ?? throw new NotFoundException("The endpoint was not found.");

        if (!_options.Enabled)
        {
            throw new ValidationException(["Traffic forecasting is disabled."]);
        }

        ValidateOptions();

        var toUtc = DateTime.UtcNow.AddMinutes(1);
        var fromUtc = toUtc.AddMinutes(-Math.Max(_options.LookbackMinutes, _options.MinimumObservations));
        var buckets = await _buckets.ListRangeAsync(endpoint.Id, fromUtc, toUtc, cancellationToken);
        var points = buckets
            .Select(bucket => new TimeSeriesPoint
            {
                TimestampUtc = bucket.BucketTime,
                Value = bucket.RequestCount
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
                $"Not enough contiguous request-count observations for endpoint {endpoint.Name}. Missing intervals are not filled with zeros."
            ]);
        }

        var chronological = usable.Points
            .Select(point => new TrafficPoint { TimestampUtc = point.TimestampUtc, RequestCount = point.Value })
            .ToList();

        var startedAt = DateTime.UtcNow;
        var version = queuedRun?.ModelVersion
            ?? await _modelRuns.GetNextVersionAsync(ModelTypes.TrafficForecast, endpoint.Id, cancellationToken);
        var modelRun = queuedRun ?? new ModelRun
        {
            Id = Guid.NewGuid(),
            ModelType = ModelTypes.TrafficForecast,
            ModelVersion = version,
            TrainingStartedAt = startedAt,
            Status = ModelRunStatuses.Training,
            IsActive = false,
            EndpointId = endpoint.Id,
            CreatedAt = startedAt,
            EvaluationMetrics = JsonSerializer.Serialize(_options)
        };

        if (queuedRun is null)
        {
            await _modelRuns.InsertAsync(modelRun, cancellationToken);
        }

        try
        {
            var evaluation = EvaluateHoldout(usable.Points);
            var production = _forecaster.TrainAndForecast(chronological, _options, _options.Horizon);
            var modelPath = _artifacts.GetForecastModelPath(endpoint.Id, version);
            await _artifacts.SaveAsync(modelPath, production.ModelArtifact, cancellationToken);
            var savedArtifact = await _artifacts.LoadAsync(modelPath, cancellationToken);
            if (savedArtifact is null || savedArtifact.Length == 0 || !await _artifacts.ExistsAsync(modelPath, cancellationToken))
            {
                throw new InvalidOperationException("The trained forecast model artifact is missing and cannot become active.");
            }

            var lastObservation = chronological[^1].TimestampUtc;
            var createdAt = DateTime.UtcNow;
            var forecastRows = production.Predictions.Select(prediction => new ForecastResult
            {
                EndpointId = endpoint.Id,
                ModelRunId = modelRun.Id,
                ForecastTime = lastObservation.AddMinutes(prediction.Step),
                PredictedRequestCount = Math.Max(0, prediction.PredictedRequestCount),
                LowerBound = prediction.LowerBound is null ? null : Math.Max(0, prediction.LowerBound.Value),
                UpperBound = prediction.UpperBound is null ? null : Math.Max(0, prediction.UpperBound.Value),
                CreatedAt = createdAt
            }).ToList();

            await _forecasts.InsertManyAsync(forecastRows, cancellationToken);

            modelRun.ModelPath = modelPath;
            modelRun.TrainingCompletedAt = DateTime.UtcNow;
            modelRun.TrainingRecordCount = production.TrainingRecordCount;
            modelRun.Status = ModelRunStatuses.Succeeded;
            if (!ModelActivationRules.CanActivate(modelRun, artifactExists: true))
            {
                throw new InvalidOperationException("The trained forecast model is incomplete and cannot become active.");
            }

            modelRun.EvaluationMetrics = JsonSerializer.Serialize(new
            {
                configuration = _options,
                lastObservationTimeUtc = lastObservation,
                observationCount = chronological.Count,
                gapCount = segments.Sum(segment => segment.GapCountBefore),
                evaluation
            });
            await _modelRuns.DeactivateActiveAsync(ModelTypes.TrafficForecast, endpoint.Id, cancellationToken);
            modelRun.IsActive = true;
            await _modelRuns.UpdateAsync(modelRun, cancellationToken);

            _logger.LogInformation(
                "Traffic forecast completed for endpoint {EndpointId}. Version={ModelVersion}, Horizon={Horizon}, MAE={MeanAbsoluteError}",
                endpoint.Id,
                version,
                _options.Horizon,
                evaluation.MeanAbsoluteError);

            return new TrafficForecastRunDto
            {
                ModelRunId = modelRun.Id,
                EndpointId = endpoint.Id,
                ModelType = modelRun.ModelType,
                ModelVersion = modelRun.ModelVersion,
                Status = modelRun.Status,
                TrainingRecordCount = modelRun.TrainingRecordCount ?? 0,
                Horizon = _options.Horizon,
                TrainingStartedAt = DateTime.SpecifyKind(modelRun.TrainingStartedAt, DateTimeKind.Utc),
                TrainingCompletedAt = modelRun.TrainingCompletedAt is null
                    ? null
                    : DateTime.SpecifyKind(modelRun.TrainingCompletedAt.Value, DateTimeKind.Utc),
                Forecasts = forecastRows.Select(MapForecast).ToList(),
                Evaluation = MapEvaluation(modelRun, evaluation)
            };
        }
        catch (Exception ex)
        {
            modelRun.Status = ModelRunStatuses.Failed;
            modelRun.TrainingCompletedAt = DateTime.UtcNow;
            modelRun.IsActive = false;
            modelRun.EvaluationMetrics = JsonSerializer.Serialize(new
            {
                error = ex is PulseWatch.Application.Common.Exceptions.ApplicationExceptionBase application && application.Errors.Count > 0
                    ? string.Join(" ", application.Errors)
                    : ex.Message
            });
            await _modelRuns.UpdateAsync(modelRun, cancellationToken);
            _logger.LogError(ex, "Traffic forecasting failed for endpoint {EndpointId}", endpoint.Id);
            throw;
        }
    }

    public async Task<IReadOnlyList<ForecastPointDto>> GetLatestForecastsAsync(
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        await EnsureEndpointExists(endpointId, cancellationToken);
        var active = await _modelRuns.GetActiveAsync(ModelTypes.TrafficForecast, endpointId, cancellationToken)
            ?? throw new NotFoundException("No traffic forecast is available for this endpoint.");

        var rows = await _forecasts.ListByModelRunAsync(active.Id, cancellationToken);
        return rows.Select(MapForecast).ToList();
    }

    public async Task<ForecastEvaluationDto> GetLatestEvaluationAsync(
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        await EnsureEndpointExists(endpointId, cancellationToken);
        var active = await _modelRuns.GetActiveAsync(ModelTypes.TrafficForecast, endpointId, cancellationToken)
            ?? throw new NotFoundException("No traffic forecast evaluation is available for this endpoint.");

        var evaluation = TryReadEvaluation(active.EvaluationMetrics)
            ?? throw new NotFoundException("No traffic forecast evaluation is available for this endpoint.");

        return MapEvaluation(active, evaluation);
    }

    private HoldoutEvaluation EvaluateHoldout(IReadOnlyList<TimeSeriesPoint> points)
    {
        var (train, test) = TimeSeriesPreparation.ChronologicalSplit(points, _options.TestHoldoutMinutes);
        if (train.Count < _options.TrainSize)
        {
            throw new ValidationException(
            [
                $"Chronological evaluation needs at least {_options.TrainSize} training observations before the {_options.TestHoldoutMinutes}-minute holdout."
            ]);
        }

        var trainPoints = train
            .Select(point => new TrafficPoint { TimestampUtc = point.TimestampUtc, RequestCount = point.Value })
            .ToList();
        var forecast = _forecaster.TrainAndForecast(trainPoints, _options, test.Count);
        var actual = test.Select(point => (double)point.Value).ToArray();
        var predicted = forecast.Predictions.Select(item => (double)item.PredictedRequestCount).ToArray();
        var baseline = ForecastEvaluation.RecentAverageBaseline(
            train.Select(point => (double)point.Value).ToArray(),
            _options.BaselineWindow,
            test.Count);
        var modelMetrics = ForecastEvaluation.Measure(actual, predicted);
        var baselineMetrics = ForecastEvaluation.Measure(actual, baseline);

        return new HoldoutEvaluation
        {
            TrainCount = train.Count,
            TestCount = test.Count,
            MeanAbsoluteError = modelMetrics.MeanAbsoluteError,
            RootMeanSquaredError = modelMetrics.RootMeanSquaredError,
            MeanAbsolutePercentageError = modelMetrics.MeanAbsolutePercentageError,
            BaselineMeanAbsoluteError = baselineMetrics.MeanAbsoluteError,
            BaselineRootMeanSquaredError = baselineMetrics.RootMeanSquaredError,
            BaselineMeanAbsolutePercentageError = baselineMetrics.MeanAbsolutePercentageError,
            BaselineName = $"Recent {_options.BaselineWindow}-minute average"
        };
    }

    private void ValidateOptions()
    {
        var errors = new List<string>();
        if (_options.Horizon < 1)
        {
            errors.Add("Forecast horizon must be at least 1.");
        }

        if (_options.WindowSize < 2)
        {
            errors.Add("Training window must be at least 2.");
        }

        if (_options.SeriesLength < _options.WindowSize * 2)
        {
            errors.Add("Series length must be at least twice the training window.");
        }

        if (_options.TrainSize < _options.SeriesLength)
        {
            errors.Add("Train size must be at least the series length.");
        }

        if (_options.ConfidenceLevel is <= 0 or >= 1)
        {
            errors.Add("Confidence level must be between 0 and 1.");
        }

        if (_options.TestHoldoutMinutes < 1)
        {
            errors.Add("Test holdout must be at least 1 minute.");
        }

        if (_options.MinimumObservations < _options.TrainSize + _options.TestHoldoutMinutes)
        {
            errors.Add("Minimum observations must cover train size plus the chronological test holdout.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private async Task EnsureEndpointExists(Guid endpointId, CancellationToken cancellationToken)
    {
        _ = await _endpoints.GetByIdAsync(endpointId, cancellationToken)
            ?? throw new NotFoundException("The endpoint was not found.");
    }

    private static ForecastPointDto MapForecast(ForecastResult row) => new()
    {
        ForecastTime = DateTime.SpecifyKind(row.ForecastTime, DateTimeKind.Utc),
        PredictedRequestCount = row.PredictedRequestCount,
        LowerBound = row.LowerBound,
        UpperBound = row.UpperBound,
        ActualRequestCount = row.ActualRequestCount
    };

    private static ForecastEvaluationDto MapEvaluation(ModelRun modelRun, HoldoutEvaluation evaluation) => new()
    {
        ModelRunId = modelRun.Id,
        EndpointId = modelRun.EndpointId ?? Guid.Empty,
        ModelVersion = modelRun.ModelVersion,
        TrainCount = evaluation.TrainCount,
        TestCount = evaluation.TestCount,
        MeanAbsoluteError = evaluation.MeanAbsoluteError,
        RootMeanSquaredError = evaluation.RootMeanSquaredError,
        MeanAbsolutePercentageError = evaluation.MeanAbsolutePercentageError,
        BaselineMeanAbsoluteError = evaluation.BaselineMeanAbsoluteError,
        BaselineRootMeanSquaredError = evaluation.BaselineRootMeanSquaredError,
        BaselineMeanAbsolutePercentageError = evaluation.BaselineMeanAbsolutePercentageError,
        BaselineName = evaluation.BaselineName
    };

    private static HoldoutEvaluation? TryReadEvaluation(string? evaluationMetrics)
    {
        if (string.IsNullOrWhiteSpace(evaluationMetrics))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(evaluationMetrics);
            if (!document.RootElement.TryGetProperty("evaluation", out var evaluation))
            {
                return null;
            }

            return evaluation.Deserialize<HoldoutEvaluation>();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed class HoldoutEvaluation
    {
        public int TrainCount { get; set; }
        public int TestCount { get; set; }
        public double MeanAbsoluteError { get; set; }
        public double RootMeanSquaredError { get; set; }
        public double? MeanAbsolutePercentageError { get; set; }
        public double BaselineMeanAbsoluteError { get; set; }
        public double BaselineRootMeanSquaredError { get; set; }
        public double? BaselineMeanAbsolutePercentageError { get; set; }
        public string BaselineName { get; set; } = string.Empty;
    }
}
