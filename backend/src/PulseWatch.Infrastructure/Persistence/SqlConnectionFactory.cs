using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using PulseWatch.Infrastructure.Options;

namespace PulseWatch.Infrastructure.Persistence;

public interface ISqlConnectionFactory
{
    SqlConnection CreateConnection();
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
}
