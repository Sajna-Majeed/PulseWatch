using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Contracts.Anomalies;
using PulseWatch.Application.Options;

namespace PulseWatch.ML.Detection;

public sealed class MlNetResponseTimeSpikeDetector : IResponseTimeSpikeDetector
{
    public SpikeDetectorOutput Detect(
        IReadOnlyList<ResponseTimePoint> chronologicalPoints,
        ResponseTimeAnomalyDetectionOptions options,
        byte[]? existingStateArtifact)
    {
        if (chronologicalPoints.Count == 0)
        {
            throw new InvalidOperationException("At least one response-time observation is required.");
        }

        EnsureChronological(chronologicalPoints);

        var mlContext = new MLContext(seed: 42);
        var side = ParseSide(options.Side);

        if (existingStateArtifact is { Length: > 0 })
        {
            return ScoreWithExistingState(mlContext, chronologicalPoints, existingStateArtifact);
        }

        if (chronologicalPoints.Count < options.TrainingWindowSize)
        {
            throw new InvalidOperationException(
                $"SSA spike detection needs at least {options.TrainingWindowSize} observations to initialize state.");
        }

        var trainingRows = chronologicalPoints
            .Take(options.TrainingWindowSize)
            .Select(point => new ResponseTimeObservation { Value = point.Value });
        var trainingView = mlContext.Data.LoadFromEnumerable(trainingRows);

        ITransformer model = mlContext.Transforms.DetectSpikeBySsa(
                outputColumnName: nameof(SsaSpikePrediction.Prediction),
                inputColumnName: nameof(ResponseTimeObservation.Value),
                confidence: options.Confidence,
                pvalueHistoryLength: options.PValueHistoryLength,
                trainingWindowSize: options.TrainingWindowSize,
                seasonalityWindowSize: options.SeasonalityWindowSize,
                side: side)
            .Fit(trainingView);

        using var modelStream = new MemoryStream();
        mlContext.Model.Save(model, trainingView.Schema, modelStream);

        var engine = model.CreateTimeSeriesEngine<ResponseTimeObservation, SsaSpikePrediction>(mlContext);
        var results = new List<SpikeDetectionResult>(chronologicalPoints.Count);

        for (var index = 0; index < chronologicalPoints.Count; index++)
        {
            var point = chronologicalPoints[index];
            if (index < options.TrainingWindowSize)
            {
                results.Add(CreateTrainingResult(point));
                continue;
            }

            results.Add(ScorePoint(engine, point));
        }

        using var stateStream = new MemoryStream();
        engine.CheckPoint(mlContext, stateStream);

        return new SpikeDetectorOutput
        {
            Results = results,
            ModelArtifact = modelStream.ToArray(),
            StateArtifact = stateStream.ToArray(),
            TrainingRecordCount = options.TrainingWindowSize,
            LastObservationTimeUtc = chronologicalPoints[^1].TimestampUtc
        };
    }

    private static SpikeDetectorOutput ScoreWithExistingState(
        MLContext mlContext,
        IReadOnlyList<ResponseTimePoint> chronologicalPoints,
        byte[] existingStateArtifact)
    {
        using var stateInput = new MemoryStream(existingStateArtifact);
        var model = mlContext.Model.Load(stateInput, out _);
        var engine = model.CreateTimeSeriesEngine<ResponseTimeObservation, SsaSpikePrediction>(mlContext);
        var results = chronologicalPoints
            .Select(point => ScorePoint(engine, point))
            .ToList();

        using var stateOutput = new MemoryStream();
        engine.CheckPoint(mlContext, stateOutput);

        return new SpikeDetectorOutput
        {
            Results = results,
            ModelArtifact = [],
            StateArtifact = stateOutput.ToArray(),
            TrainingRecordCount = 0,
            LastObservationTimeUtc = chronologicalPoints[^1].TimestampUtc
        };
    }

    private static SpikeDetectionResult ScorePoint(
        TimeSeriesPredictionEngine<ResponseTimeObservation, SsaSpikePrediction> engine,
        ResponseTimePoint point)
    {
        var prediction = engine.Predict(new ResponseTimeObservation { Value = point.Value });
        var alert = prediction.Prediction.Length > 0 ? prediction.Prediction[0] : 0;
        var rawScore = prediction.Prediction.Length > 1 ? prediction.Prediction[1] : 0;
        var pValue = prediction.Prediction.Length > 2 ? prediction.Prediction[2] : 1;

        return new SpikeDetectionResult
        {
            TimestampUtc = point.TimestampUtc,
            ObservedValue = point.Value,
            Alert = alert,
            RawScore = rawScore,
            PValue = pValue,
            IsAnomaly = alert != 0
        };
    }

    private static SpikeDetectionResult CreateTrainingResult(ResponseTimePoint point) => new()
    {
        TimestampUtc = point.TimestampUtc,
        ObservedValue = point.Value,
        Alert = 0,
        RawScore = 0,
        PValue = 1,
        IsAnomaly = false
    };

    private static void EnsureChronological(IReadOnlyList<ResponseTimePoint> points)
    {
        for (var index = 1; index < points.Count; index++)
        {
            if (points[index].TimestampUtc <= points[index - 1].TimestampUtc)
            {
                throw new InvalidOperationException("Response-time observations must be strictly chronological.");
            }
        }
    }

    private static AnomalySide ParseSide(string? side) =>
        side?.Trim().ToLowerInvariant() switch
        {
            "negative" => AnomalySide.Negative,
            "twosided" or "two-sided" or "both" => AnomalySide.TwoSided,
            _ => AnomalySide.Positive
        };
}
