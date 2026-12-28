using Microsoft.Extensions.Logging;
using PulseWatch.Application.Abstractions;
using PulseWatch.Infrastructure.Persistence;

namespace PulseWatch.Infrastructure.Health;

public sealed class SqlDatabaseHealthProbe : IDatabaseHealthProbe
{
    private readonly ISqlConnectionFactory _connectionFactory;
    private readonly ILogger<SqlDatabaseHealthProbe> _logger;

    public SqlDatabaseHealthProbe(
        ISqlConnectionFactory connectionFactory,
        ILogger<SqlDatabaseHealthProbe> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            await command.ExecuteScalarAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL Server health probe failed.");
            return false;
        }
    }
}
