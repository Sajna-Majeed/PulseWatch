import { ChartConfiguration } from 'chart.js';
import { ForecastPoint } from '../models/forecast';
import { MetricHistoryPoint } from '../models/metric';

export interface ChartSeries {
  labels: string[];
  datasets: ChartConfiguration<'line'>['data']['datasets'];
}

const axisColor = '#8aa0b8';
const gridColor = 'rgba(125, 211, 252, 0.08)';

export function lineChartOptions(yTitle: string): ChartConfiguration<'line'>['options'] {
  return {
    responsive: true,
    maintainAspectRatio: false,
    spanGaps: false,
    interaction: { mode: 'index', intersect: false },
    plugins: {
      legend: { labels: { color: '#dbe7f5' } }
    },
    scales: {
      x: {
        title: { display: true, text: 'Time (UTC)', color: axisColor },
        ticks: { color: axisColor, maxTicksLimit: 8 },
        grid: { color: gridColor }
      },
      y: {
        title: { display: true, text: yTitle, color: axisColor },
        ticks: { color: axisColor },
        grid: { color: gridColor }
      }
    }
  };
}

export function historyChart(
  points: MetricHistoryPoint[],
  field: 'avgResponseMs' | 'requestCount' | 'errorRate',
  label: string,
  color: string
): ChartSeries {
  const series = withHistoryGaps(points, (point) => point[field]);
  return {
    labels: series.labels,
    datasets: [
      {
        label,
        data: series.values,
        borderColor: color,
        backgroundColor: color,
        tension: 0.25,
        pointRadius: 0,
        borderWidth: 2,
        spanGaps: false
      }
    ]
  };
}

export function trafficComparisonChart(history: MetricHistoryPoint[], forecasts: ForecastPoint[]): ChartSeries {
  const historical = withHistoryGaps(history, (point) => point.requestCount);
  const labels = [...historical.labels, ...forecasts.map((point) => formatLabel(point.forecastTime))];
  const predictedPadding = Array(historical.labels.length).fill(null);
  const historyPadding = Array(forecasts.length).fill(null);

  return {
    labels,
    datasets: [
      {
        label: 'Historical requests',
        data: [...historical.values, ...historyPadding],
        borderColor: '#22d3ee',
        backgroundColor: '#22d3ee',
        tension: 0.25,
        pointRadius: 0,
        borderWidth: 2,
        spanGaps: false
      },
      {
        label: 'Predicted requests',
        data: [...predictedPadding, ...forecasts.map((point) => point.predictedRequestCount)],
        borderColor: '#fbbf24',
        backgroundColor: '#fbbf24',
        borderDash: [6, 4],
        tension: 0.25,
        pointRadius: 0,
        borderWidth: 2,
        spanGaps: false
      },
      {
        label: 'Lower bound',
        data: [...predictedPadding, ...forecasts.map((point) => point.lowerBound)],
        borderColor: 'rgba(251, 191, 36, 0.45)',
        pointRadius: 0,
        borderWidth: 1,
        tension: 0.25,
        spanGaps: false
      },
      {
        label: 'Upper bound',
        data: [...predictedPadding, ...forecasts.map((point) => point.upperBound)],
        borderColor: 'rgba(251, 191, 36, 0.45)',
        pointRadius: 0,
        borderWidth: 1,
        tension: 0.25,
        spanGaps: false
      }
    ]
  };
}

function withHistoryGaps(
  points: MetricHistoryPoint[],
  readValue: (point: MetricHistoryPoint) => number
): { labels: string[]; values: Array<number | null> } {
  const labels: string[] = [];
  const values: Array<number | null> = [];

  points.forEach((point, index) => {
    if (index > 0) {
      const previous = new Date(points[index - 1].bucketTime).getTime();
      const current = new Date(point.bucketTime).getTime();
      if (current - previous > 60_000) {
        labels.push('');
        values.push(null);
      }
    }

    labels.push(formatLabel(point.bucketTime));
    values.push(readValue(point));
  });

  return { labels, values };
}

function formatLabel(value: string): string {
  return `${new Date(value).toISOString().slice(5, 16).replace('T', ' ')} UTC`;
}
