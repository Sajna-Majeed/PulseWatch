import { Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';

@Component({
  selector: 'app-placeholder',
  imports: [MatCardModule],
  template: `
    <mat-card class="placeholder">
      <p class="eyebrow">Upcoming module</p>
      <h1>{{ title() }}</h1>
      <p>{{ description() }}</p>
    </mat-card>
  `,
  styles: `
    .placeholder {
      background: #121c2e;
      color: #e8eef7;
      border: 1px solid rgba(125, 211, 252, 0.12);
      padding: 24px;
    }
    .eyebrow {
      margin: 0 0 8px;
      color: #22d3ee;
      font-size: 0.75rem;
      letter-spacing: 0.12em;
      text-transform: uppercase;
    }
    h1, p { margin: 0; }
    p { margin-top: 8px; color: #9fb0c5; }
  `
})
export class Placeholder {
  readonly title = input.required<string>();
  readonly description = input.required<string>();
}
