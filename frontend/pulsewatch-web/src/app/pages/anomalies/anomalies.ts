import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { ANOMALY_METRICS, ANOMALY_SEVERITIES, AnomalyEvent } from '../../core/models/anomaly';
import { Endpoint } from '../../core/models/endpoint';
import { AnomalyService } from '../../core/services/anomaly.service';
import { EndpointService } from '../../core/services/endpoint.service';
import { readApiError } from '../../core/utils/api-error';
import { formatUtc, fromUtcInputValue } from '../../core/utils/date-range';
import { formatObservedValue } from '../../core/utils/metric-display';
import { PageHeader } from '../../shared/page-header/page-header';
import { StatePanel } from '../../shared/state-panel/state-panel';
import { StatusChip } from '../../shared/status-chip/status-chip';

@Component({
  selector: 'app-anomalies',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    PageHeader,
    StatePanel,
    StatusChip
  ],
  templateUrl: './anomalies.html'
})
export class AnomaliesPage implements OnInit {
  private readonly anomaliesApi = inject(AnomalyService);
  private readonly endpointsApi = inject(EndpointService);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly anomalies = signal<AnomalyEvent[]>([]);
  protected readonly endpoints = signal<Endpoint[]>([]);
  protected readonly names = signal<Map<string, string>>(new Map());
  protected readonly metrics = ANOMALY_METRICS;
  protected readonly severities = ANOMALY_SEVERITIES;
  protected readonly formatUtc = formatUtc;
  protected readonly formatObservedValue = formatObservedValue;

  protected readonly filters = this.formBuilder.nonNullable.group({
    endpointId: [''],
    metric: [''],
    severity: [''],
    fromUtc: [''],
    toUtc: ['']
  });

  ngOnInit(): void {
    void this.reload();
  }

  protected endpointName(endpointId: string): string {
    return this.names().get(endpointId) ?? endpointId;
  }

  protected async reload(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const endpoints = await firstValueFrom(this.endpointsApi.listAll());
      this.endpoints.set(endpoints);
      this.names.set(this.endpointsApi.namesById(endpoints));

      const value = this.filters.getRawValue();
      const rows = await firstValueFrom(
        this.anomaliesApi.list({
          endpointId: value.endpointId || undefined,
          metric: value.metric || undefined,
          severity: value.severity || undefined,
          fromUtc: value.fromUtc ? fromUtcInputValue(value.fromUtc) ?? undefined : undefined,
          toUtc: value.toUtc ? fromUtcInputValue(value.toUtc) ?? undefined : undefined,
          take: 200
        })
      );
      this.anomalies.set(rows);
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to load anomaly history.'));
    } finally {
      this.loading.set(false);
    }
  }
}
