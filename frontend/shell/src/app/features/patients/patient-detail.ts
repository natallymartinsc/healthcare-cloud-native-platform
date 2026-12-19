import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatListModule } from '@angular/material/list';
import { RouterLink } from '@angular/router';
import { Device, Patient, PatientHistoryEntry } from '../../core/api.models';
import { DevicesApi } from '../../core/devices-api';
import { Notifier } from '../../core/notifier';
import { PatientsApi } from '../../core/patients-api';

@Component({
  selector: 'app-patient-detail',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatListModule],
  template: `
    @if (patient(); as p) {
      <header class="page-header">
        <h1>{{ p.familyName }}, {{ p.givenName }} <small>{{ p.medicalRecordNumber }}</small></h1>
        @if (p.status === 'Active') { <a mat-stroked-button [routerLink]="['/patients', p.id, 'edit']">Edit</a> }
      </header>

      <mat-card appearance="outlined">
        <mat-card-content class="facts">
          <span><strong>Birth date:</strong> {{ p.birthDate | date: 'yyyy-MM-dd' }}</span>
          <span><strong>Sex:</strong> {{ p.sex }}</span>
          <span><strong>Status:</strong> {{ p.status }}</span>
          @if (p.deactivationReason) { <span><strong>Reason:</strong> {{ p.deactivationReason }}</span> }
        </mat-card-content>
      </mat-card>

      <h2>Assigned devices</h2>
      @if (devices().length === 0) { <p>No devices currently assigned.</p> }
      <mat-list>
        @for (d of devices(); track d.id) {
          <mat-list-item>
            <a matListItemTitle [routerLink]="['/devices', d.id]">{{ d.serialNumber }}</a>
            <span matListItemLine>{{ d.type }} · since {{ d.currentAssignment?.assignedAt | date: 'yyyy-MM-dd HH:mm' }}</span>
          </mat-list-item>
        }
      </mat-list>

      <h2>History</h2>
      <mat-list>
        @for (h of history(); track h.id) {
          <mat-list-item>
            <span matListItemTitle>{{ h.changeType }}</span>
            <span matListItemLine>{{ h.occurredAt | date: 'yyyy-MM-dd HH:mm:ss' }} — {{ h.details }}</span>
          </mat-list-item>
        }
      </mat-list>

      @if (p.status === 'Active') {
        <h2>Deactivate</h2>
        <div class="inline-form">
          <mat-form-field appearance="outline">
            <mat-label>Reason (optional)</mat-label>
            <input matInput [formControl]="reason" maxlength="500" />
          </mat-form-field>
          <button mat-stroked-button color="warn" (click)="deactivate(p.id)">Deactivate patient</button>
        </div>
      }
    }
  `,
})
export class PatientDetail implements OnInit {
  readonly id = input.required<string>();

  private readonly patientsApi = inject(PatientsApi);
  private readonly devicesApi = inject(DevicesApi);
  private readonly notifier = inject(Notifier);

  protected readonly patient = signal<Patient | null>(null);
  protected readonly history = signal<PatientHistoryEntry[]>([]);
  protected readonly devices = signal<Device[]>([]);
  protected readonly reason = new FormControl('', { nonNullable: true });

  ngOnInit(): void {
    this.load();
  }

  protected deactivate(id: string): void {
    this.patientsApi.deactivate(id, this.reason.value).subscribe({
      next: () => {
        this.notifier.success('Patient deactivated.');
        this.load();
      },
      error: (e: unknown) => this.notifier.error(e),
    });
  }

  private load(): void {
    const id = this.id();
    this.patientsApi.get(id).subscribe({ next: (p) => this.patient.set(p), error: (e: unknown) => this.notifier.error(e) });
    this.patientsApi.history(id).subscribe({ next: (h) => this.history.set(h), error: (e: unknown) => this.notifier.error(e) });
    this.devicesApi.search({ patientId: id, pageSize: 100 }).subscribe({
      next: (page) => this.devices.set(page.items),
      error: (e: unknown) => this.notifier.error(e),
    });
  }
}
