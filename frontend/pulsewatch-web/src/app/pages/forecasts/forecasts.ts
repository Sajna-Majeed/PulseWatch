import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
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
import { formatUtc, rangeFromLookback } from '../../core/utils/date-range';
import { PageHeader } from '../../shared/page-header/page-header';
import { StatCard } from '../../shared/stat-card/stat-card';
import { StatePanel } from '../../shared/state-panel/state-panel';
import { TrendChart } from '../../shared/trend-chart/trend-chart';

@Component({
  selector: 'app-forecasts',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatSelectModule,
    PageHeader,
    StatCard,
    StatePanel,
    TrendChart
  ],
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
  protected readonly history = signal<MetricHistoryPoint[]>([]);
  protected readonly forecasts = signal<ForecastPoint[]>([]);
  protected readonly evaluation = signal<ForecastEvaluation | null>(null);
  protected readonly jobStatus = signal<string | null>(null);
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
    void this.reload();
  }

  protected async reload(): Promise<void> {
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

      const range = rangeFromLookback(this.lookbackHours());
      const [history, forecasts, evaluation] = await Promise.all([
        firstValueFrom(this.metricsApi.getHistory({ endpointId: selected, ...range })),
        firstValueFrom(this.forecastsApi.getLatest(selected)),
        firstValueFrom(this.forecastsApi.getEvaluation(selected))
      ]);
      this.history.set(history);
      this.forecasts.set(forecasts);
      this.evaluation.set(evaluation);
    } catch (error) {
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
