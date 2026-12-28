export interface ForecastPoint {
  forecastTime: string;
  predictedRequestCount: number;
  lowerBound: number | null;
  upperBound: number | null;
  actualRequestCount: number | null;
}

export interface ForecastEvaluation {
  modelRunId: string;
  endpointId: string;
  modelVersion: number;
  trainCount: number;
  testCount: number;
  meanAbsoluteError: number;
  rootMeanSquaredError: number;
  meanAbsolutePercentageError: number | null;
  baselineMeanAbsoluteError: number;
  baselineRootMeanSquaredError: number;
  baselineMeanAbsolutePercentageError: number | null;
  baselineName: string;
}
