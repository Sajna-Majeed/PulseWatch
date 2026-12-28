import { Injectable, inject } from '@angular/core';
import { Observable, forkJoin, of } from 'rxjs';
import { AnomalyEvent } from '../models/anomaly';
import { Endpoint } from '../models/endpoint';
import { ForecastPoint } from '../models/forecast';
import { MetricHistoryPoint, MetricQuery, MetricSummary } from '../models/metric';
import { AnomalyService } from './anomaly.service';
import { EndpointService } from './endpoint.service';
import { ForecastService } from './forecast.service';
import { MetricService } from './metric.service';

export interface DashboardSnapshot {
  endpoints: Endpoint[];
  summary: MetricSummary;
  history: MetricHistoryPoint[];
  forecasts: ForecastPoint[];
  anomalies: AnomalyEvent[];
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly endpointsApi = inject(EndpointService);
  private readonly metricsApi = inject(MetricService);
  private readonly forecastsApi = inject(ForecastService);
  private readonly anomaliesApi = inject(AnomalyService);

  load(query: MetricQuery): Observable<DashboardSnapshot> {
    return forkJoin({
      endpoints: this.endpointsApi.listAll(),
      summary: this.metricsApi.getSummary(query),
      history: this.metricsApi.getHistory(query),
      forecasts: query.endpointId ? this.forecastsApi.getLatest(query.endpointId) : of([]),
      anomalies: this.anomaliesApi.list({
        endpointId: query.endpointId ?? undefined,
        fromUtc: query.fromUtc ?? undefined,
        toUtc: query.toUtc ?? undefined,
        take: 20
      })
    });
  }
}
