using PulseWatch.Application.Contracts.Telemetry;

namespace PulseWatch.Application.Abstractions;

public interface ITelemetrySimulator
{
    TelemetryObservation Generate(Guid endpointId, DateTime bucketTimeUtc);
    string ResolveScenario(DateTime bucketTimeUtc);
}
