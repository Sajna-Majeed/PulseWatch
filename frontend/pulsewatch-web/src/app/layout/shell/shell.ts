import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { catchError, map, of, startWith } from 'rxjs';
import { HealthService } from '../../core/services/health.service';
import { StatusChip } from '../../shared/status-chip/status-chip';

@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatSidenavModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
    StatusChip
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss'
})
export class Shell {
  private readonly breakpoints = inject(BreakpointObserver);
  private readonly healthService = inject(HealthService);

  protected readonly isHandset = toSignal(
    this.breakpoints.observe([Breakpoints.Handset, Breakpoints.TabletPortrait]).pipe(
      map((result) => result.matches)
    ),
    { initialValue: false }
  );

  protected readonly health = toSignal(
    this.healthService.getStatus().pipe(
      catchError(() => of(null)),
      startWith(null)
    ),
    { initialValue: null }
  );

  protected readonly navItems = [
    { path: '/', label: 'Dashboard', icon: 'monitor_heart' },
    { path: '/endpoints', label: 'Endpoints', icon: 'hub' },
    { path: '/anomalies', label: 'Anomalies', icon: 'crisis_alert' },
    { path: '/forecasts', label: 'Forecasts', icon: 'timeline' },
    { path: '/models', label: 'Models', icon: 'psychology' }
  ];
}
