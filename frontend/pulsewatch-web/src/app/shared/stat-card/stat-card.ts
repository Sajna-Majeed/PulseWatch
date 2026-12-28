import { Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';

@Component({
  selector: 'app-stat-card',
  imports: [MatCardModule],
  template: `
    <mat-card class="stat-card">
      <p class="stat-card__label">{{ label() }}</p>
      <p class="stat-card__value">{{ value() }}</p>
      @if (hint()) {
        <p class="stat-card__hint">{{ hint() }}</p>
      }
    </mat-card>
  `
})
export class StatCard {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly hint = input<string>('');
}
