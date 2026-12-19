import { DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { Patient } from '../../core/api.models';
import { Notifier } from '../../core/notifier';
import { PatientsApi } from '../../core/patients-api';

@Component({
  selector: 'app-patient-list',
  imports: [
    DatePipe, ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatIconModule,
    MatInputModule, MatPaginatorModule, MatProgressBarModule, MatTableModule,
  ],
  template: `
    <header class="page-header">
      <h1>Patients</h1>
      <a mat-flat-button routerLink="/patients/new"><mat-icon>person_add</mat-icon> New patient</a>
    </header>

    <mat-form-field class="search" appearance="outline">
      <mat-label>Search by name or MRN</mat-label>
      <input matInput [formControl]="search" autocomplete="off" />
    </mat-form-field>

    @if (loading()) { <mat-progress-bar mode="indeterminate" /> }

    <table mat-table [dataSource]="patients()" class="mat-elevation-z1">
      <ng-container matColumnDef="mrn">
        <th mat-header-cell *matHeaderCellDef>MRN</th>
        <td mat-cell *matCellDef="let p">{{ p.medicalRecordNumber }}</td>
      </ng-container>
      <ng-container matColumnDef="name">
        <th mat-header-cell *matHeaderCellDef>Name</th>
        <td mat-cell *matCellDef="let p"><a [routerLink]="['/patients', p.id]">{{ p.familyName }}, {{ p.givenName }}</a></td>
      </ng-container>
      <ng-container matColumnDef="birthDate">
        <th mat-header-cell *matHeaderCellDef>Birth date</th>
        <td mat-cell *matCellDef="let p">{{ p.birthDate | date: 'yyyy-MM-dd' }}</td>
      </ng-container>
      <ng-container matColumnDef="status">
        <th mat-header-cell *matHeaderCellDef>Status</th>
        <td mat-cell *matCellDef="let p">{{ p.status }}</td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns"></tr>
      <tr class="mat-row" *matNoDataRow>
        <td class="mat-cell empty" [attr.colspan]="columns.length">No patients found.</td>
      </tr>
    </table>

    <mat-paginator [length]="total()" [pageIndex]="pageIndex()" [pageSize]="pageSize()"
                   [pageSizeOptions]="[10, 20, 50]" (page)="onPage($event)" />
  `,
})
export class PatientList implements OnInit {
  private readonly api = inject(PatientsApi);
  private readonly notifier = inject(Notifier);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly columns = ['mrn', 'name', 'birthDate', 'status'];
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly patients = signal<Patient[]>([]);
  protected readonly total = signal(0);
  protected readonly pageIndex = signal(0);
  protected readonly pageSize = signal(20);
  protected readonly loading = signal(false);

  ngOnInit(): void {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.pageIndex.set(0);
        this.load();
      });
    this.load();
  }

  protected onPage(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
    this.load();
  }

  private load(): void {
    this.loading.set(true);
    this.api.search(this.search.value, this.pageIndex() + 1, this.pageSize()).subscribe({
      next: (page) => {
        this.patients.set(page.items);
        this.total.set(page.totalCount);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.loading.set(false);
        this.notifier.error(err);
      },
    });
  }
}
