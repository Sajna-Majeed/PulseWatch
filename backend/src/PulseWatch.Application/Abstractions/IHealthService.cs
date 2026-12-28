using PulseWatch.Application.Contracts;

namespace PulseWatch.Application.Abstractions;

public interface IHealthService
{
    Task<HealthStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);
}
