using Dapper;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Domain.Entities;

namespace PulseWatch.Infrastructure.Persistence.Repositories;

public sealed class MetricBucketRepository : IMetricBucketRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public MetricBucketRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task InsertAsync(MetricBucket bucket, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.MetricBucket
                (EndpointId, BucketTime, RequestCount, SuccessCount, ErrorCount,
                 AvgResponseMs, MaxResponseMs, P95ResponseMs, Http5xxCount, CreatedAt)
            VALUES
                (@EndpointId, @BucketTime, @RequestCount, @SuccessCount, @ErrorCount,
                 @AvgResponseMs, @MaxResponseMs, @P95ResponseMs, @Http5xxCount, @CreatedAt)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, bucket, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task<MetricBucket?> GetAsync(Guid endpointId, DateTime bucketTime, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, EndpointId, BucketTime, RequestCount, SuccessCount, ErrorCount,
                   AvgResponseMs, MaxResponseMs, P95ResponseMs, Http5xxCount, CreatedAt
            FROM dbo.MetricBucket
            WHERE EndpointId = @EndpointId AND BucketTime = @BucketTime
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleOrDefaultAsync<MetricBucket>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, BucketTime = bucketTime },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<MetricBucket>> ListAsync(
        Guid endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, EndpointId, BucketTime, RequestCount, SuccessCount, ErrorCount,
                   AvgResponseMs, MaxResponseMs, P95ResponseMs, Http5xxCount, CreatedAt
            FROM dbo.MetricBucket
            WHERE EndpointId = @EndpointId
              AND BucketTime >= @FromUtc
              AND BucketTime < @ToUtc
            ORDER BY BucketTime
            OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<MetricBucket>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, FromUtc = fromUtc, ToUtc = toUtc, Skip = skip, Take = take },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }
}
