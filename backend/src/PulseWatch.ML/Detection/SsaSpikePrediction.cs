using Microsoft.ML.Data;

namespace PulseWatch.ML.Detection;

internal sealed class SsaSpikePrediction
{
    [VectorType(3)]
    public double[] Prediction { get; set; } = [];
}
