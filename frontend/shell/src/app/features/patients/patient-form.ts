import { Component, OnInit, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { Patient, SEXES, Sex } from '../../core/api.models';
import { Notifier } from '../../core/notifier';
import { PatientsApi } from '../../core/patients-api';
import { toApiError } from '../../core/problem-details';

/** Create (route /patients/new) and edit (route /patients/:id/edit) form. */
@Component({
  selector: 'app-patient-form',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  template: `
    <h1>{{ id() ? 'Edit patient' : 'New patient' }}</h1>
    <p class="hint">Synthetic data only. Never enter real patient information.</p>

    <form [formGroup]="form" (ngSubmit)="save()" class="form-grid">
      <mat-form-field appearance="outline">
        <mat-label>Medical record number</mat-label>
        <input matInput formControlName="medicalRecordNumber" placeholder="MRN-00000000" />
        <mat-error>{{ errorFor('medicalRecordNumber') }}</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Given name</mat-label>
        <input matInput formControlName="givenName" />
        <mat-error>{{ errorFor('givenName') }}</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Family name</mat-label>
        <input matInput formControlName="familyName" />
        <mat-error>{{ errorFor('familyName') }}</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Birth date</mat-label>
        <input matInput type="date" formControlName="birthDate" />
        <mat-error>{{ errorFor('birthDate') }}</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline">
        <mat-label>Sex</mat-label>
        <mat-select formControlName="sex">
          @for (s of sexes; track s) { <mat-option [value]="s">{{ s }}</mat-option> }
        </mat-select>
        <mat-error>{{ errorFor('sex') }}</mat-error>
      </mat-form-field>

      <div class="actions">
        <a mat-button [routerLink]="id() ? ['/patients', id()] : ['/patients']">Cancel</a>
        <button mat-flat-button type="submit" [disabled]="saving()">Save</button>
      </div>
    </form>
  `,
})
export class PatientForm implements OnInit {
  /** Bound from the route parameter (withComponentInputBinding). */
  readonly id = input<string>();

  private readonly api = inject(PatientsApi);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);

  protected readonly sexes = SEXES;
  protected readonly saving = signal(false);
  private readonly serverErrors = signal<Record<string, string[]>>({});

  protected readonly form = inject(NonNullableFormBuilder).group({
    medicalRecordNumber: ['', [Validators.required, Validators.pattern(/^MRN-\d{8}$/)]],
    givenName: ['', [Validators.required, Validators.maxLength(100)]],
    familyName: ['', [Validators.required, Validators.maxLength(100)]],
    birthDate: ['', Validators.required],
    sex: ['Unknown' as Sex, Validators.required],
  });

  ngOnInit(): void {
    const id = this.id();
    if (id) {
      // The MRN is the business identity and cannot change after registration.
      this.form.controls.medicalRecordNumber.disable();
      this.api.get(id).subscribe({ next: (p) => this.form.patchValue(p), error: (e: unknown) => this.notifier.error(e) });
    }
  }

  protected errorFor(field: keyof typeof this.form.controls): string {
    const server = this.serverErrors()[field];
    if (server?.length) {
      return server.join(' ');
    }
    const errors = this.form.controls[field].errors ?? {};
    if (errors['required']) return 'Required.';
    if (errors['pattern']) return 'Use the format MRN-00000000.';
    if (errors['maxlength']) return 'Too long.';
    return '';
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.serverErrors.set({});
    const id = this.id();
    const { medicalRecordNumber, ...demographics } = this.form.getRawValue();
    const request: Observable<Patient> = id
      ? this.api.update(id, demographics)
      : this.api.register({ medicalRecordNumber, ...demographics });

    request.subscribe({
      next: (patient) => {
        this.notifier.success('Patient saved.');
        void this.router.navigate(['/patients', patient.id]);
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
