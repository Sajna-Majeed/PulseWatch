export interface AnomalyEvent {
  id: string;
  endpointId: string;
  detectedAt: string;
  observationTime: string;
  metricName: string;
  observedValue: number;
  anomalyScore: number;
  severity: string | null;
  modelVersion: number | null;
  status: string;
}

export interface AnomalyListQuery {
  endpointId?: string | null;
  metric?: string | null;
  severity?: string | null;
  fromUtc?: string | null;
  toUtc?: string | null;
  take?: number;
}

export const ANOMALY_METRICS = ['AvgResponseMs'] as const;
export const ANOMALY_SEVERITIES = ['High', 'Medium', 'Low'] as const;
