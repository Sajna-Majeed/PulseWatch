import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ModelEvaluation, ModelRun, StartTrainingJobRequest } from '../models/model-run';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class ModelService {
  private readonly api = inject(ApiClient);

  list(modelType?: string | null, endpointId?: string | null): Observable<ModelRun[]> {
    return this.api.get<ModelRun[]>('/api/models', {
      modelType: modelType ?? undefined,
      endpointId: endpointId ?? undefined
    });
  }

  getById(modelRunId: string): Observable<ModelRun> {
    return this.api.get<ModelRun>(`/api/models/${modelRunId}`);
  }

  getJobStatus(jobId: string): Observable<ModelRun> {
    return this.api.get<ModelRun>(`/api/models/jobs/${jobId}`);
  }

  getEvaluation(modelRunId: string): Observable<ModelEvaluation> {
    return this.api.get<ModelEvaluation>(`/api/models/${modelRunId}/evaluation`);
  }

  startTraining(request: StartTrainingJobRequest): Observable<ModelRun> {
    return this.api.post<ModelRun>('/api/models/train', request);
  }
}
