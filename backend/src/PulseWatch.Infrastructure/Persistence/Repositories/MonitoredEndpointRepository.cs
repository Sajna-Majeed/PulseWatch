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

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.MonitoredEndpoint WHERE Id = @Id";

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, new { Id = id }, lease.Transaction, cancellationToken: cancellationToken));
    }
}
