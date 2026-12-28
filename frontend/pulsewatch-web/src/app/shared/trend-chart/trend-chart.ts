import { Component, input } from '@angular/core';
import { ChartConfiguration } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { lineChartOptions } from '../../core/utils/chart-data';

@Component({
  selector: 'app-trend-chart',
  imports: [BaseChartDirective],
  template: `
    <section class="chart-card">
      <h2>{{ title() }}</h2>
      @if (labels().length === 0) {
        <p class="chart-card__empty">No observations in this range.</p>
      } @else {
        <div class="chart-card__canvas">
          <canvas
            baseChart
            type="line"
            [data]="{ labels: labels(), datasets: datasets() }"
            [options]="options"
          ></canvas>
        </div>
      }
    </section>
  `
})
export class TrendChart {
  readonly title = input.required<string>();
  readonly labels = input<string[]>([]);
  readonly datasets = input<ChartConfiguration<'line'>['data']['datasets']>([]);
  protected readonly options = lineChartOptions;
}
