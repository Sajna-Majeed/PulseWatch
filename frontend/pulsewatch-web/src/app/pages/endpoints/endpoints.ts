import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Endpoint, EndpointWriteRequest } from '../../core/models/endpoint';
import { EndpointService } from '../../core/services/endpoint.service';
import { readApiError } from '../../core/utils/api-error';
import { PageHeader } from '../../shared/page-header/page-header';
import { StatePanel } from '../../shared/state-panel/state-panel';
import { StatusChip } from '../../shared/status-chip/status-chip';
import { EndpointFormDialog } from './endpoint-form-dialog';

@Component({
  selector: 'app-endpoints',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    PageHeader,
    StatePanel,
    StatusChip
  ],
  templateUrl: './endpoints.html'
})
export class EndpointsPage implements OnInit {
  private readonly endpointsApi = inject(EndpointService);
  private readonly dialog = inject(MatDialog);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly endpoints = signal<Endpoint[]>([]);
  protected readonly search = signal('');
  protected readonly statusFilter = signal<'all' | 'active' | 'inactive'>('all');
  protected readonly page = signal(1);
  protected readonly totalCount = signal(0);

  ngOnInit(): void {
    void this.reload();
  }

  protected async reload(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const result = await firstValueFrom(
        this.endpointsApi.list({
          page: this.page(),
          pageSize: 20,
          search: this.search() || undefined,
          isActive: this.statusFilter() === 'all' ? undefined : this.statusFilter() === 'active'
        })
      );
      this.endpoints.set(result.items);
      this.totalCount.set(result.totalCount);
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to load endpoints.'));
    } finally {
      this.loading.set(false);
    }
  }

  protected async openCreate(): Promise<void> {
    await this.openDialog();
  }

  protected async openEdit(endpoint: Endpoint): Promise<void> {
    await this.openDialog(endpoint);
  }

  protected async toggle(endpoint: Endpoint): Promise<void> {
    try {
      if (endpoint.isActive) {
        await firstValueFrom(this.endpointsApi.disable(endpoint.id));
      } else {
        await firstValueFrom(this.endpointsApi.enable(endpoint.id));
      }
      await this.reload();
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to update monitoring state.'));
    }
  }

  protected async remove(endpoint: Endpoint): Promise<void> {
    if (!confirm(`Delete ${endpoint.name}? This is refused if telemetry or model history still exists.`)) {
      return;
    }

    try {
      await firstValueFrom(this.endpointsApi.delete(endpoint.id));
      await this.reload();
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to delete the endpoint.'));
    }
  }

  private async openDialog(endpoint?: Endpoint): Promise<void> {
    const result = await firstValueFrom(
      this.dialog.open(EndpointFormDialog, { data: { endpoint } }).afterClosed()
    ) as EndpointWriteRequest | undefined;

    if (!result) {
      return;
    }

    try {
      if (endpoint) {
        await firstValueFrom(this.endpointsApi.update(endpoint.id, result));
      } else {
        await firstValueFrom(this.endpointsApi.create(result));
      }
      await this.reload();
    } catch (error) {
      this.error.set(readApiError(error, 'Unable to save the endpoint.'));
    }
  }
}
