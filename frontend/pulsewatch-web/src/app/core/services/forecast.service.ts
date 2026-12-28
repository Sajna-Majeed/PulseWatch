import { Injectable, inject } from '@angular/core';
import { Observable, catchError, of, throwError } from 'rxjs';
import { ForecastEvaluation, ForecastPoint } from '../models/forecast';
import { ModelRun } from '../models/model-run';
import { isNotFound } from '../utils/api-error';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class ForecastService {
  private readonly api = inject(ApiClient);

  getLatest(endpointId: string): Observable<ForecastPoint[]> {
    return this.api.get<ForecastPoint[]>(`/api/forecasts/${endpointId}`).pipe(
      catchError((error: unknown) => (isNotFound(error) ? of([]) : throwError(() => error)))
    );
  }

  getEvaluation(endpointId: string): Observable<ForecastEvaluation | null> {
    return this.api.get<ForecastEvaluation>(`/api/forecasts/${endpointId}/evaluation`).pipe(
      catchError((error: unknown) => (isNotFound(error) ? of(null) : throwError(() => error)))
    );
  }

  startTraining(endpointId: string): Observable<ModelRun> {
    return this.api.post<ModelRun>(`/api/forecasts/train/${endpointId}`);
  }
}
