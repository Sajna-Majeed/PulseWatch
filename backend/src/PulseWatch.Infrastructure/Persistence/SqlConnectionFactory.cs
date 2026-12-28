using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using PulseWatch.Infrastructure.Options;

namespace PulseWatch.Infrastructure.Persistence;

public interface ISqlConnectionFactory
{
    SqlConnection CreateConnection();
    Task<SqlConnectionLease> OpenAsync(CancellationToken cancellationToken = default);
}

public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly DatabaseOptions _options;

    public SqlConnectionFactory(IOptions<DatabaseOptions> options)
    {
        _options = options.Value;
    }

    public SqlConnection CreateConnection()
    {
        if (string.IsNullOrWhiteSpace(_options.PulseWatch))
        {
            throw new InvalidOperationException(
                "Connection string 'PulseWatch' is not configured. Set ConnectionStrings:PulseWatch or the ConnectionStrings__PulseWatch environment variable.");
        }

        return new SqlConnection(_options.PulseWatch);
    }

    public async Task<SqlConnectionLease> OpenAsync(CancellationToken cancellationToken = default)
    {
        var ambient = SqlAmbientContext.Current;
        if (ambient is not null)
        {
            return new SqlConnectionLease(ambient.Connection, ambient.Transaction, ownsConnection: false);
        }

        var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return new SqlConnectionLease(connection, transaction: null, ownsConnection: true);
    }
}

public sealed class SqlConnectionLease : IAsyncDisposable
{
    public SqlConnectionLease(SqlConnection connection, IDbTransaction? transaction, bool ownsConnection)
    {
        Connection = connection;
        Transaction = transaction;
        OwnsConnection = ownsConnection;
    }

    public SqlConnection Connection { get; }
    public IDbTransaction? Transaction { get; }
    public bool OwnsConnection { get; }

    public async ValueTask DisposeAsync()
    {
        if (OwnsConnection)
        {
            await Connection.DisposeAsync();
        }
    }
}
