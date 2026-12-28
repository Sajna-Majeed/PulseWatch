import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { HealthStatus } from '../models/api-response';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly api = inject(ApiClient);

  getStatus(): Observable<HealthStatus> {
    return this.api.get<HealthStatus>('/api/health');
  }
}
