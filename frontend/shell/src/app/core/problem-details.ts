import { HttpErrorResponse } from '@angular/common/http';

/** RFC 9457 problem details as returned by the backend services. */
interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

export interface ApiError {
  message: string;
  /** Field errors keyed by camelCase field name, ready to show next to form controls. */
  fieldErrors: Record<string, string[]>;
}

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { message: 'Unexpected error.', fieldErrors: {} };
  }
  if (error.status === 0) {
    return { message: 'The server is unreachable. Is the backend running?', fieldErrors: {} };
  }
  const problem = (typeof error.error === 'object' && error.error !== null ? error.error : {}) as ProblemDetails;
  const fieldErrors: Record<string, string[]> = {};
  for (const [field, messages] of Object.entries(problem.errors ?? {})) {
    fieldErrors[field.charAt(0).toLowerCase() + field.slice(1)] = messages;
  }
  return {
    message: problem.detail ?? problem.title ?? `Request failed with status ${error.status}.`,
    fieldErrors,
  };
}
