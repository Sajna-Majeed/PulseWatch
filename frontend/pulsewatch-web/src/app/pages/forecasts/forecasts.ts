import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { Endpoint } from '../../core/models/endpoint';
import { ForecastEvaluation, ForecastPoint } from '../../core/models/forecast';
import { LookbackHours, MetricHistoryPoint } from '../../core/models/metric';
import { EndpointService } from '../../core/services/endpoint.service';
import { ForecastService } from '../../core/services/forecast.service';
import { MetricService } from '../../core/services/metric.service';
import { ModelService } from '../../core/services/model.service';
import { readApiError } from '../../core/utils/api-error';
import { trafficComparisonChart } from '../../core/utils/chart-data';
import {
  formatUtc,
  fromUtcInputValue,
  rangeFromLookback,
  toUtcInputValue,
  validateUtcRange
} from '../../core/utils/date-range';
import { FilterBar } from '../../shared/filter-bar/filter-bar';
import { PageHeader } from '../../shared/page-header/page-header';
import { StatCard } from '../../shared/stat-card/stat-card';
import { StatePanel } from '../../shared/state-panel/state-panel';
import { StatusChip } from '../../shared/status-chip/status-chip';
import { TrendChart } from '../../shared/trend-chart/trend-chart';

@Component({
  selector: 'app-forecasts',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatButtonModule, FilterBar, PageHeader, StatCard, StatePanel, StatusChip, TrendChart],
  templateUrl: './forecasts.html'
})
export class ForecastsPage implements OnInit {
  private readonly endpointsApi = inject(EndpointService);
  private readonly metricsApi = inject(MetricService);
  private readonly forecastsApi = inject(ForecastService);
  private readonly modelsApi = inject(ModelService);

  protected readonly loading = signal(true);
  protected readonly training = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly endpoints = signal<Endpoint[]>([]);
  protected readonly endpointId = signal('');
  protected readonly lookbackHours = signal<LookbackHours>(6);
  protected readonly fromInput = signal('');
  protected readonly toInput = signal('');
  protected readonly history = signal<MetricHistoryPoint[]>([]);
  protected readonly forecasts = signal<ForecastPoint[]>([]);
  protected readonly evaluation = signal<ForecastEvaluation | null>(null);
  protected readonly jobStatus = signal<string | null>(null);
  protected readonly chartRevision = signal(0);
  protected readonly formatUtc = formatUtc;
  protected readonly chart = computed(() => trafficComparisonChart(this.history(), this.forecasts()));
  protected readonly rangeLabel = computed(() => {
    const points = this.forecasts();
    if (points.length === 0) {
      return 'No forecast window';
    }
    return `${formatUtc(points[0].forecastTime)} – ${formatUtc(points[points.length - 1].forecastTime)}`;
  });

  ngOnInit(): void {
    this.applyLookback(6);
    void this.reload();
  }

  protected applyLookback(hours: LookbackHours): void {
    this.lookbackHours.set(hours);
    const range = rangeFromLookback(hours);
    this.fromInput.set(toUtcInputValue(range.fromUtc));
    this.toInput.set(toUtcInputValue(range.toUtc));
  }

  protected selectedEndpointName(): string {
    return this.endpoints().find((item) => item.id === this.endpointId())?.name ?? '—';
  }

  protected formatBound(value: number | null): string {
    return value === null ? '—' : `${value} requests`;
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
      const endpoints = await firstValueFrom(this.endpointsApi.listAll());
      this.endpoints.set(endpoints);
      const selected = this.endpointId() || endpoints[0]?.id || '';
      this.endpointId.set(selected);
      if (!selected) {
        this.history.set([]);
        this.forecasts.set([]);
        this.evaluation.set(null);
        return;
      }

      const [history, forecasts, evaluation] = await Promise.all([
        firstValueFrom(this.metricsApi.getHistory({ endpointId: selected, fromUtc, toUtc })),
        firstValueFrom(this.forecastsApi.getLatest(selected)),
        firstValueFrom(this.forecastsApi.getEvaluation(selected))
      ]);
      this.history.set(history);
      this.forecasts.set(forecasts);
      this.evaluation.set(evaluation);
      this.chartRevision.update((value) => value + 1);
    } catch (error) {
      this.history.set([]);
      this.forecasts.set([]);
      this.evaluation.set(null);
      this.error.set(readApiError(error, 'Unable to load forecasts.'));
    } finally {
      this.loading.set(false);
    }
  }

  protected async train(): Promise<void> {
    const endpointId = this.endpointId();
    if (!endpointId) {
      return;
    }

    this.training.set(true);
    this.error.set(null);
    try {
      const job = await firstValueFrom(this.forecastsApi.startTraining(endpointId));
      this.jobStatus.set(job.status);
      await this.poll(job.id);
      await this.reload();
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to start forecast training.'));
    } finally {
      this.training.set(false);
    }
  }

  private async poll(jobId: string): Promise<void> {
    for (let attempt = 0; attempt < 60; attempt++) {
      const job = await firstValueFrom(this.modelsApi.getJobStatus(jobId));
      this.jobStatus.set(job.status);
      if (job.status === 'Succeeded' || job.status === 'Failed') {
        if (job.status === 'Failed') {
          throw new Error(job.failureReason ?? 'Forecast training failed.');
        }
        return;
      }
      await new Promise((resolve) => setTimeout(resolve, 2000));
    }

    throw new Error('Training is still running. Refresh this page in a moment.');
  }
}
