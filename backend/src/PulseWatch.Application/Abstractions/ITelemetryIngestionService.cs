using PulseWatch.Application.Contracts.Telemetry;

namespace PulseWatch.Application.Abstractions;

public interface ITelemetryIngestionService
{
    Task<bool> IngestAsync(TelemetryObservation observation, CancellationToken cancellationToken = default);
}
