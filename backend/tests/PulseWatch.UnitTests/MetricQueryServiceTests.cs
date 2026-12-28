using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Metrics;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;

namespace PulseWatch.UnitTests;

public sealed class MetricQueryServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_ReturnsEndpointMetricAndAnomalyTotals()
    {
        var endpoints = new FakeEndpointRepository();
        endpoints.Items.Add(CreateEndpoint(active: true));
        endpoints.Items.Add(CreateEndpoint(active: false));
        var buckets = new FakeMetricBucketRepository
        {
            Aggregate = new MetricAggregate
            {
                TotalRequests = 240,
                AverageResponseMs = 118.456,
                ErrorPercentage = 2.5
            }
        };
        var anomalies = new FakeAnomalyEventRepository { Count = 3 };
        var service = new MetricQueryService(buckets, endpoints, anomalies);

        var summary = await service.GetSummaryAsync(new MetricQuery());

        Assert.Equal(2, summary.TotalEndpoints);
        Assert.Equal(1, summary.ActiveEndpoints);
        Assert.Equal(240, summary.TotalRequests);
        Assert.Equal(118.46, summary.AverageResponseMs);
        Assert.Equal(2.5, summary.ErrorPercentage);
        Assert.Equal(3, summary.AnomalyCount);
    }

    [Fact]
    public async Task GetHistoryAsync_RejectsInvertedRange()
    {
        var service = new MetricQueryService(
            new FakeMetricBucketRepository(),
            new FakeEndpointRepository(),
            new FakeAnomalyEventRepository());

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.GetHistoryAsync(new MetricQuery
        {
            FromUtc = DateTime.UtcNow,
            ToUtc = DateTime.UtcNow.AddHours(-1)
        }));

        Assert.Contains("earlier than the end", exception.Errors[0]);
    }

    private static MonitoredEndpoint CreateEndpoint(bool active) => new()
    {
        Id = Guid.NewGuid(),
        Name = Guid.NewGuid().ToString("N"),
        BaseUrl = "https://api.example.local/health",
        HttpMethod = "GET",
        IsActive = active,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private sealed class FakeMetricBucketRepository : IMetricBucketRepository
    {
        public MetricAggregate Aggregate { get; set; } = new();

        public Task InsertAsync(MetricBucket bucket, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> InsertIfMissingAsync(MetricBucket bucket, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<MetricBucket?> GetAsync(Guid endpointId, DateTime bucketTime, CancellationToken cancellationToken = default) =>
            Task.FromResult<MetricBucket?>(null);
        public Task<DateTime?> GetLatestBucketTimeAsync(Guid endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult<DateTime?>(null);
        public Task<IReadOnlyList<MetricBucket>> ListAsync(
            Guid endpointId, DateTime fromUtc, DateTime toUtc, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MetricBucket>>([]);
        public Task<IReadOnlyList<MetricBucket>> ListRangeAsync(
            Guid endpointId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MetricBucket>>([]);
        public Task<MetricAggregate> GetAggregateAsync(
            Guid? endpointId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(Aggregate);
        public Task<IReadOnlyList<MetricHistoryPoint>> ListHistoryAsync(
            Guid? endpointId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MetricHistoryPoint>>([]);
    }

    private sealed class FakeAnomalyEventRepository : IAnomalyEventRepository
    {
        public int Count { get; set; }

        public Task<bool> ExistsAsync(
            Guid endpointId, DateTime observationTime, string metricName, string detectionSource, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
        public Task InsertAsync(AnomalyEvent anomalyEvent, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<AnomalyEvent>> ListRecentAsync(Guid? endpointId, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AnomalyEvent>>([]);
        public Task<int> CountAsync(Guid? endpointId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(Count);
    }

    private sealed class FakeEndpointRepository : IMonitoredEndpointRepository
    {
        public List<MonitoredEndpoint> Items { get; } = [];

        public Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id));
        public Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult<MonitoredEndpoint?>(null);
        public Task<MonitoredEndpoint?> GetByUrlAndMethodAsync(string baseUrl, string httpMethod, CancellationToken cancellationToken = default) =>
            Task.FromResult<MonitoredEndpoint?>(null);
        public Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>(Items);
        public Task<IReadOnlyList<MonitoredEndpoint>> ListActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>(Items.Where(item => item.IsActive).ToList());
        public Task<(IReadOnlyList<MonitoredEndpoint> Items, int TotalCount)> ListPagedAsync(
            string? search, bool? isActive, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<MonitoredEndpoint>, int)>((Items, Items.Count));
        public Task<bool> HasDependentDataAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task InsertAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
