import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { AnomalyEvent } from '../../core/models/anomaly';
import { Endpoint } from '../../core/models/endpoint';
import { ForecastPoint } from '../../core/models/forecast';
import { LookbackHours, MetricHistoryPoint, MetricSummary } from '../../core/models/metric';
import { DashboardService } from '../../core/services/dashboard.service';
import { EndpointService } from '../../core/services/endpoint.service';
import { readApiError } from '../../core/utils/api-error';
import { historyChart, trafficComparisonChart } from '../../core/utils/chart-data';
import {
  formatUtc,
  fromUtcInputValue,
  rangeFromLookback,
  toUtcInputValue,
  validateUtcRange
} from '../../core/utils/date-range';
import {
  formatCount,
  formatMilliseconds,
  formatObservedValue,
  formatPercent,
  hasMetricObservations
} from '../../core/utils/metric-display';
import { FilterBar } from '../../shared/filter-bar/filter-bar';
import { PageHeader } from '../../shared/page-header/page-header';
import { StatCard } from '../../shared/stat-card/stat-card';
import { StatePanel } from '../../shared/state-panel/state-panel';
import { StatusChip } from '../../shared/status-chip/status-chip';
import { TrendChart } from '../../shared/trend-chart/trend-chart';

@Component({
  selector: 'app-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatButtonModule, FilterBar, PageHeader, StatCard, StatePanel, StatusChip, TrendChart],
  templateUrl: './dashboard.html'
})
export class Dashboard implements OnInit {
  private readonly dashboardApi = inject(DashboardService);
  private readonly endpointsApi = inject(EndpointService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly endpoints = signal<Endpoint[]>([]);
  protected readonly summary = signal<MetricSummary | null>(null);
  protected readonly history = signal<MetricHistoryPoint[]>([]);
  protected readonly forecasts = signal<ForecastPoint[]>([]);
  protected readonly anomalies = signal<AnomalyEvent[]>([]);
  protected readonly names = signal<Map<string, string>>(new Map());
  protected readonly endpointId = signal('');
  protected readonly lookbackHours = signal<LookbackHours>(6);
  protected readonly fromInput = signal('');
  protected readonly toInput = signal('');
  protected readonly chartRevision = signal(0);
  protected readonly formatUtc = formatUtc;
  protected readonly formatCount = formatCount;
  protected readonly formatObservedValue = formatObservedValue;

  protected readonly hasObservations = computed(() => hasMetricObservations(this.summary()));
  protected readonly responseChart = computed(() =>
    historyChart(this.history(), 'avgResponseMs', 'Average response (ms)', '#22d3ee')
  );
  protected readonly volumeChart = computed(() =>
    historyChart(this.history(), 'requestCount', 'Requests', '#818cf8')
  );
  protected readonly errorChart = computed(() =>
    historyChart(this.history(), 'errorRate', 'Error rate (%)', '#fb7185')
  );
  protected readonly trafficChart = computed(() => trafficComparisonChart(this.history(), this.forecasts()));
  protected readonly windowLabel = computed(() => {
    const stats = this.summary();
    return stats ? `${formatUtc(stats.fromUtc)} – ${formatUtc(stats.toUtc)}` : '—';
  });

  ngOnInit(): void {
    this.applyLookback(6);
    void this.reload();
  }

  protected endpointName(endpointId: string): string {
    return this.names().get(endpointId) ?? endpointId;
  }

  protected averageResponse(stats: MetricSummary): string {
    return formatMilliseconds(stats.averageResponseMs, this.hasObservations());
  }

  protected errorPercentage(stats: MetricSummary): string {
    return formatPercent(stats.errorPercentage, this.hasObservations());
  }

  protected applyLookback(hours: LookbackHours): void {
    this.lookbackHours.set(hours);
    const range = rangeFromLookback(hours);
    this.fromInput.set(toUtcInputValue(range.fromUtc));
    this.toInput.set(toUtcInputValue(range.toUtc));
  }

  protected async reload(): Promise<void> {
    const fromUtc = fromUtcInputValue(this.fromInput());
    const toUtc = fromUtcInputValue(this.toInput());
    if (!fromUtc || !toUtc) {
      this.error.set('Enter a valid UTC start and end time.');
      this.loading.set(false);
      return;
    }

    const rangeError = validateUtcRange(fromUtc, toUtc);
    if (rangeError) {
      this.error.set(rangeError);
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.error.set(null);

    try {
      const snapshot = await firstValueFrom(
        this.dashboardApi.load({
          endpointId: this.endpointId() || undefined,
          fromUtc,
          toUtc
        })
      );
      this.endpoints.set(snapshot.endpoints);
      this.names.set(this.endpointsApi.namesById(snapshot.endpoints));
      this.summary.set(snapshot.summary);
      this.history.set(snapshot.history);
      this.forecasts.set(snapshot.forecasts);
      this.anomalies.set(snapshot.anomalies);
      this.chartRevision.update((value) => value + 1);
    } catch (error) {
      this.summary.set(null);
      this.history.set([]);
      this.forecasts.set([]);
      this.anomalies.set([]);
      this.error.set(readApiError(error, 'Unable to load dashboard metrics.'));
    } finally {
      this.loading.set(false);
    }
  }
}
