using PulseWatch.Domain.Entities;

namespace PulseWatch.Application.Abstractions.Persistence;

public interface IMonitoredEndpointRepository
{
    Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default);
    Task InsertAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default);
    Task UpdateAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
