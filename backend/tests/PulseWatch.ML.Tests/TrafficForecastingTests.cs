using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using PulseWatch.Application.Contracts.Forecasts;
using PulseWatch.Application.Options;
using PulseWatch.Domain.Telemetry;
using PulseWatch.ML.Forecasting;

namespace PulseWatch.ML.Tests;

public sealed class TrafficForecastingTests
{
    private static readonly DateTime Start = new(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TrainAndForecast_ProducesOnePredictionPerMinuteWithBounds()
    {
        var series = CreateSeasonalSeries(180);
        var output = new MlNetTrafficForecaster().TrainAndForecast(series, CreateOptions(), horizon: 30);

        Assert.Equal(30, output.Predictions.Count);
        Assert.Equal(Enumerable.Range(1, 30), output.Predictions.Select(item => item.Step));
        Assert.All(output.Predictions, prediction =>
        {
            Assert.NotNull(prediction.LowerBound);
            Assert.NotNull(prediction.UpperBound);
            Assert.True(prediction.LowerBound <= prediction.UpperBound);
        });
        Assert.NotEmpty(output.ModelArtifact);
        Assert.Equal(180, output.TrainingRecordCount);
    }

    [Fact]
    public void Evaluate_UsesChronologicalHoldoutAndComparesWithRecentAverageBaseline()
    {
        var series = CreateSeasonalSeries(180);
        var points = series.Select(point => new TimeSeriesPoint
        {
            TimestampUtc = point.TimestampUtc,
            Value = point.RequestCount
        }).ToList();
        var (train, test) = TimeSeriesPreparation.ChronologicalSplit(points, 30);
        var options = CreateOptions();
        var forecast = new MlNetTrafficForecaster().TrainAndForecast(
            train.Select(point => new TrafficPoint { TimestampUtc = point.TimestampUtc, RequestCount = point.Value }).ToList(),
            options,
            horizon: test.Count);

        var actual = test.Select(point => (double)point.Value).ToArray();
        var predicted = forecast.Predictions.Select(item => (double)item.PredictedRequestCount).ToArray();
        var baseline = ForecastEvaluation.RecentAverageBaseline(
            train.Select(point => (double)point.Value).ToArray(),
            options.BaselineWindow,
            test.Count);
        var modelMetrics = ForecastEvaluation.Measure(actual, predicted);
        var baselineMetrics = ForecastEvaluation.Measure(actual, baseline);

        Assert.Equal(150, train.Count);
        Assert.Equal(30, test.Count);
        Assert.True(train[^1].TimestampUtc < test[0].TimestampUtc);
        Assert.True(modelMetrics.MeanAbsoluteError >= 0);
        Assert.True(modelMetrics.RootMeanSquaredError >= 0);
        Assert.NotNull(modelMetrics.MeanAbsolutePercentageError);
        Assert.True(baselineMetrics.MeanAbsoluteError >= 0);

        Console.WriteLine(
            $"seasonal-holdout: SSA MAE={modelMetrics.MeanAbsoluteError:0.000} RMSE={modelMetrics.RootMeanSquaredError:0.000} " +
            $"MAPE={modelMetrics.MeanAbsolutePercentageError:0.000}; " +
            $"baseline MAE={baselineMetrics.MeanAbsoluteError:0.000} RMSE={baselineMetrics.RootMeanSquaredError:0.000} " +
            $"MAPE={baselineMetrics.MeanAbsolutePercentageError:0.000}");
    }

    [Fact]
    public void Evaluate_NoisySeasonalSeries_ReportsMeasuredHoldoutMetrics()
    {
        var series = CreateNoisySeasonalSeries(180);
        var points = series.Select(point => new TimeSeriesPoint
        {
            TimestampUtc = point.TimestampUtc,
            Value = point.RequestCount
        }).ToList();
        var (train, test) = TimeSeriesPreparation.ChronologicalSplit(points, 30);
        var options = CreateOptions();
        var forecast = new MlNetTrafficForecaster().TrainAndForecast(
            train.Select(point => new TrafficPoint { TimestampUtc = point.TimestampUtc, RequestCount = point.Value }).ToList(),
            options,
            horizon: test.Count);

        var actual = test.Select(point => (double)point.Value).ToArray();
        var predicted = forecast.Predictions.Select(item => (double)item.PredictedRequestCount).ToArray();
        var baseline = ForecastEvaluation.RecentAverageBaseline(
            train.Select(point => (double)point.Value).ToArray(),
            options.BaselineWindow,
            test.Count);
        var modelMetrics = ForecastEvaluation.Measure(actual, predicted);
        var baselineMetrics = ForecastEvaluation.Measure(actual, baseline);

        Assert.True(modelMetrics.MeanAbsoluteError >= 0);
        Assert.True(baselineMetrics.MeanAbsoluteError >= 0);
        Console.WriteLine(
            $"noisy-seasonal-holdout: SSA MAE={modelMetrics.MeanAbsoluteError:0.000} RMSE={modelMetrics.RootMeanSquaredError:0.000} " +
            $"MAPE={Format(modelMetrics.MeanAbsolutePercentageError)}; " +
            $"baseline MAE={baselineMetrics.MeanAbsoluteError:0.000} RMSE={baselineMetrics.RootMeanSquaredError:0.000} " +
            $"MAPE={Format(baselineMetrics.MeanAbsolutePercentageError)}");
    }

    [Fact]
    public void MissingObservations_AreNotFilledWithZerosBeforeForecasting()
    {
        var observations = new List<TimeSeriesPoint>();
        for (var index = 0; index < 260; index++)
        {
            if (index is >= 90 and <= 94)
            {
                continue;
            }

            observations.Add(new TimeSeriesPoint
            {
                TimestampUtc = Start.AddMinutes(index),
                Value = 40 + (index % 15)
            });
        }

        var segments = TimeSeriesPreparation.SplitContiguousMinutes(observations);
        Assert.Equal(2, segments.Count);
        Assert.DoesNotContain(segments.SelectMany(segment => segment.Points), point => point.Value == 0);
        Assert.Equal(5, segments[1].GapCountBefore);

        var longest = segments.OrderByDescending(segment => segment.Points.Count).First();
        Assert.True(longest.Points.Count >= 120);

        var output = new MlNetTrafficForecaster().TrainAndForecast(
            longest.Points.Select(point => new TrafficPoint
            {
                TimestampUtc = point.TimestampUtc,
                RequestCount = point.Value
            }).ToList(),
            CreateOptions(),
            horizon: 30);

        Assert.Equal(30, output.Predictions.Count);
    }

    [Fact]
    public void SavedForecastArtifact_ReloadsAndKeepsTheSameHorizon()
    {
        var series = CreateSeasonalSeries(180);
        var forecaster = new MlNetTrafficForecaster();
        var output = forecaster.TrainAndForecast(series, CreateOptions(), horizon: 30);

        using var stream = new MemoryStream(output.ModelArtifact);
        var mlContext = new MLContext(seed: 42);
        var reloaded = mlContext.Model.Load(stream, out _);
        var engine = reloaded.CreateTimeSeriesEngine<RequestCountObservation, SsaForecastPrediction>(mlContext);
        var forecast = engine.Predict();

        Assert.True(forecast.Forecast.Length >= 30);
        Assert.Equal(output.Predictions[0].PredictedRequestCount, forecast.Forecast[0], 3);
    }

    private static List<TrafficPoint> CreateSeasonalSeries(int count)
    {
        var points = new List<TrafficPoint>(count);
        for (var index = 0; index < count; index++)
        {
            var seasonal = 8 * Math.Sin(2 * Math.PI * index / 15.0);
            points.Add(new TrafficPoint
            {
                TimestampUtc = Start.AddMinutes(index),
                RequestCount = (float)(40 + seasonal)
            });
        }

        return points;
    }

    private static List<TrafficPoint> CreateNoisySeasonalSeries(int count)
    {
        var random = new Random(42);
        var points = new List<TrafficPoint>(count);
        for (var index = 0; index < count; index++)
        {
            var seasonal = 8 * Math.Sin(2 * Math.PI * index / 15.0);
            var noise = random.NextDouble() * 4 - 2;
            points.Add(new TrafficPoint
            {
                TimestampUtc = Start.AddMinutes(index),
                RequestCount = (float)(40 + seasonal + noise)
            });
        }

        return points;
    }

    private static string Format(double? value) => value is null ? "undefined" : value.Value.ToString("0.000");

    private static TrafficForecastingOptions CreateOptions() => new()
    {
        Horizon = 30,
        WindowSize = 15,
        SeriesLength = 60,
        TrainSize = 120,
        ConfidenceLevel = 0.95f,
        EnableConfidenceBounds = true,
        TestHoldoutMinutes = 30,
        MinimumObservations = 150,
        BaselineWindow = 30
    };
}
