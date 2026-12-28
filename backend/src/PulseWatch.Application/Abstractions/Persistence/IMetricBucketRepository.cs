using PulseWatch.Domain.Entities;

namespace PulseWatch.Application.Abstractions.Persistence;

public interface IMetricBucketRepository
{
    Task InsertAsync(MetricBucket bucket, CancellationToken cancellationToken = default);
    Task<bool> InsertIfMissingAsync(MetricBucket bucket, CancellationToken cancellationToken = default);
    Task<MetricBucket?> GetAsync(Guid endpointId, DateTime bucketTime, CancellationToken cancellationToken = default);
    Task<DateTime?> GetLatestBucketTimeAsync(Guid endpointId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MetricBucket>> ListAsync(
        Guid endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MetricBucket>> ListRangeAsync(
        Guid endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<MetricAggregate> GetAggregateAsync(
        Guid? endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new MetricAggregate());

    Task<IReadOnlyList<MetricHistoryPoint>> ListHistoryAsync(
        Guid? endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MetricHistoryPoint>>([]);
}
