using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Anomalies;
using PulseWatch.Application.Options;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;

namespace PulseWatch.UnitTests;

public sealed class AnomalyDetectionServiceTests
{
    [Fact]
    public async Task DetectResponseTimeAsync_PersistsModelArtifactsAndSkipsDuplicateAnomalies()
    {
        var endpoint = CreateEndpoint();
        var endpoints = new FakeEndpointRepository(endpoint);
        var buckets = new FakeMetricBucketRepository();
        var start = new DateTime(2026, 12, 28, 8, 0, 0, DateTimeKind.Utc);
        for (var index = 0; index < 120; index++)
        {
            buckets.Items.Add(CreateBucket(endpoint.Id, start.AddMinutes(index), 120));
        }

        var modelRuns = new FakeModelRunRepository();
        var anomalies = new FakeAnomalyEventRepository();
        var artifacts = new FakeArtifactStore();
        var detector = new FakeDetector();
        var service = CreateService(endpoints, buckets, modelRuns, anomalies, detector, artifacts);

        var first = await service.DetectResponseTimeAsync(endpoint.Id);
        var second = await service.DetectResponseTimeAsync(endpoint.Id);

        Assert.Equal(1, first.AnomalyCount);
        Assert.Equal(0, second.AnomalyCount);
        Assert.Single(anomalies.Items);
        Assert.Equal(120, anomalies.Items[0].ObservedValue);
        Assert.Equal("AvgResponseMs", anomalies.Items[0].MetricName);
        Assert.Equal(1, anomalies.Items[0].ModelVersion);
        Assert.Contains(artifacts.Saved.Keys, path => path.EndsWith("model.zip", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(artifacts.Saved.Keys, path => path.EndsWith("state.zip", StringComparison.OrdinalIgnoreCase));
        Assert.Single(modelRuns.Items);
        Assert.Equal(ModelRunStatuses.Succeeded, modelRuns.Items[0].Status);
        Assert.True(modelRuns.Items[0].IsActive);
        Assert.False(string.IsNullOrWhiteSpace(modelRuns.Items[0].ModelPath));
        Assert.Contains("configuration", modelRuns.Items[0].EvaluationMetrics);
        Assert.Equal(first.ModelRunId, second.ModelRunId);
    }

    [Fact]
    public async Task DetectResponseTimeAsync_RejectsSeriesBrokenByMissingIntervals()
    {
        var endpoint = CreateEndpoint();
        var endpoints = new FakeEndpointRepository(endpoint);
        var buckets = new FakeMetricBucketRepository();
        var start = new DateTime(2026, 12, 28, 8, 0, 0, DateTimeKind.Utc);
        for (var index = 0; index < 40; index++)
        {
            buckets.Items.Add(CreateBucket(endpoint.Id, start.AddMinutes(index), 120));
            buckets.Items.Add(CreateBucket(endpoint.Id, start.AddMinutes(index + 80), 120));
        }

        var service = CreateService(
            endpoints,
            buckets,
            new FakeModelRunRepository(),
            new FakeAnomalyEventRepository(),
            new FakeDetector(),
            new FakeArtifactStore());

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.DetectResponseTimeAsync(endpoint.Id));
        Assert.Contains("Missing intervals are not filled with zeros.", exception.Errors[0]);
    }

    private static AnomalyDetectionService CreateService(
        FakeEndpointRepository endpoints,
        FakeMetricBucketRepository buckets,
        FakeModelRunRepository modelRuns,
        FakeAnomalyEventRepository anomalies,
        FakeDetector detector,
        FakeArtifactStore artifacts) =>
        new(
            endpoints,
            buckets,
            modelRuns,
            anomalies,
            detector,
            artifacts,
            Options.Create(new ResponseTimeAnomalyDetectionOptions
            {
                MinimumObservations = 90,
                LookbackMinutes = 360,
                TrainingWindowSize = 60
            }),
            NullLogger<AnomalyDetectionService>.Instance);

    private static MonitoredEndpoint CreateEndpoint() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Payments API",
        BaseUrl = "https://api.example.local/payments",
        HttpMethod = "GET",
        IsActive = true,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private static MetricBucket CreateBucket(Guid endpointId, DateTime bucketTime, decimal avgResponseMs) => new()
    {
        EndpointId = endpointId,
        BucketTime = bucketTime,
        RequestCount = 10,
        SuccessCount = 10,
        ErrorCount = 0,
        AvgResponseMs = avgResponseMs,
        MaxResponseMs = avgResponseMs,
        P95ResponseMs = avgResponseMs,
        CreatedAt = DateTime.UtcNow
    };

    private sealed class FakeDetector : IResponseTimeSpikeDetector
    {
        public SpikeDetectorOutput Detect(
            IReadOnlyList<ResponseTimePoint> chronologicalPoints,
            ResponseTimeAnomalyDetectionOptions options,
            byte[]? existingStateArtifact)
        {
            var spike = chronologicalPoints[^1];
            return new SpikeDetectorOutput
            {
                Results =
                [
                    new SpikeDetectionResult
                    {
                        TimestampUtc = spike.TimestampUtc,
                        ObservedValue = spike.Value,
                        Alert = 1,
                        RawScore = 12.5,
                        PValue = 0.001,
                        IsAnomaly = true
                    }
                ],
                ModelArtifact = [1, 2, 3],
                StateArtifact = [4, 5, 6],
                TrainingRecordCount = options.TrainingWindowSize,
                LastObservationTimeUtc = spike.TimestampUtc
            };
        }
    }

    private sealed class FakeArtifactStore : IModelArtifactStore
    {
        public Dictionary<string, byte[]> Saved { get; } = new(StringComparer.OrdinalIgnoreCase);

        public string GetModelPath(Guid endpointId, int modelVersion) =>
            $"response-time/{endpointId:N}/v{modelVersion}/model.zip";

        public string GetStatePath(Guid endpointId, int modelVersion) =>
            $"response-time/{endpointId:N}/v{modelVersion}/state.zip";

        public string GetForecastModelPath(Guid endpointId, int modelVersion) =>
            $"traffic-forecast/{endpointId:N}/v{modelVersion}/model.zip";

        public Task SaveAsync(string relativePath, byte[] content, CancellationToken cancellationToken = default)
        {
            Saved[relativePath] = content;
            return Task.CompletedTask;
        }

        public Task<byte[]?> LoadAsync(string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(Saved.TryGetValue(relativePath, out var content) ? content : null);

        public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(Saved.TryGetValue(relativePath, out var content) && content.Length > 0);
    }

    private sealed class FakeEndpointRepository(MonitoredEndpoint endpoint) : IMonitoredEndpointRepository
    {
        public Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == endpoint.Id ? endpoint : null);

        public Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult<MonitoredEndpoint?>(null);

        public Task<MonitoredEndpoint?> GetByUrlAndMethodAsync(string baseUrl, string httpMethod, CancellationToken cancellationToken = default) =>
            Task.FromResult<MonitoredEndpoint?>(null);

        public Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>([endpoint]);

        public Task<IReadOnlyList<MonitoredEndpoint>> ListActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>([endpoint]);

        public Task<(IReadOnlyList<MonitoredEndpoint> Items, int TotalCount)> ListPagedAsync(
            string? search, bool? isActive, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<MonitoredEndpoint>, int)>(([endpoint], 1));

        public Task<bool> HasDependentDataAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task InsertAsync(MonitoredEndpoint item, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(MonitoredEndpoint item, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeMetricBucketRepository : IMetricBucketRepository
    {
        public List<MetricBucket> Items { get; } = [];

        public Task InsertAsync(MetricBucket bucket, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> InsertIfMissingAsync(MetricBucket bucket, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<MetricBucket?> GetAsync(Guid endpointId, DateTime bucketTime, CancellationToken cancellationToken = default) =>
            Task.FromResult<MetricBucket?>(null);
        public Task<DateTime?> GetLatestBucketTimeAsync(Guid endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult<DateTime?>(null);
        public Task<IReadOnlyList<MetricBucket>> ListAsync(
            Guid endpointId, DateTime fromUtc, DateTime toUtc, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MetricBucket>>(Items);

        public Task<IReadOnlyList<MetricBucket>> ListRangeAsync(
            Guid endpointId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MetricBucket>>(Items.Where(item => item.EndpointId == endpointId).ToList());
    }

    private sealed class FakeModelRunRepository : IModelRunRepository
    {
        public List<ModelRun> Items { get; } = [];

        public Task<ModelRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id));

        public Task<ModelRun?> GetActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.LastOrDefault(item => item.ModelType == modelType && item.EndpointId == endpointId && item.IsActive));

        public Task<IReadOnlyList<ModelRun>> ListAsync(string? modelType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ModelRun>>(Items);

        public Task<IReadOnlyList<ModelRun>> ListAsync(string? modelType, Guid? endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ModelRun>>(Items);

        public Task InsertAsync(ModelRun modelRun, CancellationToken cancellationToken = default)
        {
            Items.Add(modelRun);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ModelRun modelRun, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<int> GetNextVersionAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Count(item => item.ModelType == modelType && item.EndpointId == endpointId) + 1);

        public Task DeactivateActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default)
        {
            foreach (var item in Items.Where(run => run.ModelType == modelType && run.EndpointId == endpointId))
            {
                item.IsActive = false;
            }

            return Task.CompletedTask;
        }

        public Task<bool> HasOpenJobAsync(string modelType, Guid endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(item =>
                item.ModelType == modelType
                && item.EndpointId == endpointId
                && (item.Status == ModelRunStatuses.Pending || item.Status == ModelRunStatuses.Training)));

        public Task<ModelRun?> TryClaimNextPendingAsync(CancellationToken cancellationToken = default)
        {
            var job = Items.FirstOrDefault(item => item.Status == ModelRunStatuses.Pending);
            if (job is null)
            {
                return Task.FromResult<ModelRun?>(null);
            }

            job.Status = ModelRunStatuses.Training;
            job.IsActive = false;
            return Task.FromResult<ModelRun?>(job);
        }
    }

    private sealed class FakeAnomalyEventRepository : IAnomalyEventRepository
    {
        public List<AnomalyEvent> Items { get; } = [];

        public Task<bool> ExistsAsync(
            Guid endpointId,
            DateTime observationTime,
            string metricName,
            string detectionSource,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(item =>
                item.EndpointId == endpointId
                && item.ObservationTime == observationTime
                && item.MetricName == metricName
                && item.DetectionSource == detectionSource));

        public Task InsertAsync(AnomalyEvent anomalyEvent, CancellationToken cancellationToken = default)
        {
            Items.Add(anomalyEvent);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AnomalyEvent>> ListRecentAsync(
            Guid? endpointId,
            int take,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AnomalyEvent>>(Items);
    }
}
