import { HttpErrorResponse } from '@angular/common/http';
import { ApiProblemDetails } from '../models/auth.models';

export function extractApiErrorMessage(err: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (!(err instanceof HttpErrorResponse)) {
    return fallback;
  }

  if (err.status === 0) {
    return 'Unable to reach the server. Please check your connection.';
  }

  if (err.status === 429) {
    return 'Too many attempts. Please wait a minute and try again.';
  }

  const body = err.error as ApiProblemDetails | string | null | undefined;
  if (typeof body === 'string' && body.trim().length > 0) {
    return body;
  }

  if (body && typeof body === 'object') {
    if (body.errors) {
      const messages = Object.values(body.errors).flat().filter(Boolean);
      if (messages.length > 0) {
        return messages[0];
      }
    }

    if (body.detail) {
      return body.detail;
    }

    if (body.title && body.title !== 'Bad Request') {
      return body.title;
    }
  }

  return fallback;
}
