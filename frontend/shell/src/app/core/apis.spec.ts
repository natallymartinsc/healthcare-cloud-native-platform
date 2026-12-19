import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { DevicesApi } from './devices-api';
import { PatientsApi } from './patients-api';

describe('API clients', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('PatientsApi.search sends trimmed search and paging, omitting empty search', () => {
    const api = TestBed.inject(PatientsApi);

    api.search('  ana ', 2, 20).subscribe();
    api.search('   ', 1, 10).subscribe();

    http.expectOne('/api/v1/patients?page=2&pageSize=20&search=ana').flush({ items: [], page: 2, pageSize: 20, totalCount: 0 });
    http.expectOne('/api/v1/patients?page=1&pageSize=10').flush({ items: [], page: 1, pageSize: 10, totalCount: 0 });
  });

  it('DevicesApi.search only sends defined filters', () => {
    const api = TestBed.inject(DevicesApi);

    api.search({ patientId: 'p1', search: '', pageSize: 100 }).subscribe();

    const req = http.expectOne((r) => r.url === '/api/v1/devices');
    expect(req.request.params.keys().sort()).toEqual(['pageSize', 'patientId']);
    req.flush({ items: [], page: 1, pageSize: 100, totalCount: 0 });
  });

  it('DevicesApi.assign posts the patient id to the assignments endpoint', () => {
    const api = TestBed.inject(DevicesApi);

    api.assign('d1', 'p1').subscribe();

    const req = http.expectOne('/api/v1/devices/d1/assignments');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ patientId: 'p1' });
    req.flush({});
  });
});
