using Dapper;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Domain.Entities;

namespace PulseWatch.Infrastructure.Persistence.Repositories;

public sealed class ModelRunRepository : IModelRunRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public ModelRunRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<ModelRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, ModelType, ModelVersion, ModelPath, TrainingStartedAt, TrainingCompletedAt,
                   TrainingRecordCount, EvaluationMetrics, Status, IsActive, EndpointId, CreatedAt
            FROM dbo.ModelRun
            WHERE Id = @Id
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleOrDefaultAsync<ModelRun>(
            new CommandDefinition(sql, new { Id = id }, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task<ModelRun?> GetActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TOP (1) Id, ModelType, ModelVersion, ModelPath, TrainingStartedAt, TrainingCompletedAt,
                   TrainingRecordCount, EvaluationMetrics, Status, IsActive, EndpointId, CreatedAt
            FROM dbo.ModelRun
            WHERE ModelType = @ModelType
              AND IsActive = 1
              AND ((@EndpointId IS NULL AND EndpointId IS NULL) OR EndpointId = @EndpointId)
            ORDER BY ModelVersion DESC
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleOrDefaultAsync<ModelRun>(
            new CommandDefinition(
                sql,
                new { ModelType = modelType, EndpointId = endpointId },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }

    public Task<IReadOnlyList<ModelRun>> ListAsync(string? modelType, CancellationToken cancellationToken = default) =>
        ListAsync(modelType, endpointId: null, cancellationToken);

    public async Task<IReadOnlyList<ModelRun>> ListAsync(
        string? modelType,
        Guid? endpointId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, ModelType, ModelVersion, ModelPath, TrainingStartedAt, TrainingCompletedAt,
                   TrainingRecordCount, EvaluationMetrics, Status, IsActive, EndpointId, CreatedAt
            FROM dbo.ModelRun
            WHERE (@ModelType IS NULL OR ModelType = @ModelType)
              AND (@EndpointId IS NULL OR EndpointId = @EndpointId)
            ORDER BY TrainingStartedAt DESC
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var rows = await lease.Connection.QueryAsync<ModelRun>(
            new CommandDefinition(
                sql,
                new { ModelType = modelType, EndpointId = endpointId },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task InsertAsync(ModelRun modelRun, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.ModelRun
                (Id, ModelType, ModelVersion, ModelPath, TrainingStartedAt, TrainingCompletedAt,
                 TrainingRecordCount, EvaluationMetrics, Status, IsActive, EndpointId, CreatedAt)
            VALUES
                (@Id, @ModelType, @ModelVersion, @ModelPath, @TrainingStartedAt, @TrainingCompletedAt,
                 @TrainingRecordCount, @EvaluationMetrics, @Status, @IsActive, @EndpointId, @CreatedAt)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, modelRun, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task UpdateAsync(ModelRun modelRun, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.ModelRun
            SET ModelPath = @ModelPath,
                TrainingCompletedAt = @TrainingCompletedAt,
                TrainingRecordCount = @TrainingRecordCount,
                EvaluationMetrics = @EvaluationMetrics,
                Status = @Status,
                IsActive = @IsActive
            WHERE Id = @Id
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(sql, modelRun, lease.Transaction, cancellationToken: cancellationToken));
    }

    public async Task<int> GetNextVersionAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT ISNULL(MAX(ModelVersion), 0) + 1
            FROM dbo.ModelRun
            WHERE ModelType = @ModelType
              AND ((@EndpointId IS NULL AND EndpointId IS NULL) OR EndpointId = @EndpointId)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new { ModelType = modelType, EndpointId = endpointId },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }

    public async Task DeactivateActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.ModelRun
            SET IsActive = 0
            WHERE ModelType = @ModelType
              AND IsActive = 1
              AND ((@EndpointId IS NULL AND EndpointId IS NULL) OR EndpointId = @EndpointId)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        await lease.Connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { ModelType = modelType, EndpointId = endpointId },
                lease.Transaction,
                cancellationToken: cancellationToken));
    }

    public async Task<bool> HasOpenJobAsync(string modelType, Guid endpointId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.ModelRun
                WHERE ModelType = @ModelType
                  AND EndpointId = @EndpointId
                  AND Status IN ('Pending', 'Training')
            ) THEN 1 ELSE 0 END
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        var exists = await lease.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new { ModelType = modelType, EndpointId = endpointId },
                lease.Transaction,
                cancellationToken: cancellationToken));
        return exists == 1;
    }

    public async Task<ModelRun?> TryClaimNextPendingAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            ;WITH next AS (
                SELECT TOP (1) Id
                FROM dbo.ModelRun WITH (ROWLOCK, READPAST, UPDLOCK)
                WHERE Status = 'Pending'
                ORDER BY CreatedAt
            )
            UPDATE dbo.ModelRun
            SET Status = 'Training',
                TrainingStartedAt = SYSUTCDATETIME(),
                IsActive = 0
            OUTPUT inserted.Id, inserted.ModelType, inserted.ModelVersion, inserted.ModelPath,
                   inserted.TrainingStartedAt, inserted.TrainingCompletedAt, inserted.TrainingRecordCount,
                   inserted.EvaluationMetrics, inserted.Status, inserted.IsActive, inserted.EndpointId,
                   inserted.CreatedAt
            WHERE Id IN (SELECT Id FROM next)
            """;

        await using var lease = await _connectionFactory.OpenAsync(cancellationToken);
        return await lease.Connection.QuerySingleOrDefaultAsync<ModelRun>(
            new CommandDefinition(sql, transaction: lease.Transaction, cancellationToken: cancellationToken));
    }
}
