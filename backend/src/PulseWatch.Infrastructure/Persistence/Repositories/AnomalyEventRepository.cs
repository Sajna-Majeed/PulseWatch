using Dapper;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Domain.Entities;

namespace PulseWatch.Infrastructure.Persistence.Repositories;

public sealed class AnomalyEventRepository : IAnomalyEventRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public AnomalyEventRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> ExistsAsync(
        Guid endpointId,
        DateTime observationTime,
        string metricName,
        string detectionSource,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.AnomalyEvent
                WHERE EndpointId = @EndpointId
                  AND ObservationTime = @ObservationTime
                  AND MetricName = @MetricName
                  AND DetectionSource = @DetectionSource
            ) THEN 1 ELSE 0 END
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var exists = await lease.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new
                {
                    EndpointId = endpointId,
                    ObservationTime = observationTime,
                    MetricName = metricName,
                    DetectionSource = detectionSource
                },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return exists == 1;
    }

    public async Task InsertAsync(AnomalyEvent anomalyEvent, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.AnomalyEvent
                (Id, EndpointId, ModelRunId, DetectedAt, ObservationTime, MetricName,
                 ObservedValue, AnomalyScore, Severity, Description, Status, DetectionSource, ModelVersion)
            VALUES
                (@Id, @EndpointId, @ModelRunId, @DetectedAt, @ObservationTime, @MetricName,
                 @ObservedValue, @AnomalyScore, @Severity, @Description, @Status, @DetectionSource, @ModelVersion)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, anomalyEvent, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AnomalyEvent>> ListRecentAsync(
        Guid? endpointId,
        int take,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TOP (@Take) Id, EndpointId, ModelRunId, DetectedAt, ObservationTime, MetricName,
                   ObservedValue, AnomalyScore, Severity, Description, Status, DetectionSource, ModelVersion
            FROM dbo.AnomalyEvent
            WHERE @EndpointId IS NULL OR EndpointId = @EndpointId
            ORDER BY DetectedAt DESC
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<AnomalyEvent>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, Take = take },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<AnomalyEvent>> ListAsync(
        Guid? endpointId,
        string? metricName,
        string? severity,
        DateTime? fromUtc,
        DateTime? toUtc,
        int take,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TOP (@Take) Id, EndpointId, ModelRunId, DetectedAt, ObservationTime, MetricName,
                   ObservedValue, AnomalyScore, Severity, Description, Status, DetectionSource, ModelVersion
            FROM dbo.AnomalyEvent
            WHERE (@EndpointId IS NULL OR EndpointId = @EndpointId)
              AND (@MetricName IS NULL OR MetricName = @MetricName)
              AND (@Severity IS NULL OR Severity = @Severity)
              AND (@FromUtc IS NULL OR DetectedAt >= @FromUtc)
              AND (@ToUtc IS NULL OR DetectedAt < @ToUtc)
            ORDER BY DetectedAt DESC
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<AnomalyEvent>(
            new CommandDefinition(
                sql,
                new
                {
                    EndpointId = endpointId,
                    MetricName = metricName,
                    Severity = severity,
                    FromUtc = fromUtc,
                    ToUtc = toUtc,
                    Take = take
                },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<int> CountAsync(
        Guid? endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM dbo.AnomalyEvent
            WHERE DetectedAt >= @FromUtc
              AND DetectedAt < @ToUtc
              AND (@EndpointId IS NULL OR EndpointId = @EndpointId)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, FromUtc = fromUtc, ToUtc = toUtc },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }
}
