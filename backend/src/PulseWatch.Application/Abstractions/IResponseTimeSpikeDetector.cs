using PulseWatch.Application.Contracts.Anomalies;
using PulseWatch.Application.Options;

namespace PulseWatch.Application.Abstractions;

public interface IResponseTimeSpikeDetector
{
    SpikeDetectorOutput Detect(
        IReadOnlyList<ResponseTimePoint> chronologicalPoints,
        ResponseTimeAnomalyDetectionOptions options,
        byte[]? existingStateArtifact);
}
