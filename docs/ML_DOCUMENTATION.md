# Machine learning documentation

PulseWatch uses ML.NET for anomaly detection and traffic forecasting.

## Planned models

| Model | Algorithm | Input | Output |
| --- | --- | --- | --- |
| Response-time anomaly | SSA spike detection | Chronological average response time | Spike flag, score, anomaly event |
| Traffic anomaly | SSA spike / change-point detection | Chronological request counts | Spike flag, score, anomaly event |
| Traffic forecast | SSA forecasting | Regularly spaced request counts | Next 30 one-minute predictions |

## Rules

- Observations are processed in timestamp order.
- Detection windows and sensitivity are configurable.
- Duplicate events for the same detection are not stored repeatedly.
- Model-generated anomalies are distinct from threshold alerts.
- Missing telemetry intervals are handled explicitly and are not treated as zero traffic.
- Evaluation metrics are computed from actual model output. They are never fabricated.
- Predictions come from trained ML.NET models, not hardcoded values.
- Rule-based detection is not substituted for ML.NET detection.
- Model files are persisted outside the public web root.
- Public responses expose model metadata, never internal file paths.

## Current status

The ML project references ML.NET 6.0.0 and Microsoft.ML.TimeSeries 6.0.0. Training, prediction, and evaluation pipelines will be added in the anomaly-detection and forecasting modules.
