import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { StatePanel } from '../../shared/state-panel/state-panel';

@Component({
  selector: 'app-not-found',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, MatButtonModule, StatePanel],
  template: `
    <app-state-panel
      [empty]="true"
      emptyTitle="Page not found"
      emptyText="That route is not part of the PulseWatch workspace."
    >
      <a mat-stroked-button routerLink="/">Back to dashboard</a>
    </app-state-panel>
  `
})
export class NotFoundPage {}
