using Microsoft.ML;

namespace PulseWatch.ML.Tests;

public sealed class MlContextSmokeTests
{
    [Fact]
    public void MlContext_CanBeCreated_WithFixedSeed()
    {
        var context = new MLContext(seed: 42);

        Assert.NotNull(context);
        Assert.NotNull(context.AnomalyDetection);
        Assert.NotNull(context.Forecasting);
    }
}
