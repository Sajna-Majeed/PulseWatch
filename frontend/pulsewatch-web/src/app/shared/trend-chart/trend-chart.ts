import { Component, computed, input } from '@angular/core';
import { ChartConfiguration } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { lineChartOptions } from '../../core/utils/chart-data';

@Component({
  selector: 'app-trend-chart',
  imports: [BaseChartDirective],
  template: `
    <section class="chart-card">
      <p class="eyebrow">{{ source() }}</p>
      <h2>{{ title() }}</h2>
      @if (caption()) {
        <p class="muted">{{ caption() }}</p>
      }
      @if (labels().length === 0) {
        <p class="chart-card__empty">{{ emptyText() }}</p>
      } @else {
        <div class="chart-card__canvas">
          <canvas
            baseChart
            type="line"
            [data]="chartData()"
            [options]="options()"
          ></canvas>
        </div>
      }
    </section>
  `
})
export class TrendChart {
  readonly title = input.required<string>();
  readonly source = input('Historical metrics');
  readonly caption = input('Missing minutes are omitted. Lines break where observations are absent.');
  readonly emptyText = input('No observations in this range.');
  readonly yAxisLabel = input('Value');
  readonly labels = input<string[]>([]);
  readonly datasets = input<ChartConfiguration<'line'>['data']['datasets']>([]);
  readonly revision = input(0);

  protected readonly chartData = computed(() => ({
    labels: this.labels(),
    datasets: this.datasets(),
    revision: this.revision()
  }));

  protected readonly options = computed(() => lineChartOptions(this.yAxisLabel()));
}
