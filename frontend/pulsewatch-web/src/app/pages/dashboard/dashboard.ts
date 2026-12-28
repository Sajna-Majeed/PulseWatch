import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { Endpoint } from '../../core/models/endpoint';
import { LookbackHours, MetricHistoryPoint, MetricSummary } from '../../core/models/metric';
import { ForecastPoint } from '../../core/models/forecast';
import { EndpointService } from '../../core/services/endpoint.service';
import { ForecastService } from '../../core/services/forecast.service';
import { MetricService } from '../../core/services/metric.service';
import { readApiError } from '../../core/utils/api-error';
import { historyChart, trafficComparisonChart } from '../../core/utils/chart-data';
import { rangeFromLookback } from '../../core/utils/date-range';
import { PageHeader } from '../../shared/page-header/page-header';
import { StatCard } from '../../shared/stat-card/stat-card';
import { StatePanel } from '../../shared/state-panel/state-panel';
import { TrendChart } from '../../shared/trend-chart/trend-chart';

@Component({
  selector: 'app-dashboard',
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
  templateUrl: './dashboard.html'
})
export class Dashboard implements OnInit {
  private readonly endpointsApi = inject(EndpointService);
  private readonly metricsApi = inject(MetricService);
  private readonly forecastsApi = inject(ForecastService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly endpoints = signal<Endpoint[]>([]);
  protected readonly summary = signal<MetricSummary | null>(null);
  protected readonly history = signal<MetricHistoryPoint[]>([]);
  protected readonly forecasts = signal<ForecastPoint[]>([]);
  protected readonly endpointId = signal<string>('');
  protected readonly lookbackHours = signal<LookbackHours>(6);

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

  ngOnInit(): void {
    void this.reload();
  }

  protected async reload(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);

    try {
      const endpoints = await firstValueFrom(this.endpointsApi.listAll());
      this.endpoints.set(endpoints);
      const selected = this.endpointId();

      const range = rangeFromLookback(this.lookbackHours());
      const query = { endpointId: selected || undefined, ...range };
      const forecastEndpoint = selected || endpoints.find((item) => item.isActive)?.id || endpoints[0]?.id || '';
      const [summary, history, forecasts] = await Promise.all([
        firstValueFrom(this.metricsApi.getSummary(query)),
        firstValueFrom(this.metricsApi.getHistory(query)),
        forecastEndpoint ? firstValueFrom(this.forecastsApi.getLatest(forecastEndpoint)) : Promise.resolve([])
      ]);

      this.summary.set(summary);
      this.history.set(history);
      this.forecasts.set(forecasts);
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to load dashboard metrics.'));
    } finally {
      this.loading.set(false);
    }
  }
}
