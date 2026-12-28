using PulseWatch.Domain.Entities;

namespace PulseWatch.Application.Abstractions.Persistence;

public interface IModelRunRepository
{
    Task<ModelRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ModelRun?> GetActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ModelRun>> ListAsync(string? modelType, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ModelRun>> ListAsync(string? modelType, Guid? endpointId, CancellationToken cancellationToken = default);
    Task InsertAsync(ModelRun modelRun, CancellationToken cancellationToken = default);
    Task UpdateAsync(ModelRun modelRun, CancellationToken cancellationToken = default);
    Task<int> GetNextVersionAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default);
    Task DeactivateActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default);
    Task<bool> HasOpenJobAsync(string modelType, Guid endpointId, CancellationToken cancellationToken = default);
    Task<ModelRun?> TryClaimNextPendingAsync(CancellationToken cancellationToken = default);
}
