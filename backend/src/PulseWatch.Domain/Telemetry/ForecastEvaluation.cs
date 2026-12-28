namespace PulseWatch.Domain.Telemetry;

public sealed class ForecastMetricSet
{
    public required double MeanAbsoluteError { get; init; }
    public required double RootMeanSquaredError { get; init; }
    public double? MeanAbsolutePercentageError { get; init; }
}

public static class ForecastEvaluation
{
    public static ForecastMetricSet Measure(IReadOnlyList<double> actual, IReadOnlyList<double> predicted)
    {
        if (actual.Count == 0 || actual.Count != predicted.Count)
        {
            throw new InvalidOperationException("Forecast evaluation needs equally sized actual and predicted series.");
        }

        var absoluteErrors = new double[actual.Count];
        var squaredErrors = new double[actual.Count];
        var percentageErrors = new List<double>(actual.Count);
        var mapeDefined = true;

        for (var index = 0; index < actual.Count; index++)
        {
            var error = predicted[index] - actual[index];
            absoluteErrors[index] = Math.Abs(error);
            squaredErrors[index] = error * error;

            if (actual[index] == 0)
            {
                mapeDefined = false;
                continue;
            }

            percentageErrors.Add(Math.Abs(error / actual[index]));
        }

        return new ForecastMetricSet
        {
            MeanAbsoluteError = absoluteErrors.Average(),
            RootMeanSquaredError = Math.Sqrt(squaredErrors.Average()),
            MeanAbsolutePercentageError = mapeDefined ? percentageErrors.Average() * 100 : null
        };
    }

    public static IReadOnlyList<double> RecentAverageBaseline(IReadOnlyList<double> trainingValues, int window, int horizon)
    {
        if (trainingValues.Count == 0)
        {
            throw new InvalidOperationException("The baseline needs at least one training observation.");
        }

        var take = Math.Min(Math.Max(window, 1), trainingValues.Count);
        var average = trainingValues.Skip(trainingValues.Count - take).Average();
        return Enumerable.Repeat(average, horizon).ToArray();
    }
}
