namespace PulseWatch.Application.Contracts.Anomalies;

public sealed class ResponseTimePoint
{
    public required DateTime TimestampUtc { get; init; }
    public required float Value { get; init; }
}
