import { ChartConfiguration } from 'chart.js';
import { ForecastPoint } from '../models/forecast';
import { MetricHistoryPoint } from '../models/metric';

export interface ChartSeries {
  labels: string[];
  datasets: ChartConfiguration<'line'>['data']['datasets'];
}

const axisColor = '#8aa0b8';
const gridColor = 'rgba(125, 211, 252, 0.08)';

export const lineChartOptions: ChartConfiguration<'line'>['options'] = {
  responsive: true,
  maintainAspectRatio: false,
  interaction: { mode: 'index', intersect: false },
  plugins: {
    legend: { labels: { color: '#dbe7f5' } }
  },
  scales: {
    x: {
      ticks: { color: axisColor, maxTicksLimit: 8 },
      grid: { color: gridColor }
    },
    y: {
      ticks: { color: axisColor },
      grid: { color: gridColor }
    }
  }
};

export function historyChart(
  points: MetricHistoryPoint[],
  field: 'avgResponseMs' | 'requestCount' | 'errorRate',
  label: string,
  color: string
): ChartSeries {
  return {
    labels: points.map((point) => formatLabel(point.bucketTime)),
    datasets: [
      {
        label,
        data: points.map((point) => point[field]),
        borderColor: color,
        backgroundColor: color,
        tension: 0.25,
        pointRadius: 0,
        borderWidth: 2
      }
    ]
  };
}

export function trafficComparisonChart(history: MetricHistoryPoint[], forecasts: ForecastPoint[]): ChartSeries {
  const labels = [
    ...history.map((point) => formatLabel(point.bucketTime)),
    ...forecasts.map((point) => formatLabel(point.forecastTime))
  ];
  const historical = history.map((point) => point.requestCount);
  const predictedPadding = Array(history.length).fill(null);
  const historyPadding = Array(forecasts.length).fill(null);

  return {
    labels,
    datasets: [
      {
        label: 'Actual requests',
        data: [...historical, ...historyPadding],
        borderColor: '#22d3ee',
        backgroundColor: '#22d3ee',
        tension: 0.25,
        pointRadius: 0,
        borderWidth: 2
      },
      {
        label: 'Predicted requests',
        data: [...predictedPadding, ...forecasts.map((point) => point.predictedRequestCount)],
        borderColor: '#fbbf24',
        backgroundColor: '#fbbf24',
        borderDash: [6, 4],
        tension: 0.25,
        pointRadius: 0,
        borderWidth: 2
      },
      {
        label: 'Lower bound',
        data: [...predictedPadding, ...forecasts.map((point) => point.lowerBound)],
        borderColor: 'rgba(251, 191, 36, 0.45)',
        pointRadius: 0,
        borderWidth: 1,
        tension: 0.25
      },
      {
        label: 'Upper bound',
        data: [...predictedPadding, ...forecasts.map((point) => point.upperBound)],
        borderColor: 'rgba(251, 191, 36, 0.45)',
        pointRadius: 0,
        borderWidth: 1,
        tension: 0.25
      }
    ]
  };
}

function formatLabel(value: string): string {
  return new Date(value).toISOString().slice(11, 16);
}
