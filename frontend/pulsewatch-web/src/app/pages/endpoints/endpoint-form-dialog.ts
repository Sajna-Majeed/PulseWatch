import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Endpoint, HTTP_METHODS } from '../../core/models/endpoint';

export interface EndpointDialogData {
  endpoint?: Endpoint;
}

@Component({
  selector: 'app-endpoint-form-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule
  ],
  template: `
    <h2 mat-dialog-title>{{ data.endpoint ? 'Edit endpoint' : 'Add endpoint' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="dialog-form">
        <mat-form-field appearance="outline" class="full-width">
          <mat-label>Name</mat-label>
          <input matInput formControlName="name" />
          @if (form.controls.name.touched && form.controls.name.hasError('required')) {
            <mat-error>Name is required.</mat-error>
          }
          @if (form.controls.name.hasError('maxlength')) {
            <mat-error>Name must be 200 characters or fewer.</mat-error>
          }
        </mat-form-field>
        <mat-form-field appearance="outline" class="full-width">
          <mat-label>Base URL</mat-label>
          <input matInput formControlName="baseUrl" placeholder="https://api.example.com/health" />
          @if (form.controls.baseUrl.touched && form.controls.baseUrl.hasError('required')) {
            <mat-error>Base URL is required.</mat-error>
          }
          @if (form.controls.baseUrl.hasError('pattern')) {
            <mat-error>Use an absolute http or https URL.</mat-error>
          }
        </mat-form-field>
        <mat-form-field appearance="outline" class="full-width">
          <mat-label>HTTP method</mat-label>
          <mat-select formControlName="httpMethod">
            @for (method of methods; track method) {
              <mat-option [value]="method">{{ method }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline" class="full-width">
          <mat-label>Description</mat-label>
          <textarea matInput rows="3" formControlName="description"></textarea>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit" [disabled]="form.invalid">Save</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .dialog-form {
      display: grid;
      gap: 8px;
      min-width: min(480px, 80vw);
      padding-top: 8px;
    }
  `
})
export class EndpointFormDialog {
  private readonly dialogRef = inject(MatDialogRef<EndpointFormDialog>);
  private readonly formBuilder = inject(FormBuilder);
  protected readonly data = inject<EndpointDialogData>(MAT_DIALOG_DATA);
  protected readonly methods = HTTP_METHODS;

  protected readonly form = this.formBuilder.nonNullable.group({
    name: [this.data.endpoint?.name ?? '', [Validators.required, Validators.maxLength(200)]],
    baseUrl: [
      this.data.endpoint?.baseUrl ?? '',
      [Validators.required, Validators.pattern(/^https?:\/\/.+/i)]
    ],
    httpMethod: [this.data.endpoint?.httpMethod ?? 'GET', [Validators.required]],
    description: [this.data.endpoint?.description ?? '']
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.dialogRef.close({
      name: value.name.trim(),
      baseUrl: value.baseUrl.trim(),
      httpMethod: value.httpMethod,
      description: value.description.trim() || null,
      isActive: this.data.endpoint?.isActive ?? true
    });
  }
}
