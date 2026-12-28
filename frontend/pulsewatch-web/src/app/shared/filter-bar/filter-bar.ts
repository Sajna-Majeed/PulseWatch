import { Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Endpoint } from '../../core/models/endpoint';
import { LookbackHours } from '../../core/models/metric';

@Component({
  selector: 'app-filter-bar',
  imports: [FormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  template: `
    <div class="filter-row">
      @if (showEndpoint()) {
        <mat-form-field appearance="outline">
          <mat-label>Endpoint</mat-label>
          <mat-select [ngModel]="endpointId()" (ngModelChange)="endpointIdChange.emit($event)">
            @if (allowAllEndpoints()) {
              <mat-option value="">All endpoints</mat-option>
            }
            @for (endpoint of endpoints(); track endpoint.id) {
              <mat-option [value]="endpoint.id">{{ endpoint.name }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      }
      <mat-form-field appearance="outline">
        <mat-label>From (UTC)</mat-label>
        <input matInput type="datetime-local" [ngModel]="fromInput()" (ngModelChange)="fromInputChange.emit($event)" />
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>To (UTC)</mat-label>
        <input matInput type="datetime-local" [ngModel]="toInput()" (ngModelChange)="toInputChange.emit($event)" />
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Lookback</mat-label>
        <mat-select [ngModel]="lookbackHours()" (ngModelChange)="lookbackChange.emit($event)">
          <mat-option [value]="1">Last hour</mat-option>
          <mat-option [value]="6">Last 6 hours</mat-option>
          <mat-option [value]="24">Last 24 hours</mat-option>
          <mat-option [value]="168">Last 7 days</mat-option>
        </mat-select>
      </mat-form-field>
      <button mat-stroked-button type="button" (click)="apply.emit()">Apply filters</button>
    </div>
  `
})
export class FilterBar {
  readonly endpoints = input<Endpoint[]>([]);
  readonly endpointId = input('');
  readonly fromInput = input('');
  readonly toInput = input('');
  readonly lookbackHours = input<LookbackHours>(6);
  readonly allowAllEndpoints = input(true);
  readonly showEndpoint = input(true);

  readonly endpointIdChange = output<string>();
  readonly fromInputChange = output<string>();
  readonly toInputChange = output<string>();
  readonly lookbackChange = output<LookbackHours>();
  readonly apply = output<void>();
}
