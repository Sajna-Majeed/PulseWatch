using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Contracts.Forecasts;
using PulseWatch.Application.Options;

namespace PulseWatch.ML.Forecasting;

public sealed class MlNetTrafficForecaster : ITrafficForecaster
{
    public TrafficForecastModelOutput TrainAndForecast(
        IReadOnlyList<TrafficPoint> chronologicalPoints,
        TrafficForecastingOptions options,
        int horizon)
    {
        if (chronologicalPoints.Count < options.TrainSize)
        {
            throw new InvalidOperationException(
                $"SSA forecasting needs at least {options.TrainSize} chronological request-count observations.");
        }

        EnsureChronological(chronologicalPoints);
        ValidateOptions(options, chronologicalPoints.Count, horizon);

        var mlContext = new MLContext(seed: 42);
        var trainingRows = chronologicalPoints.Select(point => new RequestCountObservation
        {
            RequestCount = point.RequestCount
        });
        var trainingView = mlContext.Data.LoadFromEnumerable(trainingRows);
        var trainSize = chronologicalPoints.Count;

        ITransformer model = options.EnableConfidenceBounds
            ? mlContext.Forecasting.ForecastBySsa(
                    outputColumnName: nameof(SsaForecastPrediction.Forecast),
                    inputColumnName: nameof(RequestCountObservation.RequestCount),
                    windowSize: options.WindowSize,
                    seriesLength: options.SeriesLength,
                    trainSize: trainSize,
                    horizon: horizon,
                    confidenceLevel: options.ConfidenceLevel,
                    confidenceLowerBoundColumn: nameof(SsaForecastPrediction.ConfidenceLowerBound),
                    confidenceUpperBoundColumn: nameof(SsaForecastPrediction.ConfidenceUpperBound))
                .Fit(trainingView)
            : mlContext.Forecasting.ForecastBySsa(
                    outputColumnName: nameof(SsaForecastPredictionWithoutBounds.Forecast),
                    inputColumnName: nameof(RequestCountObservation.RequestCount),
                    windowSize: options.WindowSize,
                    seriesLength: options.SeriesLength,
                    trainSize: trainSize,
                    horizon: horizon,
                    confidenceLevel: options.ConfidenceLevel)
                .Fit(trainingView);

        using var modelStream = new MemoryStream();
        mlContext.Model.Save(model, trainingView.Schema, modelStream);

        var predictions = options.EnableConfidenceBounds
            ? PredictWithBounds(mlContext, model, horizon)
            : PredictWithoutBounds(mlContext, model, horizon);

        using var checkpointStream = new MemoryStream();
        if (options.EnableConfidenceBounds)
        {
            var engine = model.CreateTimeSeriesEngine<RequestCountObservation, SsaForecastPrediction>(mlContext);
            engine.CheckPoint(mlContext, checkpointStream);
        }
        else
        {
            var engine = model.CreateTimeSeriesEngine<RequestCountObservation, SsaForecastPredictionWithoutBounds>(mlContext);
            engine.CheckPoint(mlContext, checkpointStream);
        }

        return new TrafficForecastModelOutput
        {
            Predictions = predictions,
            ModelArtifact = checkpointStream.Length > 0 ? checkpointStream.ToArray() : modelStream.ToArray(),
            TrainingRecordCount = trainSize
        };
    }

    private static IReadOnlyList<TrafficForecastPrediction> PredictWithBounds(
        MLContext mlContext,
        ITransformer model,
        int horizon)
    {
        var engine = model.CreateTimeSeriesEngine<RequestCountObservation, SsaForecastPrediction>(mlContext);
        var forecast = engine.Predict();
        EnsureHorizon(forecast.Forecast, horizon);

        var results = new List<TrafficForecastPrediction>(horizon);
        for (var index = 0; index < horizon; index++)
        {
            results.Add(new TrafficForecastPrediction
            {
                Step = index + 1,
                PredictedRequestCount = forecast.Forecast[index],
                LowerBound = forecast.ConfidenceLowerBound.Length > index ? forecast.ConfidenceLowerBound[index] : null,
                UpperBound = forecast.ConfidenceUpperBound.Length > index ? forecast.ConfidenceUpperBound[index] : null
            });
        }

        return results;
    }

    private static IReadOnlyList<TrafficForecastPrediction> PredictWithoutBounds(
        MLContext mlContext,
        ITransformer model,
        int horizon)
    {
        var engine = model.CreateTimeSeriesEngine<RequestCountObservation, SsaForecastPredictionWithoutBounds>(mlContext);
        var forecast = engine.Predict();
        EnsureHorizon(forecast.Forecast, horizon);

        return forecast.Forecast
            .Select((value, index) => new TrafficForecastPrediction
            {
                Step = index + 1,
                PredictedRequestCount = value
            })
            .ToList();
    }

    private static void EnsureHorizon(float[] forecast, int horizon)
    {
        if (forecast.Length < horizon)
        {
            throw new InvalidOperationException($"SSA forecasting returned {forecast.Length} values for a horizon of {horizon}.");
        }
    }

    private static void EnsureChronological(IReadOnlyList<TrafficPoint> points)
    {
        for (var index = 1; index < points.Count; index++)
        {
            if (points[index].TimestampUtc <= points[index - 1].TimestampUtc)
            {
                throw new InvalidOperationException("Request-count observations must be strictly chronological.");
            }
        }
    }

    private static void ValidateOptions(TrafficForecastingOptions options, int observationCount, int horizon)
    {
        if (horizon < 1)
        {
            throw new InvalidOperationException("Forecast horizon must be at least 1.");
        }

        if (options.WindowSize < 2 || options.SeriesLength < options.WindowSize * 2)
        {
            throw new InvalidOperationException("SSA series length must be at least twice the training window.");
        }

        if (observationCount < options.SeriesLength)
        {
            throw new InvalidOperationException("SSA forecasting needs at least seriesLength observations.");
        }

        if (options.ConfidenceLevel is <= 0 or >= 1)
        {
            throw new InvalidOperationException("Forecast confidence level must be between 0 and 1.");
        }
    }
}
