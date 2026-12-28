export interface ModelRun {
  id: string;
  endpointId: string | null;
  modelType: string;
  modelVersion: number;
  status: string;
  isActive: boolean;
  trainingStartedAt: string;
  trainingCompletedAt: string | null;
  trainingRecordCount: number | null;
  failureReason: string | null;
}

export interface ModelEvaluation {
  modelRunId: string;
  endpointId: string | null;
  modelType: string;
  modelVersion: number;
  status: string;
  evaluationJson: string | null;
}

export interface StartTrainingJobRequest {
  endpointId: string;
  modelType: string;
}

export const MODEL_TYPES = ['ResponseTimeAnomaly', 'TrafficForecast'] as const;
export const OPEN_MODEL_STATUSES = ['Pending', 'Training'] as const;
