using Dapper;
using Microsoft.Data.SqlClient;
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

    public async Task<bool> InsertIfMissingAsync(MetricBucket bucket, CancellationToken cancellationToken = default)
    {
        const string sql = """
            IF NOT EXISTS (
                SELECT 1
                FROM dbo.MetricBucket
                WHERE EndpointId = @EndpointId AND BucketTime = @BucketTime
            )
            BEGIN
                INSERT INTO dbo.MetricBucket
                    (EndpointId, BucketTime, RequestCount, SuccessCount, ErrorCount,
                     AvgResponseMs, MaxResponseMs, P95ResponseMs, Http5xxCount, CreatedAt)
                VALUES
                    (@EndpointId, @BucketTime, @RequestCount, @SuccessCount, @ErrorCount,
                     @AvgResponseMs, @MaxResponseMs, @P95ResponseMs, @Http5xxCount, @CreatedAt);
            END
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        try
        {
            var affected = await lease.Connection.ExecuteAsync(
                new CommandDefinition(sql, bucket, lease.Transaction, cancellationToken: cancellationToken));
            return affected > 0;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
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

    public async Task<IReadOnlyList<MetricBucket>> ListRangeAsync(
        Guid endpointId,
        DateTime fromUtc,
        DateTime toUtc,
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
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<MetricBucket>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, FromUtc = fromUtc, ToUtc = toUtc },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<MetricAggregate> GetAggregateAsync(
        Guid? endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                ISNULL(SUM(CAST(RequestCount AS bigint)), 0) AS TotalRequests,
                CASE
                    WHEN ISNULL(SUM(RequestCount), 0) = 0 THEN 0
                    ELSE SUM(CAST(AvgResponseMs AS float) * RequestCount) / SUM(RequestCount)
                END AS AverageResponseMs,
                CASE
                    WHEN ISNULL(SUM(RequestCount), 0) = 0 THEN 0
                    ELSE 100.0 * SUM(ErrorCount) / SUM(RequestCount)
                END AS ErrorPercentage
            FROM dbo.MetricBucket
            WHERE BucketTime >= @FromUtc
              AND BucketTime < @ToUtc
              AND (@EndpointId IS NULL OR EndpointId = @EndpointId)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleAsync<MetricAggregate>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, FromUtc = fromUtc, ToUtc = toUtc },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<MetricHistoryPoint>> ListHistoryAsync(
        Guid? endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                BucketTime,
                SUM(RequestCount) AS RequestCount,
                SUM(ErrorCount) AS ErrorCount,
                CASE
                    WHEN SUM(RequestCount) = 0 THEN 0
                    ELSE SUM(CAST(AvgResponseMs AS float) * RequestCount) / SUM(RequestCount)
                END AS AvgResponseMs,
                CASE
                    WHEN SUM(RequestCount) = 0 THEN 0
                    ELSE 100.0 * SUM(ErrorCount) / SUM(RequestCount)
                END AS ErrorRate
            FROM dbo.MetricBucket
            WHERE BucketTime >= @FromUtc
              AND BucketTime < @ToUtc
              AND (@EndpointId IS NULL OR EndpointId = @EndpointId)
            GROUP BY BucketTime
            ORDER BY BucketTime
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<MetricHistoryPoint>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, FromUtc = fromUtc, ToUtc = toUtc },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<DateTime?> GetLatestBucketTimeAsync(Guid endpointId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT MAX(BucketTime)
            FROM dbo.MetricBucket
            WHERE EndpointId = @EndpointId
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.ExecuteScalarAsync<DateTime?>(
            new CommandDefinition(sql, new { EndpointId = endpointId }, lease.Transaction, cancellationToken: cancellationToken));
    }
}
