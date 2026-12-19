import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { Device } from '../../core/api.models';
import { DevicesApi } from '../../core/devices-api';
import { Notifier } from '../../core/notifier';

@Component({
  selector: 'app-device-list',
  imports: [RouterLink, MatButtonModule, MatIconModule, MatPaginatorModule, MatTableModule],
  template: `
    <header class="page-header">
      <h1>Devices</h1>
      <a mat-flat-button routerLink="/devices/new"><mat-icon>add</mat-icon> Register device</a>
    </header>

    <table mat-table [dataSource]="devices()" class="mat-elevation-z1">
      <ng-container matColumnDef="serial">
        <th mat-header-cell *matHeaderCellDef>Serial</th>
        <td mat-cell *matCellDef="let d"><a [routerLink]="['/devices', d.id]">{{ d.serialNumber }}</a></td>
      </ng-container>
      <ng-container matColumnDef="type">
        <th mat-header-cell *matHeaderCellDef>Type</th>
        <td mat-cell *matCellDef="let d">{{ d.type }}</td>
      </ng-container>
      <ng-container matColumnDef="status">
        <th mat-header-cell *matHeaderCellDef>Status</th>
        <td mat-cell *matCellDef="let d">{{ d.status }}</td>
      </ng-container>
      <ng-container matColumnDef="assigned">
        <th mat-header-cell *matHeaderCellDef>Assigned</th>
        <td mat-cell *matCellDef="let d">
          @if (d.currentAssignment) { <a [routerLink]="['/patients', d.currentAssignment.patientId]">Yes</a> } @else { No }
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns"></tr>
      <tr class="mat-row" *matNoDataRow>
        <td class="mat-cell empty" [attr.colspan]="columns.length">No devices registered.</td>
      </tr>
    </table>
    <mat-paginator [length]="total()" [pageIndex]="pageIndex()" [pageSize]="20" (page)="onPage($event)" />
  `,
})
export class DeviceList implements OnInit {
  private readonly api = inject(DevicesApi);
  private readonly notifier = inject(Notifier);

  protected readonly columns = ['serial', 'type', 'status', 'assigned'];
  protected readonly devices = signal<Device[]>([]);
  protected readonly total = signal(0);
  protected readonly pageIndex = signal(0);

  ngOnInit(): void {
    this.load();
  }

  protected onPage(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
    this.load();
  }

  private load(): void {
    this.api.search({ page: this.pageIndex() + 1, pageSize: 20 }).subscribe({
      next: (page) => {
        this.devices.set(page.items);
        this.total.set(page.totalCount);
      },
      error: (e: unknown) => this.notifier.error(e),
    });
  }
}
