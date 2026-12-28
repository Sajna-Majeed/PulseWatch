using Dapper;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Domain.Entities;

namespace PulseWatch.Infrastructure.Persistence.Repositories;

public sealed class MonitoredEndpointRepository : IMonitoredEndpointRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public MonitoredEndpointRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt
            FROM dbo.MonitoredEndpoint
            WHERE Id = @Id
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleOrDefaultAsync<MonitoredEndpoint>(
            new CommandDefinition(sql, new { Id = id }, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt
            FROM dbo.MonitoredEndpoint
            WHERE Name = @Name
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleOrDefaultAsync<MonitoredEndpoint>(
            new CommandDefinition(sql, new { Name = name }, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task<MonitoredEndpoint?> GetByUrlAndMethodAsync(
        string baseUrl,
        string httpMethod,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt
            FROM dbo.MonitoredEndpoint
            WHERE BaseUrl = @BaseUrl AND HttpMethod = @HttpMethod
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleOrDefaultAsync<MonitoredEndpoint>(
            new CommandDefinition(
                sql,
                new { BaseUrl = baseUrl, HttpMethod = httpMethod },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt
            FROM dbo.MonitoredEndpoint
            ORDER BY Name
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<MonitoredEndpoint>(
            new CommandDefinition(sql, transaction: lease.Transaction, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<MonitoredEndpoint>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt
            FROM dbo.MonitoredEndpoint
            WHERE IsActive = 1
            ORDER BY Name
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<MonitoredEndpoint>(
            new CommandDefinition(sql, transaction: lease.Transaction, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<(IReadOnlyList<MonitoredEndpoint> Items, int TotalCount)> ListPagedAsync(
        string? search,
        bool? isActive,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        const string filter = """
            WHERE (@IsActive IS NULL OR IsActive = @IsActive)
              AND (
                    @Search IS NULL
                    OR Name LIKE @SearchPattern ESCAPE '\'
                    OR BaseUrl LIKE @SearchPattern ESCAPE '\'
                  )
            """;

        var parameters = new
        {
            IsActive = isActive,
            Search = search,
            SearchPattern = search is null ? null : $"%{EscapeLike(search)}%",
            Skip = skip,
            Take = take
        };

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var totalCount = await lease.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                $"SELECT COUNT(1) FROM dbo.MonitoredEndpoint {filter}",
                parameters,
                lease.Transaction,
                cancellationToken: cancellationToken));

        var rows = await lease.Connection.QueryAsync<MonitoredEndpoint>(
            new CommandDefinition(
                $"""
                SELECT Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt
                FROM dbo.MonitoredEndpoint
                {filter}
                ORDER BY Name
                OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY
                """,
                parameters,
                lease.Transaction,
                cancellationToken: cancellationToken));

        return (rows.AsList(), totalCount);
    }

    public async Task<bool> HasDependentDataAsync(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT CASE WHEN
                EXISTS (SELECT 1 FROM dbo.MetricBucket WHERE EndpointId = @Id)
                OR EXISTS (SELECT 1 FROM dbo.AnomalyEvent WHERE EndpointId = @Id)
                OR EXISTS (SELECT 1 FROM dbo.ForecastResult WHERE EndpointId = @Id)
                OR EXISTS (SELECT 1 FROM dbo.ModelRun WHERE EndpointId = @Id)
            THEN 1 ELSE 0 END
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var result = await lease.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { Id = id }, lease.Transaction, cancellationToken: cancellationToken));
        return result == 1;
    }

    public async Task InsertAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.MonitoredEndpoint
                (Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt)
            VALUES
                (@Id, @Name, @BaseUrl, @HttpMethod, @Description, @IsActive, @CreatedAt, @UpdatedAt)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, endpoint, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task UpdateAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.MonitoredEndpoint
            SET Name = @Name,
                BaseUrl = @BaseUrl,
                HttpMethod = @HttpMethod,
                Description = @Description,
                IsActive = @IsActive,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, endpoint, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task<(int TotalCount, int ActiveCount)> CountAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                COUNT(1) AS TotalCount,
                ISNULL(SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END), 0) AS ActiveCount
            FROM dbo.MonitoredEndpoint
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var counts = await lease.Connection.QuerySingleAsync<EndpointCounts>(
            new CommandDefinition(sql, transaction: lease.Transaction, cancellationToken: cancellationToken));
        return (counts.TotalCount, counts.ActiveCount);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.MonitoredEndpoint WHERE Id = @Id";

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, new { Id = id }, lease.Transaction, cancellationToken: cancellationToken));
    }

    private static string EscapeLike(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);

    private sealed class EndpointCounts
    {
        public int TotalCount { get; set; }
        public int ActiveCount { get; set; }
    }
}
