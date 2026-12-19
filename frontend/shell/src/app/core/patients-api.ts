import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Paged, Patient, PatientHistoryEntry, PatientInput, RegisterPatientInput } from './api.models';

@Injectable({ providedIn: 'root' })
export class PatientsApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/v1/patients';

  search(search: string, page: number, pageSize: number): Observable<Paged<Patient>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search.trim()) {
      params = params.set('search', search.trim());
    }
    return this.http.get<Paged<Patient>>(this.base, { params });
  }

  get(id: string): Observable<Patient> {
    return this.http.get<Patient>(`${this.base}/${id}`);
  }

  register(input: RegisterPatientInput): Observable<Patient> {
    return this.http.post<Patient>(this.base, input);
  }

  update(id: string, input: PatientInput): Observable<Patient> {
    return this.http.put<Patient>(`${this.base}/${id}`, input);
  }

  deactivate(id: string, reason: string): Observable<Patient> {
    return this.http.post<Patient>(`${this.base}/${id}/deactivate`, { reason });
  }

  history(id: string): Observable<PatientHistoryEntry[]> {
    return this.http.get<PatientHistoryEntry[]>(`${this.base}/${id}/history`);
  }
}
