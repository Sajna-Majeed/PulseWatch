import { MetricSummary } from '../models/metric';

export function formatCount(value: number | null | undefined): string {
  return value === null || value === undefined ? '—' : String(value);
}

export function formatMilliseconds(value: number | null | undefined, hasObservations: boolean): string {
  if (!hasObservations || value === null || value === undefined) {
    return '—';
  }
  return `${value} ms`;
}

export function formatPercent(value: number | null | undefined, hasObservations: boolean): string {
  if (!hasObservations || value === null || value === undefined) {
    return '—';
  }
  return `${value}%`;
}

export function hasMetricObservations(summary: MetricSummary | null): boolean {
  return !!summary && summary.totalRequests > 0;
}

export function formatObservedValue(metricName: string, value: number): string {
  if (metricName === 'AvgResponseMs' || metricName.toLowerCase().includes('response')) {
    return `${value} ms`;
  }
  if (metricName.toLowerCase().includes('error')) {
    return `${value}%`;
  }
  return String(value);
}
