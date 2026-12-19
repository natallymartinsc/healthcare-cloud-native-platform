import { HttpErrorResponse } from '@angular/common/http';
import { toApiError } from './problem-details';

describe('toApiError', () => {
  it('maps validation problem details to camelCase field errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { title: 'One or more validation errors occurred.', errors: { MedicalRecordNumber: ['Bad format.'], GivenName: ['Is required.'] } },
    });

    const result = toApiError(error);

    expect(result.fieldErrors).toEqual({ medicalRecordNumber: ['Bad format.'], givenName: ['Is required.'] });
    expect(result.message).toBe('One or more validation errors occurred.');
  });

  it('prefers detail over title for conflicts', () => {
    const error = new HttpErrorResponse({ status: 409, error: { title: 'Conflict', detail: 'Device SN-1 is already assigned.' } });

    expect(toApiError(error).message).toBe('Device SN-1 is already assigned.');
  });

  it('explains network failures', () => {
    expect(toApiError(new HttpErrorResponse({ status: 0 })).message).toContain('unreachable');
  });

  it('handles non-JSON error bodies', () => {
    const result = toApiError(new HttpErrorResponse({ status: 502, error: '<html>Bad gateway</html>' }));

    expect(result.message).toBe('Request failed with status 502.');
    expect(result.fieldErrors).toEqual({});
  });
});
