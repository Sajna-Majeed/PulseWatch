using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Forecasts;
using PulseWatch.Application.Options;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;

namespace PulseWatch.UnitTests;

public sealed class TrafficForecastServiceTests
{
    [Fact]
    public async Task TrainAndForecastAsync_PersistsModelForecastsAndEvaluation()
    {
        var endpoint = CreateEndpoint();
        var buckets = new FakeMetricBucketRepository();
        var start = new DateTime(2026, 12, 28, 8, 0, 0, DateTimeKind.Utc);
        for (var index = 0; index < 180; index++)
        {
            buckets.Items.Add(CreateBucket(endpoint.Id, start.AddMinutes(index), 40 + (index % 5)));
        }

        var modelRuns = new FakeModelRunRepository();
        var forecasts = new FakeForecastResultRepository();
        var artifacts = new FakeArtifactStore();
        var service = CreateService(endpoint, buckets, modelRuns, forecasts, artifacts);

        var run = await service.TrainAndForecastAsync(endpoint.Id);
        var stored = await service.GetLatestForecastsAsync(endpoint.Id);
        var evaluation = await service.GetLatestEvaluationAsync(endpoint.Id);

        Assert.Equal(ModelRunStatuses.Succeeded, run.Status);
        Assert.Equal(30, run.Forecasts.Count);
        Assert.Equal(30, stored.Count);
        Assert.Equal(start.AddMinutes(180), stored[0].ForecastTime);
        Assert.Equal(start.AddMinutes(209), stored[^1].ForecastTime);
        Assert.Contains(artifacts.Saved.Keys, path => path.Contains("traffic-forecast", StringComparison.OrdinalIgnoreCase));
        Assert.Single(modelRuns.Items);
        Assert.True(modelRuns.Items[0].IsActive);
        Assert.False(string.IsNullOrWhiteSpace(modelRuns.Items[0].ModelPath));
        Assert.Equal(150, evaluation.TrainCount);
        Assert.Equal(30, evaluation.TestCount);
        Assert.True(evaluation.MeanAbsoluteError >= 0);
        Assert.Equal("Recent 30-minute average", evaluation.BaselineName);
    }

    [Fact]
    public async Task TrainAndForecastAsync_RejectsSeriesBrokenByMissingIntervals()
    {
        var endpoint = CreateEndpoint();
        var buckets = new FakeMetricBucketRepository();
        var start = new DateTime(2026, 12, 28, 8, 0, 0, DateTimeKind.Utc);
        for (var index = 0; index < 80; index++)
        {
            buckets.Items.Add(CreateBucket(endpoint.Id, start.AddMinutes(index), 40));
            buckets.Items.Add(CreateBucket(endpoint.Id, start.AddMinutes(index + 120), 40));
        }

        var service = CreateService(
            endpoint,
            buckets,
            new FakeModelRunRepository(),
            new FakeForecastResultRepository(),
            new FakeArtifactStore());

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.TrainAndForecastAsync(endpoint.Id));
        Assert.Contains("Missing intervals are not filled with zeros.", exception.Errors[0]);
    }

    private static TrafficForecastService CreateService(
        MonitoredEndpoint endpoint,
        FakeMetricBucketRepository buckets,
        FakeModelRunRepository modelRuns,
        FakeForecastResultRepository forecasts,
        FakeArtifactStore artifacts) =>
        new(
            new FakeEndpointRepository(endpoint),
            buckets,
            modelRuns,
            forecasts,
            new FakeForecaster(),
            artifacts,
            Options.Create(new TrafficForecastingOptions()),
            NullLogger<TrafficForecastService>.Instance);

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

    private static MetricBucket CreateBucket(Guid endpointId, DateTime bucketTime, int requestCount) => new()
    {
        EndpointId = endpointId,
        BucketTime = bucketTime,
        RequestCount = requestCount,
        SuccessCount = requestCount,
        ErrorCount = 0,
        AvgResponseMs = 120,
        MaxResponseMs = 120,
        P95ResponseMs = 120,
        CreatedAt = DateTime.UtcNow
    };

    private sealed class FakeForecaster : ITrafficForecaster
    {
        public TrafficForecastModelOutput TrainAndForecast(
            IReadOnlyList<TrafficPoint> chronologicalPoints,
            TrafficForecastingOptions options,
            int horizon)
        {
            var last = chronologicalPoints[^1].RequestCount;
            return new TrafficForecastModelOutput
            {
                Predictions = Enumerable.Range(1, horizon)
                    .Select(step => new TrafficForecastPrediction
                    {
                        Step = step,
                        PredictedRequestCount = last,
                        LowerBound = last - 5,
                        UpperBound = last + 5
                    })
                    .ToList(),
                ModelArtifact = [7, 8, 9],
                TrainingRecordCount = chronologicalPoints.Count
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

    private sealed class FakeForecastResultRepository : IForecastResultRepository
    {
        public List<ForecastResult> Items { get; } = [];

        public Task InsertAsync(ForecastResult forecastResult, CancellationToken cancellationToken = default)
        {
            Items.Add(forecastResult);
            return Task.CompletedTask;
        }

        public Task InsertManyAsync(IReadOnlyList<ForecastResult> forecastResults, CancellationToken cancellationToken = default)
        {
            Items.AddRange(forecastResults);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ForecastResult>> ListAsync(
            Guid endpointId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ForecastResult>>(Items.Where(item => item.EndpointId == endpointId).ToList());

        public Task<IReadOnlyList<ForecastResult>> ListByModelRunAsync(
            Guid modelRunId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ForecastResult>>(Items.Where(item => item.ModelRunId == modelRunId).ToList());

        public Task UpdateActualAsync(
            long id, int actualRequestCount, DateTime evaluatedAt, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
