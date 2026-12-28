import { HttpErrorResponse } from '@angular/common/http';
import { ApiResponse } from '../models/api-response';

export function readApiError(error: unknown, fallback = 'The request could not be completed.'): string {
  if (error instanceof HttpErrorResponse) {
    const payload = error.error as ApiResponse<unknown> | string | null;
    if (payload && typeof payload === 'object') {
      if (payload.errors?.length) {
        return payload.errors.join(' ');
      }
      if (payload.message) {
        return payload.message;
      }
    }

    if (error.status === 0) {
      return 'Unable to reach the PulseWatch API.';
    }
  }

  if (error instanceof Error && error.message) {
    return error.message;
  }

  return fallback;
}

export function isNotFound(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status === 404;
}
