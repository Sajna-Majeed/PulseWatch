using PulseWatch.Domain.Telemetry;

namespace PulseWatch.UnitTests;

public sealed class ForecastEvaluationTests
{
    [Fact]
    public void Measure_ComputesMaeRmseAndMape()
    {
        var metrics = ForecastEvaluation.Measure([10, 20, 30], [12, 18, 33]);

        Assert.Equal(7.0 / 3.0, metrics.MeanAbsoluteError, 6);
        Assert.Equal(Math.Sqrt((4 + 4 + 9) / 3.0), metrics.RootMeanSquaredError, 6);
        Assert.Equal(((0.2 + 0.1 + 0.1) / 3.0) * 100, metrics.MeanAbsolutePercentageError!.Value, 6);
    }

    [Fact]
    public void Measure_LeavesMapeUndefinedWhenAnyActualIsZero()
    {
        var metrics = ForecastEvaluation.Measure([0, 10], [1, 12]);

        Assert.Null(metrics.MeanAbsolutePercentageError);
        Assert.Equal(1.5, metrics.MeanAbsoluteError);
    }

    [Fact]
    public void RecentAverageBaseline_UsesOnlyTheLatestTrainingWindow()
    {
        var baseline = ForecastEvaluation.RecentAverageBaseline([1, 1, 10, 20, 30], window: 3, horizon: 2);

        Assert.Equal([20, 20], baseline);
    }

    [Fact]
    public void ChronologicalSplit_KeepsTimeOrderAndDoesNotShuffle()
    {
        var start = new DateTime(2026, 12, 28, 8, 0, 0, DateTimeKind.Utc);
        var points = Enumerable.Range(0, 10)
            .Select(index => new TimeSeriesPoint { TimestampUtc = start.AddMinutes(index), Value = index })
            .ToList();

        var (train, test) = TimeSeriesPreparation.ChronologicalSplit(points, 3);

        Assert.Equal(7, train.Count);
        Assert.Equal(3, test.Count);
        Assert.Equal(start, train[0].TimestampUtc);
        Assert.Equal(start.AddMinutes(6), train[^1].TimestampUtc);
        Assert.Equal(start.AddMinutes(7), test[0].TimestampUtc);
        Assert.Equal(start.AddMinutes(9), test[^1].TimestampUtc);
        Assert.True(train.Zip(train.Skip(1), (left, right) => left.TimestampUtc < right.TimestampUtc).All(ordered => ordered));
    }
}
