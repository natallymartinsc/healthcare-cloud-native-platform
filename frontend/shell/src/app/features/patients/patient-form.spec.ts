import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { provideRouter } from '@angular/router';
import { PatientForm } from './patient-form';

describe('PatientForm', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PatientForm],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  // `form` is protected; tests reach it through a narrow structural type instead of `any`.
  function fill(fixture: ComponentFixture<PatientForm>, mrn: string): void {
    const { form } = fixture.componentInstance as unknown as { form: FormGroup };
    form.setValue({ medicalRecordNumber: mrn, givenName: 'Ana', familyName: 'Souza', birthDate: '1980-05-01', sex: 'Female' });
  }

  it('does not call the API when the MRN format is invalid', async () => {
    const fixture = TestBed.createComponent(PatientForm);
    await fixture.whenStable();
    fill(fixture, 'MRN-12');

    (fixture.nativeElement as HTMLElement).querySelector('form')!.dispatchEvent(new Event('submit'));

    http.expectNone('/api/v1/patients');
  });

  it('shows server field errors next to the field', async () => {
    const fixture = TestBed.createComponent(PatientForm);
    await fixture.whenStable();
    fill(fixture, 'MRN-00000001');

    (fixture.nativeElement as HTMLElement).querySelector('form')!.dispatchEvent(new Event('submit'));
    http.expectOne('/api/v1/patients').flush(
      { title: 'Validation', errors: { BirthDate: ['Must be between 1900-01-01 and today.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Must be between 1900-01-01 and today.');
  });
});
