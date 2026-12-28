import { Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

@Component({
  selector: 'app-state-panel',
  imports: [MatCardModule, MatProgressSpinnerModule],
  template: `
    @if (loading()) {
      <div class="state" role="status" aria-live="polite">
        <mat-spinner diameter="36"></mat-spinner>
        <p>{{ loadingText() }}</p>
      </div>
    } @else if (error()) {
      <mat-card class="state state--error" role="alert">
        <h2>{{ errorTitle() }}</h2>
        <p>{{ error() }}</p>
        <ng-content />
      </mat-card>
    } @else if (empty()) {
      <mat-card class="state">
        <h2>{{ emptyTitle() }}</h2>
        <p>{{ emptyText() }}</p>
        <ng-content />
      </mat-card>
    }
  `
})
export class StatePanel {
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly empty = input(false);
  readonly loadingText = input('Loading…');
  readonly errorTitle = input('Unable to load data');
  readonly emptyTitle = input('No data yet');
  readonly emptyText = input('There is nothing to display for the current filters.');
}
