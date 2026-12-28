namespace PulseWatch.Domain.Telemetry;

public sealed class TimeSeriesPoint
{
    public required DateTime TimestampUtc { get; init; }
    public required float Value { get; init; }
}

public sealed class TimeSeriesSegment
{
    public required IReadOnlyList<TimeSeriesPoint> Points { get; init; }
    public required int GapCountBefore { get; init; }
}

public static class TimeSeriesPreparation
{
    public static IReadOnlyList<TimeSeriesSegment> SplitContiguousMinutes(IEnumerable<TimeSeriesPoint> observations)
    {
        var ordered = observations
            .Select(point => new TimeSeriesPoint
            {
                TimestampUtc = MetricBucketRules.TruncateToMinute(point.TimestampUtc),
                Value = point.Value
            })
            .GroupBy(point => point.TimestampUtc)
            .Select(group => group.Last())
            .OrderBy(point => point.TimestampUtc)
            .ToList();

        var segments = new List<TimeSeriesSegment>();
        if (ordered.Count == 0)
        {
            return segments;
        }

        var current = new List<TimeSeriesPoint> { ordered[0] };
        var gapsBefore = 0;

        for (var index = 1; index < ordered.Count; index++)
        {
            var previous = ordered[index - 1];
            var point = ordered[index];
            var gapMinutes = (int)(point.TimestampUtc - previous.TimestampUtc).TotalMinutes;

            if (gapMinutes == 1)
            {
                current.Add(point);
                continue;
            }

            segments.Add(new TimeSeriesSegment { Points = current, GapCountBefore = gapsBefore });
            gapsBefore = Math.Max(0, gapMinutes - 1);
            current = [point];
        }

        segments.Add(new TimeSeriesSegment { Points = current, GapCountBefore = gapsBefore });
        return segments;
    }

    public static (IReadOnlyList<TimeSeriesPoint> Train, IReadOnlyList<TimeSeriesPoint> Test) ChronologicalSplit(
        IReadOnlyList<TimeSeriesPoint> points,
        int testCount)
    {
        if (testCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(testCount), "Test holdout must be at least one observation.");
        }

        if (points.Count <= testCount)
        {
            throw new InvalidOperationException("Chronological split needs more observations than the test holdout.");
        }

        var trainCount = points.Count - testCount;
        return (points.Take(trainCount).ToList(), points.Skip(trainCount).ToList());
    }
}
