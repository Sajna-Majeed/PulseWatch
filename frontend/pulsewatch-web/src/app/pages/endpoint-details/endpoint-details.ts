import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AnomalyEvent } from '../../core/models/anomaly';
import { Endpoint } from '../../core/models/endpoint';
import { LookbackHours, MetricHistoryPoint, MetricSummary } from '../../core/models/metric';
import { ModelRun } from '../../core/models/model-run';
import { AnomalyService } from '../../core/services/anomaly.service';
import { EndpointService } from '../../core/services/endpoint.service';
import { MetricService } from '../../core/services/metric.service';
import { ModelService } from '../../core/services/model.service';
import { readApiError } from '../../core/utils/api-error';
import { historyChart } from '../../core/utils/chart-data';
import {
  formatUtc,
  fromUtcInputValue,
  rangeFromLookback,
  toUtcInputValue,
  validateUtcRange
} from '../../core/utils/date-range';
import {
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
  selector: 'app-endpoint-details',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, MatButtonModule, FilterBar, PageHeader, StatCard, StatePanel, StatusChip, TrendChart],
  templateUrl: './endpoint-details.html'
})
export class EndpointDetailsPage implements OnInit {
  readonly id = input.required<string>();

  private readonly endpointsApi = inject(EndpointService);
  private readonly metricsApi = inject(MetricService);
  private readonly anomaliesApi = inject(AnomalyService);
  private readonly modelsApi = inject(ModelService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly endpoint = signal<Endpoint | null>(null);
  protected readonly summary = signal<MetricSummary | null>(null);
  protected readonly history = signal<MetricHistoryPoint[]>([]);
  protected readonly anomalies = signal<AnomalyEvent[]>([]);
  protected readonly models = signal<ModelRun[]>([]);
  protected readonly lookbackHours = signal<LookbackHours>(6);
  protected readonly fromInput = signal('');
  protected readonly toInput = signal('');
  protected readonly chartRevision = signal(0);
  protected readonly formatUtc = formatUtc;
  protected readonly formatObservedValue = formatObservedValue;
  protected readonly hasObservations = computed(() => hasMetricObservations(this.summary()));

  ngOnInit(): void {
    this.applyLookback(6);
    void this.reload();
  }

  protected responseChart() {
    return historyChart(this.history(), 'avgResponseMs', 'Average response (ms)', '#22d3ee');
  }

  protected volumeChart() {
    return historyChart(this.history(), 'requestCount', 'Requests', '#818cf8');
  }

  protected applyLookback(hours: LookbackHours): void {
    this.lookbackHours.set(hours);
    const range = rangeFromLookback(hours);
    this.fromInput.set(toUtcInputValue(range.fromUtc));
    this.toInput.set(toUtcInputValue(range.toUtc));
  }

  protected averageResponse(stats: MetricSummary): string {
    return formatMilliseconds(stats.averageResponseMs, this.hasObservations());
  }

  protected errorPercentage(stats: MetricSummary): string {
    return formatPercent(stats.errorPercentage, this.hasObservations());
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
      const [endpoint, summary, history, anomalies, models] = await Promise.all([
        firstValueFrom(this.endpointsApi.getById(this.id())),
        firstValueFrom(this.metricsApi.getSummary({ endpointId: this.id(), fromUtc, toUtc })),
        firstValueFrom(this.metricsApi.getHistory({ endpointId: this.id(), fromUtc, toUtc })),
        firstValueFrom(this.anomaliesApi.list({ endpointId: this.id(), fromUtc, toUtc, take: 20 })),
        firstValueFrom(this.modelsApi.list(undefined, this.id()))
      ]);
      this.endpoint.set(endpoint);
      this.summary.set(summary);
      this.history.set(history);
      this.anomalies.set(anomalies);
      this.models.set(models);
      this.chartRevision.update((value) => value + 1);
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to load endpoint details.'));
    } finally {
      this.loading.set(false);
    }
  }

  protected async toggle(): Promise<void> {
    const endpoint = this.endpoint();
    if (!endpoint) {
      return;
    }

    try {
      const updated = endpoint.isActive
        ? await firstValueFrom(this.endpointsApi.disable(endpoint.id))
        : await firstValueFrom(this.endpointsApi.enable(endpoint.id));
      this.endpoint.set(updated);
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to update monitoring state.'));
    }
  }
}
