import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { HealthService } from '../../core/services/health.service';
import { HealthStatus } from '../../core/models/api-response';

@Component({
  selector: 'app-overview',
  imports: [DatePipe, MatCardModule, MatButtonModule, MatProgressSpinnerModule],
  templateUrl: './overview.html',
  styleUrl: './overview.scss'
})
export class Overview implements OnInit {
  private readonly healthService = inject(HealthService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly health = signal<HealthStatus | null>(null);

  ngOnInit(): void {
    this.refresh();
  }

  protected refresh(): void {
    this.loading.set(true);
    this.error.set(null);

    this.healthService.getStatus().subscribe({
      next: (response) => {
        this.health.set(response.data);
        this.loading.set(false);
      },
      error: () => {
        this.health.set(null);
        this.error.set('Unable to reach the PulseWatch API. Start the backend on http://localhost:5080.');
        this.loading.set(false);
      }
    });
  }
}
