import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { Endpoint } from '../../core/models/endpoint';
import { MODEL_TYPES, ModelEvaluation, ModelRun } from '../../core/models/model-run';
import { EndpointService } from '../../core/services/endpoint.service';
import { ModelService } from '../../core/services/model.service';
import { readApiError } from '../../core/utils/api-error';
import { formatUtc } from '../../core/utils/date-range';
import { PageHeader } from '../../shared/page-header/page-header';
import { StatePanel } from '../../shared/state-panel/state-panel';
import { StatusChip } from '../../shared/status-chip/status-chip';

@Component({
  selector: 'app-models',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatSelectModule,
    PageHeader,
    StatePanel,
    StatusChip
  ],
  templateUrl: './models.html'
})
export class ModelsPage implements OnInit {
  private readonly modelsApi = inject(ModelService);
  private readonly endpointsApi = inject(EndpointService);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly loading = signal(true);
  protected readonly training = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly models = signal<ModelRun[]>([]);
  protected readonly endpoints = signal<Endpoint[]>([]);
  protected readonly names = signal<Map<string, string>>(new Map());
  protected readonly selected = signal<ModelRun | null>(null);
  protected readonly evaluation = signal<ModelEvaluation | null>(null);
  protected readonly jobStatus = signal<string | null>(null);
  protected readonly modelTypes = MODEL_TYPES;
  protected readonly formatUtc = formatUtc;

  protected readonly filterEndpointId = signal('');
  protected readonly trainForm = this.formBuilder.nonNullable.group({
    endpointId: ['', Validators.required],
    modelType: ['TrafficForecast', Validators.required]
  });

  ngOnInit(): void {
    void this.reload();
  }

  protected endpointName(endpointId: string | null): string {
    if (!endpointId) {
      return '—';
    }
    return this.names().get(endpointId) ?? endpointId;
  }

  protected evaluationSummary(json: string | null): string {
    if (!json) {
      return 'No evaluation recorded';
    }

    try {
      const parsed = JSON.parse(json) as { evaluation?: { meanAbsoluteError?: number; rootMeanSquaredError?: number } };
      if (parsed.evaluation?.meanAbsoluteError !== undefined) {
        return `MAE ${parsed.evaluation.meanAbsoluteError}, RMSE ${parsed.evaluation.rootMeanSquaredError}`;
      }
      return 'Evaluation stored';
    } catch {
      return 'Evaluation stored';
    }
  }

  protected async reload(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const [endpoints, models] = await Promise.all([
        firstValueFrom(this.endpointsApi.listAll()),
        firstValueFrom(this.modelsApi.list(undefined, this.filterEndpointId() || undefined))
      ]);
      this.endpoints.set(endpoints);
      this.names.set(this.endpointsApi.namesById(endpoints));
      this.models.set(models);
      if (!this.trainForm.controls.endpointId.value && endpoints[0]) {
        this.trainForm.controls.endpointId.setValue(endpoints[0].id);
      }
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to load models.'));
    } finally {
      this.loading.set(false);
    }
  }

  protected async view(model: ModelRun): Promise<void> {
    this.selected.set(model);
    try {
      this.evaluation.set(await firstValueFrom(this.modelsApi.getEvaluation(model.id)));
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to load evaluation results.'));
    }
  }

  protected async train(): Promise<void> {
    if (this.trainForm.invalid) {
      this.trainForm.markAllAsTouched();
      return;
    }

    this.training.set(true);
    this.error.set(null);
    try {
      const job = await firstValueFrom(this.modelsApi.startTraining(this.trainForm.getRawValue()));
      this.jobStatus.set(job.status);
      await this.poll(job.id);
      await this.reload();
    } catch (error) {
      await this.reload();
      this.error.set(readApiError(error, 'Unable to start training.'));
    } finally {
      this.training.set(false);
    }
  }

  private async poll(jobId: string): Promise<void> {
    for (let attempt = 0; attempt < 60; attempt++) {
      const job = await firstValueFrom(this.modelsApi.getJobStatus(jobId));
      this.jobStatus.set(`${job.status} · version ${job.modelVersion}`);
      if (job.status === 'Succeeded' || job.status === 'Failed') {
        if (job.status === 'Failed') {
          throw new Error(job.failureReason ?? 'Training failed.');
        }
        return;
      }
      await new Promise((resolve) => setTimeout(resolve, 2000));
    }

    throw new Error('Training is still running. Refresh this page in a moment.');
  }
}
