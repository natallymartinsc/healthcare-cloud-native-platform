import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { DEVICE_TYPES, DeviceType } from '../../core/api.models';
import { DevicesApi } from '../../core/devices-api';
import { Notifier } from '../../core/notifier';
import { toApiError } from '../../core/problem-details';

@Component({
  selector: 'app-device-form',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  template: `
    <h1>Register device</h1>
    <form [formGroup]="form" (ngSubmit)="save()" class="form-grid">
      <mat-form-field appearance="outline">
        <mat-label>Serial number</mat-label>
        <input matInput formControlName="serialNumber" />
        <mat-error>{{ serverErrors()['serialNumber']?.join(' ') || 'Required: 3-64 letters, digits or hyphens.' }}</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Type</mat-label>
        <mat-select formControlName="type">
          @for (t of types; track t) { <mat-option [value]="t">{{ t }}</mat-option> }
        </mat-select>
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Model</mat-label>
        <input matInput formControlName="model" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Firmware version</mat-label>
        <input matInput formControlName="firmwareVersion" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <div class="actions">
        <a mat-button routerLink="/devices">Cancel</a>
        <button mat-flat-button type="submit" [disabled]="saving()">Register</button>
      </div>
    </form>
  `,
})
export class DeviceForm {
  private readonly api = inject(DevicesApi);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);

  protected readonly types = DEVICE_TYPES;
  protected readonly saving = signal(false);
  protected readonly serverErrors = signal<Record<string, string[]>>({});
  protected readonly form = inject(NonNullableFormBuilder).group({
    serialNumber: ['', [Validators.required, Validators.pattern(/^[A-Za-z0-9-]{3,64}$/)]],
    type: ['VitalSignsMonitor' as DeviceType, Validators.required],
    model: ['', [Validators.required, Validators.maxLength(100)]],
    firmwareVersion: ['', [Validators.required, Validators.maxLength(50)]],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.api.register(this.form.getRawValue()).subscribe({
      next: (device) => {
        this.notifier.success('Device registered.');
        void this.router.navigate(['/devices', device.id]);
      },
      error: (err: unknown) => {
        this.saving.set(false);
        const apiError = toApiError(err);
        this.serverErrors.set(apiError.fieldErrors);
        for (const field of Object.keys(apiError.fieldErrors)) {
          this.form.get(field)?.setErrors({ server: true });
        }
        this.notifier.error(err);
      },
    });
  }
}
