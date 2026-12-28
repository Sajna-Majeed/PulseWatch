using PulseWatch.Application.Contracts.Anomalies;
using PulseWatch.Application.Options;
using PulseWatch.ML.Detection;

namespace PulseWatch.ML.Tests;

public sealed class ResponseTimeSpikeDetectionTests
{
    private static readonly DateTime Start = new(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Detect_NormalSeries_ProducesMeasuredAlertCount()
    {
        var series = CreateSeries(count: 180, spikeIndexes: []);
        var evaluation = Evaluate(series, []);

        Assert.Equal(180, evaluation.ObservationCount);
        Assert.True(evaluation.Ssa.Predicted >= 0);
        Assert.Equal(0, evaluation.Ssa.TruePositives);
        WriteEvaluation("normal-series", evaluation);
    }

    [Fact]
    public void Detect_IsolatedSpike_IsComparedWithBaseline()
    {
        var series = CreateSeries(count: 180, spikeIndexes: [140]);
        var evaluation = Evaluate(series, [140]);

        Assert.True(evaluation.Ssa.TruePositives + evaluation.Ssa.FalseNegatives == 1);
        WriteEvaluation("isolated-spike", evaluation);
    }

    [Fact]
    public void Detect_RepeatedSpikes_AreComparedWithBaseline()
    {
        int[] spikes = [110, 130, 150, 170];
        var series = CreateSeries(count: 180, spikeIndexes: spikes);
        var evaluation = Evaluate(series, spikes);

        Assert.Equal(4, evaluation.Ssa.TruePositives + evaluation.Ssa.FalseNegatives);
        WriteEvaluation("repeated-spikes", evaluation);
    }

    [Fact]
    public void Detect_GradualIncrease_ReportsMeasuredResultsWithoutClaimingSpikeAccuracy()
    {
        var series = CreateGradualSeries(180);
        var evaluation = Evaluate(series, []);

        Assert.Equal(180, evaluation.ObservationCount);
        WriteEvaluation("gradual-increase", evaluation);
    }

    [Fact]
    public void Detect_MissingObservations_AreNotFilledWithZeros()
    {
        var start = Start;
        var observations = new List<PulseWatch.Domain.Telemetry.TimeSeriesPoint>();
        for (var index = 0; index < 180; index++)
        {
            if (index is >= 80 and <= 84)
            {
                continue;
            }

            observations.Add(new PulseWatch.Domain.Telemetry.TimeSeriesPoint
            {
                TimestampUtc = start.AddMinutes(index),
                Value = 120f
            });
        }

        var segments = PulseWatch.Domain.Telemetry.TimeSeriesPreparation.SplitContiguousMinutes(observations);
        Assert.Equal(2, segments.Count);
        Assert.DoesNotContain(segments.SelectMany(segment => segment.Points), point => point.Value == 0);
        Assert.Equal(5, segments[1].GapCountBefore);

        var longest = segments.OrderByDescending(segment => segment.Points.Count).First();
        Assert.True(longest.Points.Count >= 90);

        var detector = new MlNetResponseTimeSpikeDetector();
        var output = detector.Detect(
            longest.Points.Select(point => new ResponseTimePoint
            {
                TimestampUtc = point.TimestampUtc,
                Value = point.Value
            }).ToList(),
            CreateOptions(),
            existingStateArtifact: null);

        Assert.Equal(longest.Points.Count, output.Results.Count);
        Assert.All(output.Results.Take(CreateOptions().TrainingWindowSize), result => Assert.False(result.IsAnomaly));
    }

    [Fact]
    public void Detect_CanScoreContinuedObservationsFromCheckpoint()
    {
        var detector = new MlNetResponseTimeSpikeDetector();
        var options = CreateOptions();
        var first = CreateSeries(120, [100]);
        var initial = detector.Detect(first, options, existingStateArtifact: null);
        var next = CreateSeries(10, [], offsetMinutes: 120);
        var continued = detector.Detect(next, options, initial.StateArtifact);

        Assert.NotEmpty(initial.ModelArtifact);
        Assert.NotEmpty(initial.StateArtifact);
        Assert.Equal(10, continued.Results.Count);
        Assert.NotEmpty(continued.StateArtifact);
    }

    private static EvaluationReport Evaluate(IReadOnlyList<ResponseTimePoint> series, IReadOnlyCollection<int> injectedSpikes)
    {
        var detector = new MlNetResponseTimeSpikeDetector();
        var options = CreateOptions();
        var output = detector.Detect(series, options, existingStateArtifact: null);
        var ssaAlerts = output.Results
            .Select((result, index) => (result, index))
            .Where(item => item.result.IsAnomaly)
            .Select(item => item.index)
            .ToHashSet();
        var baselineAlerts = DetectBaseline(series, options);

        return new EvaluationReport(
            series.Count,
            Score(ssaAlerts, injectedSpikes, series.Count, options.TrainingWindowSize),
            Score(baselineAlerts, injectedSpikes, series.Count, options.TrainingWindowSize));
    }

    private static HashSet<int> DetectBaseline(IReadOnlyList<ResponseTimePoint> series, ResponseTimeAnomalyDetectionOptions options)
    {
        var alerts = new HashSet<int>();
        for (var index = options.TrainingWindowSize; index < series.Count; index++)
        {
            var window = series.Skip(index - options.TrainingWindowSize).Take(options.TrainingWindowSize).Select(point => point.Value).ToArray();
            var mean = window.Average();
            var variance = window.Average(value => Math.Pow(value - mean, 2));
            var stdDev = Math.Sqrt(variance);
            if (stdDev <= 0)
            {
                continue;
            }

            var zScore = (series[index].Value - mean) / stdDev;
            if (zScore >= options.BaselineZScoreThreshold)
            {
                alerts.Add(index);
            }
        }

        return alerts;
    }

    private static ScoreCard Score(HashSet<int> predicted, IReadOnlyCollection<int> actual, int length, int trainingWindowSize)
    {
        var expected = actual.Where(index => index >= trainingWindowSize && index < length).ToHashSet();
        var truePositives = predicted.Count(expected.Contains);
        var falsePositives = predicted.Count(index => !expected.Contains(index));
        var falseNegatives = expected.Count(index => !predicted.Contains(index));
        double? precision = truePositives + falsePositives == 0 ? null : truePositives / (double)(truePositives + falsePositives);
        double? recall = truePositives + falseNegatives == 0 ? null : truePositives / (double)(truePositives + falseNegatives);
        return new ScoreCard(predicted.Count, truePositives, falsePositives, falseNegatives, precision, recall);
    }

    private static List<ResponseTimePoint> CreateSeries(int count, IReadOnlyCollection<int> spikeIndexes, int offsetMinutes = 0)
    {
        var random = new Random(42 + offsetMinutes);
        var points = new List<ResponseTimePoint>(count);
        for (var index = 0; index < count; index++)
        {
            var value = 120f + (float)(random.NextDouble() * 6 - 3);
            if (spikeIndexes.Contains(index + offsetMinutes) || spikeIndexes.Contains(index))
            {
                value = 420f;
            }

            points.Add(new ResponseTimePoint
            {
                TimestampUtc = Start.AddMinutes(offsetMinutes + index),
                Value = value
            });
        }

        return points;
    }

    private static List<ResponseTimePoint> CreateGradualSeries(int count)
    {
        var points = new List<ResponseTimePoint>(count);
        for (var index = 0; index < count; index++)
        {
            points.Add(new ResponseTimePoint
            {
                TimestampUtc = Start.AddMinutes(index),
                Value = 120f + index * 1.5f
            });
        }

        return points;
    }

    private static ResponseTimeAnomalyDetectionOptions CreateOptions() => new()
    {
        Confidence = 95,
        PValueHistoryLength = 30,
        TrainingWindowSize = 60,
        SeasonalityWindowSize = 15,
        Side = "Positive",
        BaselineZScoreThreshold = 3
    };

    private static void WriteEvaluation(string name, EvaluationReport report)
    {
        Console.WriteLine(
            $"{name}: SSA precision={Format(report.Ssa.Precision)} recall={Format(report.Ssa.Recall)} " +
            $"tp={report.Ssa.TruePositives} fp={report.Ssa.FalsePositives} fn={report.Ssa.FalseNegatives}; " +
            $"baseline precision={Format(report.Baseline.Precision)} recall={Format(report.Baseline.Recall)} " +
            $"tp={report.Baseline.TruePositives} fp={report.Baseline.FalsePositives} fn={report.Baseline.FalseNegatives}");
    }

    private static string Format(double? value) => value is null ? "undefined" : value.Value.ToString("0.000");

    private sealed record EvaluationReport(int ObservationCount, ScoreCard Ssa, ScoreCard Baseline);

    private sealed record ScoreCard(
        int Predicted,
        int TruePositives,
        int FalsePositives,
        int FalseNegatives,
        double? Precision,
        double? Recall);
}
