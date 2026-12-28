using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Contracts;

namespace PulseWatch.Application.Services;

public sealed class HealthService : IHealthService
{
    private readonly IDatabaseHealthProbe _databaseHealthProbe;

    public HealthService(IDatabaseHealthProbe databaseHealthProbe)
    {
        _databaseHealthProbe = databaseHealthProbe;
    }

    public async Task<HealthStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var databaseAvailable = await _databaseHealthProbe.CanConnectAsync(cancellationToken);

        return new HealthStatusDto
        {
            Status = databaseAvailable ? "Healthy" : "Degraded",
            Api = "Healthy",
            Database = databaseAvailable ? "Healthy" : "Unavailable",
            TimestampUtc = DateTime.UtcNow
        };
    }
}
