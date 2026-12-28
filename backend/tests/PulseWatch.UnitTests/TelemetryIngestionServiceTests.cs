using Microsoft.Extensions.Logging.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Telemetry;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;

namespace PulseWatch.UnitTests;

public sealed class TelemetryIngestionServiceTests
{
    [Fact]
    public async Task IngestAsync_PersistsValidObservation()
    {
        var endpoints = new FakeEndpointRepository();
        var buckets = new FakeMetricBucketRepository();
        var endpoint = endpoints.AddActive();
        var service = new TelemetryIngestionService(endpoints, buckets, NullLogger<TelemetryIngestionService>.Instance);

        var inserted = await service.IngestAsync(CreateObservation(endpoint.Id));

        Assert.True(inserted);
        Assert.Single(buckets.Items);
    }

    [Fact]
    public async Task IngestAsync_WhenBucketAlreadyExists_DoesNotDuplicate()
    {
        var endpoints = new FakeEndpointRepository();
        var buckets = new FakeMetricBucketRepository();
        var endpoint = endpoints.AddActive();
        var service = new TelemetryIngestionService(endpoints, buckets, NullLogger<TelemetryIngestionService>.Instance);
        var observation = CreateObservation(endpoint.Id);

        Assert.True(await service.IngestAsync(observation));
        Assert.False(await service.IngestAsync(observation));
        Assert.Single(buckets.Items);
    }

    [Fact]
    public async Task IngestAsync_WhenCountsAreInvalid_ThrowsValidationException()
    {
        var endpoints = new FakeEndpointRepository();
        var endpoint = endpoints.AddActive();
        var service = new TelemetryIngestionService(
            endpoints,
            new FakeMetricBucketRepository(),
            NullLogger<TelemetryIngestionService>.Instance);

        var observation = CreateObservation(endpoint.Id) with { SuccessCount = 1, ErrorCount = 1, RequestCount = 1 };

        await Assert.ThrowsAsync<ValidationException>(() => service.IngestAsync(observation));
    }

    private static TelemetryObservation CreateObservation(Guid endpointId) => new()
    {
        EndpointId = endpointId,
        TimestampUtc = new DateTime(2026, 12, 28, 10, 4, 18, DateTimeKind.Utc),
        RequestCount = 20,
        SuccessCount = 19,
        ErrorCount = 1,
        AverageResponseTimeMs = 110,
        MaximumResponseTimeMs = 180,
        P95ResponseTimeMs = 150,
        Http5xxCount = 1
    };

    private sealed class FakeEndpointRepository : IMonitoredEndpointRepository
    {
        private readonly List<MonitoredEndpoint> _items = [];

        public MonitoredEndpoint AddActive()
        {
            var endpoint = new MonitoredEndpoint
            {
                Id = Guid.NewGuid(),
                Name = "Telemetry Test",
                BaseUrl = "https://api.example.com/telemetry",
                HttpMethod = "GET",
                IsActive = true
            };
            _items.Add(endpoint);
            return endpoint;
        }

        public Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.SingleOrDefault(item => item.Id == id));

        public Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.SingleOrDefault(item => item.Name == name));

        public Task<MonitoredEndpoint?> GetByUrlAndMethodAsync(string baseUrl, string httpMethod, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.SingleOrDefault(item => item.BaseUrl == baseUrl && item.HttpMethod == httpMethod));

        public Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>(_items);

        public Task<IReadOnlyList<MonitoredEndpoint>> ListActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>(_items.Where(item => item.IsActive).ToList());

        public Task<(IReadOnlyList<MonitoredEndpoint> Items, int TotalCount)> ListPagedAsync(
            string? search, bool? isActive, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<MonitoredEndpoint>, int)>((_items, _items.Count));

        public Task<bool> HasDependentDataAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task InsertAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeMetricBucketRepository : IMetricBucketRepository
    {
        public List<MetricBucket> Items { get; } = [];

        public Task InsertAsync(MetricBucket bucket, CancellationToken cancellationToken = default)
        {
            Items.Add(bucket);
            return Task.CompletedTask;
        }

        public Task<bool> InsertIfMissingAsync(MetricBucket bucket, CancellationToken cancellationToken = default)
        {
            if (Items.Any(item => item.EndpointId == bucket.EndpointId && item.BucketTime == bucket.BucketTime))
            {
                return Task.FromResult(false);
            }

            Items.Add(bucket);
            return Task.FromResult(true);
        }

        public Task<MetricBucket?> GetAsync(Guid endpointId, DateTime bucketTime, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.EndpointId == endpointId && item.BucketTime == bucketTime));

        public Task<DateTime?> GetLatestBucketTimeAsync(Guid endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Where(item => item.EndpointId == endpointId).Select(item => (DateTime?)item.BucketTime).Max());

        public Task<IReadOnlyList<MetricBucket>> ListAsync(
            Guid endpointId, DateTime fromUtc, DateTime toUtc, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MetricBucket>>(Items.Where(item => item.EndpointId == endpointId).ToList());

        public Task<IReadOnlyList<MetricBucket>> ListRangeAsync(
            Guid endpointId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MetricBucket>>(Items.Where(item => item.EndpointId == endpointId).ToList());
    }
}
