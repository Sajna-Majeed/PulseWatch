export interface MetricQuery {
  endpointId?: string | null;
  fromUtc?: string | null;
  toUtc?: string | null;
}

export interface MetricSummary {
  totalEndpoints: number;
  activeEndpoints: number;
  totalRequests: number;
  averageResponseMs: number;
  errorPercentage: number;
  anomalyCount: number;
  fromUtc: string;
  toUtc: string;
}

export interface MetricHistoryPoint {
  bucketTime: string;
  requestCount: number;
  errorCount: number;
  avgResponseMs: number;
  errorRate: number;
}

export type LookbackHours = 1 | 6 | 24 | 168;
