using PulseWatch.Application.Abstractions.Persistence;

namespace PulseWatch.Infrastructure.Persistence;

public sealed class SqlUnitOfWork : IUnitOfWork
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public SqlUnitOfWork(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        if (SqlAmbientContext.Current is not null)
        {
            await action(cancellationToken);
            return;
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        SqlAmbientContext.Current = new SqlAmbientState
        {
            Connection = connection,
            Transaction = transaction
        };

        try
        {
            await action(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            SqlAmbientContext.Current = null;
        }
    }
}
