# Machine learning documentation

PulseWatch uses ML.NET for anomaly detection and traffic forecasting. Response-time spike detection is documented first. Traffic forecasting is documented after the spike-detection evaluation notes.

## Chosen algorithm

The first model is **ML.NET SSA spike detection** for API response time.

API: `MLContext.Transforms.DetectSpikeBySsa`

Packages already used by this repository:

- `Microsoft.ML` 6.0.0
- `Microsoft.ML.TimeSeries` 6.0.0

These are the current stable 6.0.0 packages and they expose the `confidence` overload that takes a `double` in `[0, 100]`. The older `int` confidence overload is obsolete.

`DetectSpikeBySsa` creates an `SsaSpikeEstimator`. After `Fit`, the trained transformer can score a batch `IDataView` or a streaming `TimeSeriesPredictionEngine`.

## Why this algorithm

Response-time monitoring needs a detector that:

- Works on a single chronological metric
- Can account for trend and short seasonality
- Flags sudden spikes rather than every small fluctuation
- Can keep state so later minutes can be scored without starting from scratch

SSA spike detection matches that shape. IID spike detection ignores temporal structure. Change-point detection looks for distribution shifts, which is a later concern.

## Assumptions

- Observations are univariate average response times.
- Observations are ordered in time and nominally one minute apart.
- The recent history is informative about the next expected value.
- A spike is a sudden departure from the SSA reconstruction, not a slow drift by itself.
- Missing minutes are missing data. They are not zeros.

## Input requirements

- Input column type must be `Single`.
- Points must be processed in chronological order.
- `trainingWindowSize` points are required before the detector is initialized.
- `seasonalityWindowSize` should be at least as large as the longest seasonality that matters. For one-minute API data, a short window such as 15 covers a quarter-hour pattern.
- `pvalueHistoryLength` must be large enough to estimate the recent score distribution.
- Each contiguous segment must be long enough for training plus p-value history. Short fragments are skipped.

## Limitations

- The detector looks for spikes. A gradual performance increase may produce few or no alerts.
- Results depend on confidence, window sizes, and the training prefix.
- Gaps break the regular-spacing assumption. PulseWatch splits the series at gaps and does not invent values.
- The first `trainingWindowSize` points of a newly initialized model are used for state initialization and are not treated as scored production alerts.
- An anomaly score is **not** a probability of failure, outage, or user impact.
- The p-value is a detector statistic: smaller values mean the current residual is unusual relative to recent residuals. It is not a calibrated probability that the API is down.

## ML.NET concepts used here

### MLContext

`MLContext` is the entry point for data loading, transforms, training, and model persistence. PulseWatch creates it with a fixed seed so synthetic evaluation stays deterministic.

### IDataView

`IDataView` is ML.NET's lazy tabular dataset. Historical response times are loaded from SQL Server, converted to rows of `{ Value }`, and exposed as an `IDataView` through `LoadFromEnumerable`.

### Time-series transformations

`DetectSpikeBySsa` is a time-series transform. Unlike a row-wise transform, it keeps state across observations. `Fit` trains the SSA model from the first `trainingWindowSize` points. `CreateTimeSeriesEngine` then scores later points one at a time and updates that state. Training-window points are not scored again after `Fit`.

### SSA

Singular Spectrum Analysis decomposes the recent window into trend, seasonal, and residual components. The detector compares the observed value with the SSA reconstruction. A large residual can become a spike if its p-value is small enough.

### Training versus state initialization

This estimator does not train a classifier on labeled failures. `Fit` initializes the SSA model and detector state from the first `trainingWindowSize` points. After that, each new observation updates the state. PulseWatch records that initialization as a model run with status, timestamps, and dataset size.

### Window size

Three windows matter:

- `trainingWindowSize`: points used to initialize the model
- `pvalueHistoryLength`: sliding history used to estimate the p-value distribution
- `seasonalityWindowSize`: upper bound on relevant seasonality

All three are configuration values, not literals scattered through the code.

### Confidence level

`confidence` is in `[0, 100]`. The alert threshold is `1 - confidence / 100`. A confidence of 95 means a point is alerted when its p-value is at most 0.05. Higher confidence produces fewer alerts.

### P-value

The detector output vector has three values:

1. Alert: non-zero means a spike
2. Raw score: residual-based detector score
3. P-value: how unusual that score is relative to recent history

PulseWatch stores the raw score as `AnomalyScore` and uses the p-value only to assign severity. Neither value is a probability of failure.

### Martingale score

Martingale scores are used by some ML.NET change-point detectors to accumulate evidence of a distribution shift. `DetectSpikeBySsa` does not use a martingale. Spike alerts come from the p-value threshold. PulseWatch therefore does not persist a martingale score for this model.

### How model state is persisted

PulseWatch saves two artifacts outside the public web root:

1. The fitted `ITransformer` from `Fit`, written with `MLContext.Model.Save`
2. The updated time-series engine state, written with `TimeSeriesPredictionEngine.CheckPoint`

The checkpoint file is the stateful model used for continued processing. Metadata in `ModelRun` is not treated as a substitute for those files. On the next run, PulseWatch loads the checkpoint, scores only newer observations, and checkpoints again.

## Configuration

Worker and API read `ResponseTimeAnomalyDetection`:

- `Enabled`
- `Confidence`
- `PValueHistoryLength`
- `TrainingWindowSize`
- `SeasonalityWindowSize`
- `Side`
- `MinimumObservations`
- `LookbackMinutes`
- severity p-value thresholds

Artifact storage is configured with `ModelStorage:RootPath` or `ModelStorage__RootPath`. The default development path is `backend/artifacts/models`. Container deployment uses `/data/models` on a shared volume.

## Persistence

`ModelRun` stores model type, version, initialization timestamps, training dataset size, configuration JSON, artifact location, and processing status.

`AnomalyEvent` stores endpoint ID, detection time, metric name, observed value, detection score, severity, and model version. The unique constraint on endpoint, observation time, metric, and detection source prevents duplicate events.

Versioned artifact names:

- `response-time/{endpointId}/v{version}/model.zip`
- `response-time/{endpointId}/v{version}/state.zip`
- `traffic-forecast/{endpointId}/v{version}/model.zip`

The artifact store resolves those relative names under the configured root and rejects paths that escape that root.

Public APIs return model metadata only. They never return internal artifact paths.

## Evaluation

ML tests build deterministic synthetic series:

- Normal response times
- Isolated spike
- Repeated spikes
- Gradual performance increase
- Missing observations

Known injected spike indexes are compared with SSA alerts and with a simple rolling z-score baseline. Reported precision and recall come from those runs. They are not hardcoded.

Measured results from the deterministic ML tests on 2026-12-28, using seed 42, 180 one-minute points, training window 60, confidence 95, and baseline z-score 3.0:

| Series | SSA precision | SSA recall | SSA TP/FP/FN | Baseline precision | Baseline recall | Baseline TP/FP/FN |
| --- | --- | --- | --- | --- | --- | --- |
| Normal response times | undefined | undefined | 0 / 0 / 0 | undefined | undefined | 0 / 0 / 0 |
| Isolated spike at index 140 | 1.000 | 1.000 | 1 / 0 / 0 | 1.000 | 1.000 | 1 / 0 / 0 |
| Repeated spikes at 110, 130, 150, 170 | 1.000 | 1.000 | 4 / 0 / 0 | 1.000 | 1.000 | 4 / 0 / 0 |
| Gradual increase of 1.5 ms per minute | 0.000 | undefined | 0 / 2 / 0 | undefined | undefined | 0 / 0 / 0 |

The gradual-increase series has no injected spikes, so recall is undefined. SSA still raised 2 alerts on that rising series. Those figures describe this synthetic run only. They are not a production accuracy claim, and the raw score is not a probability of failure.

## Traffic forecasting

The second model is **ML.NET SSA forecasting** for API request counts.

API: `MLContext.Forecasting.ForecastBySsa`

Packages:

- `Microsoft.ML` 6.0.0
- `Microsoft.ML.TimeSeries` 6.0.0

### Why this algorithm

Traffic forecasting needs a univariate model that can use trend and repeating minute-level patterns, emit one prediction per future minute, and return prediction intervals. SSA forecasting matches that shape. A recent historical average is kept as the evaluation baseline.

### Assumptions

- Observations are univariate request counts.
- Observations are ordered and nominally one minute apart.
- Recent contiguous history is informative about the next 30 minutes.
- Missing minutes are missing data. They are not zeros.

### Input requirements

- Input column type must be `Single`.
- Points must be chronological.
- `windowSize` is the SSA training window used to build the trajectory matrix.
- `seriesLength` is the buffer length kept for modeling and must be at least twice `windowSize`.
- `trainSize` is the minimum number of points required before training. PulseWatch trains on the available contiguous series and sets the ML.NET train size to that series length.
- `horizon` is the number of future minutes to forecast. The default is 30.
- Confidence bounds are requested when `EnableConfidenceBounds` is true.

### How configuration affects forecasting

- A longer **forecast horizon** asks the model to look further ahead. Error usually grows with horizon.
- A larger **training window** lets SSA see a longer repeating pattern, but it needs a longer series.
- A larger **series length** keeps more history in the SSA buffer. It must stay compatible with the training window.
- A higher **confidence level** widens the prediction interval.
- **Confidence-bound settings** turn lower and upper interval columns on or off. Intervals describe forecast uncertainty. They are not a probability that traffic will fail.

Default values:

- Horizon: 30
- WindowSize: 15
- SeriesLength: 60
- TrainSize: 120
- ConfidenceLevel: 0.95
- EnableConfidenceBounds: true

### Limitations

- SSA assumes a reasonably stable recent pattern. Sudden traffic spikes or regime changes can make the next 30 minutes worse than a simple average.
- Forecasts can be negative before PulseWatch clamps stored request counts and bounds at zero.
- Gaps break the regular-spacing assumption. PulseWatch splits the series and does not invent values.
- Evaluation uses a chronological holdout. Observations are never shuffled.
- MAPE is reported only when every holdout actual is non-zero.
- Runtime forecast reads currently come from stored SQL rows. Reloading a saved artifact and scoring it again is covered by tests.

### Persistence

Training writes `traffic-forecast/{endpointId}/v{version}/model.zip`. `ModelRun` stores type, version, timestamps, training size, configuration, evaluation metrics, artifact location, and status. `ForecastResult` stores one row per forecast minute, including prediction intervals when they were produced.

### Evaluation

Holdout evaluation trains on the earlier contiguous observations and scores the later holdout. The baseline repeats the recent historical average.

Measured results from the deterministic ML tests on 2026-12-28, using 180 one-minute points, a 30-minute chronological holdout, window 15, series length 60, and a 30-minute recent-average baseline:

| Series | SSA MAE | SSA RMSE | SSA MAPE | Baseline MAE | Baseline RMSE | Baseline MAPE |
| --- | --- | --- | --- | --- | --- | --- |
| Clean 15-minute seasonal series | 0.000 | 0.000 | 0.000 | 5.074 | 5.657 | 13.037 |
| Same seasonality with seed-42 noise of ±2 | 16.766 | 17.695 | 40.872 | 5.467 | 6.186 | 14.023 |

The clean seasonal series is easy for SSA. The noisy series is not: on that run the recent-average baseline had lower error than SSA. Those figures describe these synthetic runs only. They are not a production accuracy claim.

## Model management

Training starts as a `Pending` model run. A background processor claims the run, sets it to `Training`, and runs the matching SSA trainer. The run becomes active only when status is `Succeeded`, training timestamps and dataset size are recorded, and the versioned artifact can be loaded. Failed jobs store an error message and leave the previous active model in place.

Artifact files use versioned relative names such as `traffic-forecast/{endpointId}/v{version}/model.zip` and stay under the configured model storage root.

## Current status

Response-time SSA spike detection, traffic SSA forecasting, and background model management are implemented. Traffic anomaly detection is a later enhancement.
