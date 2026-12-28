namespace PulseWatch.Application.Contracts.Anomalies;

public sealed class SpikeDetectionResult
{
    public required DateTime TimestampUtc { get; init; }
    public required float ObservedValue { get; init; }
    public required double Alert { get; init; }
    public required double RawScore { get; init; }
    public required double PValue { get; init; }
    public required bool IsAnomaly { get; init; }
}
