import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { MetricHistoryPoint, MetricQuery, MetricSummary } from '../models/metric';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class MetricService {
  private readonly api = inject(ApiClient);

  getSummary(query: MetricQuery = {}): Observable<MetricSummary> {
    return this.api.get<MetricSummary>('/api/metrics/summary', {
      endpointId: query.endpointId,
      fromUtc: query.fromUtc,
      toUtc: query.toUtc
    });
  }

  getHistory(query: MetricQuery = {}): Observable<MetricHistoryPoint[]> {
    return this.api.get<MetricHistoryPoint[]>('/api/metrics/history', {
      endpointId: query.endpointId,
      fromUtc: query.fromUtc,
      toUtc: query.toUtc
    });
  }
}
