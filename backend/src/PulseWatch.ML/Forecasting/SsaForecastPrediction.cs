using Microsoft.ML.Data;

namespace PulseWatch.ML.Forecasting;

internal sealed class SsaForecastPrediction
{
    [VectorType]
    public float[] Forecast { get; set; } = [];

    [VectorType]
    public float[] ConfidenceLowerBound { get; set; } = [];

    [VectorType]
    public float[] ConfidenceUpperBound { get; set; } = [];
}

internal sealed class SsaForecastPredictionWithoutBounds
{
    [VectorType]
    public float[] Forecast { get; set; } = [];
}
