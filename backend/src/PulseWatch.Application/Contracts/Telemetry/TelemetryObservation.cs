namespace PulseWatch.Application.Contracts.Telemetry;

public sealed record TelemetryObservation
{
    public required Guid EndpointId { get; init; }
    public required DateTime TimestampUtc { get; init; }
    public required int RequestCount { get; init; }
    public required int SuccessCount { get; init; }
    public required int ErrorCount { get; init; }
    public required decimal AverageResponseTimeMs { get; init; }
    public required decimal MaximumResponseTimeMs { get; init; }
    public required decimal P95ResponseTimeMs { get; init; }
    public required int Http5xxCount { get; init; }
}
