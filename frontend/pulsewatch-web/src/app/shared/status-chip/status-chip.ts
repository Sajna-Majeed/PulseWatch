import { Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-status-chip',
  template: `<span class="chip" [class]="tone()">{{ label() }}</span>`
})
export class StatusChip {
  readonly label = input.required<string>();
  protected readonly tone = computed(() => {
    const value = this.label().toLowerCase();
    if (['healthy', 'succeeded', 'active', 'low'].includes(value)) {
      return 'chip chip--ok';
    }
    if (['pending', 'training', 'medium', 'degraded'].includes(value)) {
      return 'chip chip--warn';
    }
    if (['failed', 'high', 'inactive'].includes(value)) {
      return 'chip chip--bad';
    }
    return 'chip';
  });
}
