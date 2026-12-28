using PulseWatch.Domain.Telemetry;

namespace PulseWatch.UnitTests;

public sealed class TimeSeriesPreparationTests
{
    [Fact]
    public void SplitContiguousMinutes_OrdersPointsAndSplitsOnGaps()
    {
        var start = new DateTime(2026, 12, 28, 8, 0, 0, DateTimeKind.Utc);
        var segments = TimeSeriesPreparation.SplitContiguousMinutes(
        [
            new TimeSeriesPoint { TimestampUtc = start.AddMinutes(3), Value = 130 },
            new TimeSeriesPoint { TimestampUtc = start, Value = 120 },
            new TimeSeriesPoint { TimestampUtc = start.AddMinutes(1), Value = 121 },
            new TimeSeriesPoint { TimestampUtc = start.AddMinutes(5), Value = 140 }
        ]);

        Assert.Equal(3, segments.Count);
        Assert.Equal(2, segments[0].Points.Count);
        Assert.Single(segments[1].Points);
        Assert.Equal(1, segments[1].GapCountBefore);
        Assert.Single(segments[2].Points);
        Assert.Equal(1, segments[2].GapCountBefore);
    }
}
