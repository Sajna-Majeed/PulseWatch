import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AnomalyEvent, AnomalyListQuery } from '../models/anomaly';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class AnomalyService {
  private readonly api = inject(ApiClient);

  list(query: AnomalyListQuery = {}): Observable<AnomalyEvent[]> {
    return this.api.get<AnomalyEvent[]>('/api/anomalies', {
      endpointId: query.endpointId ?? undefined,
      metric: query.metric ?? undefined,
      severity: query.severity ?? undefined,
      fromUtc: query.fromUtc ?? undefined,
      toUtc: query.toUtc ?? undefined,
      take: query.take ?? 100
    });
  }
}
