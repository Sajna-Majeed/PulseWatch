using Dapper;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Domain.Entities;

namespace PulseWatch.Infrastructure.Persistence.Repositories;

public sealed class ForecastResultRepository : IForecastResultRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public ForecastResultRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task InsertAsync(ForecastResult forecastResult, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.ForecastResult
                (EndpointId, ModelRunId, ForecastTime, PredictedRequestCount, LowerBound, UpperBound, CreatedAt)
            VALUES
                (@EndpointId, @ModelRunId, @ForecastTime, @PredictedRequestCount, @LowerBound, @UpperBound, @CreatedAt)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, forecastResult, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task InsertManyAsync(IReadOnlyList<ForecastResult> forecastResults, CancellationToken cancellationToken = default)
    {
        foreach (var forecastResult in forecastResults)
        {
            await InsertAsync(forecastResult, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ForecastResult>> ListAsync(
        Guid endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, EndpointId, ModelRunId, ForecastTime, PredictedRequestCount, LowerBound, UpperBound,
                   CreatedAt, ActualRequestCount, EvaluatedAt
            FROM dbo.ForecastResult
            WHERE EndpointId = @EndpointId
              AND ForecastTime >= @FromUtc
              AND ForecastTime < @ToUtc
            ORDER BY ForecastTime
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<ForecastResult>(
            new CommandDefinition(
                sql,
                new { EndpointId = endpointId, FromUtc = fromUtc, ToUtc = toUtc },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<ForecastResult>> ListByModelRunAsync(
        Guid modelRunId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, EndpointId, ModelRunId, ForecastTime, PredictedRequestCount, LowerBound, UpperBound,
                   CreatedAt, ActualRequestCount, EvaluatedAt
            FROM dbo.ForecastResult
            WHERE ModelRunId = @ModelRunId
            ORDER BY ForecastTime
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<ForecastResult>(
            new CommandDefinition(
                sql,
                new { ModelRunId = modelRunId },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task UpdateActualAsync(
        long id,
        int actualRequestCount,
        DateTime evaluatedAt,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.ForecastResult
            SET ActualRequestCount = @ActualRequestCount,
                EvaluatedAt = @EvaluatedAt
            WHERE Id = @Id
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { Id = id, ActualRequestCount = actualRequestCount, EvaluatedAt = evaluatedAt },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }
}
