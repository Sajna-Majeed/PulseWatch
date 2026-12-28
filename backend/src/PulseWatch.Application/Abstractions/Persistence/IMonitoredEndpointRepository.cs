using PulseWatch.Domain.Entities;

namespace PulseWatch.Application.Abstractions.Persistence;

public interface IMonitoredEndpointRepository
{
    Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<MonitoredEndpoint?> GetByUrlAndMethodAsync(string baseUrl, string httpMethod, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonitoredEndpoint>> ListActiveAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<MonitoredEndpoint> Items, int TotalCount)> ListPagedAsync(
        string? search,
        bool? isActive,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
    Task<bool> HasDependentDataAsync(Guid id, CancellationToken cancellationToken = default);
    Task InsertAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default);
    Task UpdateAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    async Task<(int TotalCount, int ActiveCount)> CountAsync(CancellationToken cancellationToken = default)
    {
        var rows = await ListAsync(cancellationToken);
        return (rows.Count, rows.Count(item => item.IsActive));
    }
}
