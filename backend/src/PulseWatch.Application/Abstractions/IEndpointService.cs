using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Endpoints;

namespace PulseWatch.Application.Abstractions;

public interface IEndpointService
{
    Task<EndpointDto> CreateAsync(CreateEndpointRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<EndpointDto>> ListAsync(EndpointListQuery query, CancellationToken cancellationToken = default);
    Task<EndpointDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EndpointDto> UpdateAsync(Guid id, UpdateEndpointRequest request, CancellationToken cancellationToken = default);
    Task<EndpointDto> EnableAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EndpointDto> DisableAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
