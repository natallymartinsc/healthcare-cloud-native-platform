import { DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged, filter, switchMap } from 'rxjs';
import { Assignment, Device, Patient } from '../../core/api.models';
import { DevicesApi } from '../../core/devices-api';
import { Notifier } from '../../core/notifier';
import { PatientsApi } from '../../core/patients-api';

@Component({
  selector: 'app-device-detail',
  imports: [
    DatePipe, ReactiveFormsModule, RouterLink, MatAutocompleteModule, MatButtonModule, MatCardModule,
    MatChipsModule, MatFormFieldModule, MatInputModule, MatTableModule,
  ],
  template: `
    @if (device(); as d) {
      <header class="page-header">
        <h1>{{ d.serialNumber }} <small>{{ d.type }}</small></h1>
        @if (d.status === 'Active' && !d.currentAssignment) {
          <button mat-stroked-button color="warn" (click)="retire(d.id)">Retire</button>
        }
      </header>

      <mat-card appearance="outlined">
        <mat-card-content class="facts">
          <span><strong>Model:</strong> {{ d.model }}</span>
          <span><strong>Firmware:</strong> {{ d.firmwareVersion }}</span>
          <span><strong>Status:</strong> {{ d.status }}</span>
          <mat-chip-set>@for (s of d.supportedSignals; track s) { <mat-chip>{{ s }}</mat-chip> }</mat-chip-set>
        </mat-card-content>
      </mat-card>

      <h2>Current assignment</h2>
      @if (d.currentAssignment; as a) {
        <p>
          Assigned to <a [routerLink]="['/patients', a.patientId]">{{ patientLabel(a.patientId) }}</a>
          since {{ a.assignedAt | date: 'yyyy-MM-dd HH:mm' }}.
          <button mat-stroked-button (click)="endAssignment(d.id)">End assignment</button>
        </p>
      } @else if (d.status === 'Active') {
        <div class="inline-form">
          <mat-form-field appearance="outline" class="grow">
            <mat-label>Assign to patient (search name or MRN)</mat-label>
            <input matInput [formControl]="patientSearch" [matAutocomplete]="auto" />
            <mat-autocomplete #auto="matAutocomplete" [displayWith]="display" (optionSelected)="selected.set($event.option.value)">
              @for (p of candidates(); track p.id) {
                <mat-option [value]="p">{{ p.familyName }}, {{ p.givenName }} ({{ p.medicalRecordNumber }})</mat-option>
              }
            </mat-autocomplete>
          </mat-form-field>
          <button mat-flat-button [disabled]="!selected()" (click)="assign(d.id)">Assign</button>
        </div>
      } @else {
        <p>Retired devices cannot be assigned.</p>
      }

      <h2>Assignment history</h2>
      <table mat-table [dataSource]="assignments()" class="mat-elevation-z1">
        <ng-container matColumnDef="patient">
          <th mat-header-cell *matHeaderCellDef>Patient</th>
          <td mat-cell *matCellDef="let a"><a [routerLink]="['/patients', a.patientId]">{{ patientLabel(a.patientId) }}</a></td>
        </ng-container>
        <ng-container matColumnDef="from">
          <th mat-header-cell *matHeaderCellDef>From</th>
          <td mat-cell *matCellDef="let a">{{ a.assignedAt | date: 'yyyy-MM-dd HH:mm:ss' }}</td>
        </ng-container>
        <ng-container matColumnDef="to">
          <th mat-header-cell *matHeaderCellDef>To</th>
          <td mat-cell *matCellDef="let a">{{ a.unassignedAt ? (a.unassignedAt | date: 'yyyy-MM-dd HH:mm:ss') : 'open' }}</td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
    }
  `,
})
export class DeviceDetail implements OnInit {
  readonly id = input.required<string>();

  private readonly devicesApi = inject(DevicesApi);
  private readonly patientsApi = inject(PatientsApi);
  private readonly notifier = inject(Notifier);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly columns = ['patient', 'from', 'to'];
  protected readonly device = signal<Device | null>(null);
  protected readonly assignments = signal<Assignment[]>([]);
  protected readonly candidates = signal<Patient[]>([]);
  protected readonly selected = signal<Patient | null>(null);
  protected readonly patientSearch = new FormControl<string | Patient>('', { nonNullable: true });
  private readonly patientNames = signal<Record<string, string>>({});

  protected readonly display = (p: Patient | string | null): string =>
    p && typeof p === 'object' ? `${p.familyName}, ${p.givenName}` : (p ?? '');

  ngOnInit(): void {
    this.patientSearch.valueChanges
      .pipe(
        filter((v): v is string => typeof v === 'string'),
        debounceTime(300),
        distinctUntilChanged(),
        switchMap((term) => this.patientsApi.search(term, 1, 10)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (page) => {
          this.selected.set(null);
          this.candidates.set(page.items.filter((p) => p.status === 'Active'));
        },
        error: (e: unknown) => this.notifier.error(e),
      });
    this.load();
  }

  protected patientLabel(patientId: string): string {
    return this.patientNames()[patientId] ?? patientId.slice(0, 8);
  }

  protected assign(deviceId: string): void {
    const patient = this.selected();
    if (!patient) return;
    this.devicesApi.assign(deviceId, patient.id).subscribe({
      next: () => {
        this.notifier.success('Device assigned.');
        this.patientSearch.setValue('');
        this.selected.set(null);
        this.load();
      },
      error: (e: unknown) => this.notifier.error(e),
    });
  }

  protected endAssignment(deviceId: string): void {
    this.devicesApi.endAssignment(deviceId).subscribe({
      next: () => {
        this.notifier.success('Assignment ended.');
        this.load();
      },
      error: (e: unknown) => this.notifier.error(e),
    });
  }

  protected retire(deviceId: string): void {
    this.devicesApi.retire(deviceId).subscribe({
      next: () => {
        this.notifier.success('Device retired.');
        this.load();
      },
      error: (e: unknown) => this.notifier.error(e),
    });
  }

  private load(): void {
    const id = this.id();
    this.devicesApi.get(id).subscribe({ next: (d) => this.device.set(d), error: (e: unknown) => this.notifier.error(e) });
    this.devicesApi.assignments(id).subscribe({
      next: (list) => {
        this.assignments.set(list);
        this.resolvePatientNames(list);
      },
      error: (e: unknown) => this.notifier.error(e),
    });
  }

  // The device service only knows patient IDs; names come from the patient service.
  private resolvePatientNames(list: Assignment[]): void {
    const unknown = [...new Set(list.map((a) => a.patientId))].filter((id) => !this.patientNames()[id]);
    for (const patientId of unknown) {
      this.patientsApi.get(patientId).subscribe({
        next: (p) => this.patientNames.update((names) => ({ ...names, [patientId]: `${p.familyName}, ${p.givenName}` })),
        error: () => this.patientNames.update((names) => ({ ...names, [patientId]: 'Unknown patient' })),
      });
    }
  }
}
