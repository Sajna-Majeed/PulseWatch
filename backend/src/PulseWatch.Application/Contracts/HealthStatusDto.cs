namespace PulseWatch.Application.Contracts;

public sealed class HealthStatusDto
{
    public required string Status { get; init; }
    public required string Api { get; init; }
    public required string Database { get; init; }
    public required DateTime TimestampUtc { get; init; }
}
