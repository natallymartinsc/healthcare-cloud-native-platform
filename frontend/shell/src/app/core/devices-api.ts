import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Assignment, Device, Paged, RegisterDeviceInput } from './api.models';

export interface DeviceQuery {
  search?: string;
  status?: 'Active' | 'Retired';
  patientId?: string;
  page?: number;
  pageSize?: number;
}

@Injectable({ providedIn: 'root' })
export class DevicesApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/v1/devices';

  search(query: DeviceQuery): Observable<Paged<Device>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<Paged<Device>>(this.base, { params });
  }

  get(id: string): Observable<Device> {
    return this.http.get<Device>(`${this.base}/${id}`);
  }

  register(input: RegisterDeviceInput): Observable<Device> {
    return this.http.post<Device>(this.base, input);
  }

  retire(id: string): Observable<Device> {
    return this.http.post<Device>(`${this.base}/${id}/retire`, {});
  }

  assignments(id: string): Observable<Assignment[]> {
    return this.http.get<Assignment[]>(`${this.base}/${id}/assignments`);
  }

  assign(id: string, patientId: string): Observable<Assignment> {
    return this.http.post<Assignment>(`${this.base}/${id}/assignments`, { patientId });
  }

  endAssignment(id: string): Observable<Assignment> {
    return this.http.post<Assignment>(`${this.base}/${id}/assignments/current/end`, {});
  }
}
