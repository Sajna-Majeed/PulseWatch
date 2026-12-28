namespace PulseWatch.Application.Contracts.Anomalies;

public sealed class SpikeDetectorOutput
{
    public required IReadOnlyList<SpikeDetectionResult> Results { get; init; }
    public required byte[] ModelArtifact { get; init; }
    public required byte[] StateArtifact { get; init; }
    public required int TrainingRecordCount { get; init; }
    public DateTime? LastObservationTimeUtc { get; init; }
}
