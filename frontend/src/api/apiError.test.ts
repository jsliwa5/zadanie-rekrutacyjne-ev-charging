import { AxiosError, AxiosHeaders } from 'axios';
import { describe, expect, it } from 'vitest';
import { parseApiError, type ProblemDetails } from './apiError';

function createAxiosError(status: number, data: ProblemDetails): AxiosError<ProblemDetails> {
  return new AxiosError<ProblemDetails>('Request failed', 'ERR_BAD_REQUEST', undefined, undefined, {
    status,
    statusText: 'Error',
    headers: new AxiosHeaders(),
    config: { headers: new AxiosHeaders() },
    data,
  });
}

describe('parseApiError', () => {
  it('maps reservation_overlap 409 to a friendly Polish message', () => {
    const error = createAxiosError(409, {
      status: 409,
      title: 'Conflict',
      detail: 'Charger is already reserved',
      errorCode: 'reservation_overlap',
    });

    const parsed = parseApiError(error);

    expect(parsed.status).toBe(409);
    expect(parsed.errorCode).toBe('reservation_overlap');
    expect(parsed.message).toContain('ładowarka jest już zajęta');
    expect(parsed.fieldErrors).toEqual([]);
  });

  it('extracts field errors from validation_failed 400 response', () => {
    const error = createAxiosError(400, {
      status: 400,
      title: 'One or more validation errors occurred.',
      errorCode: 'validation_failed',
      errors: {
        StartUtc: ['Reservation start time cannot be in the past.'],
        DurationHours: ['DurationHours must be between 1 and 6 full hours.'],
      },
    });

    const parsed = parseApiError(error);

    expect(parsed.status).toBe(400);
    expect(parsed.errorCode).toBe('validation_failed');
    expect(parsed.fieldErrors).toHaveLength(2);
    expect(parsed.fieldErrors[0]).toContain('in the past');
  });

  it('maps energy_mix_unavailable 503 cleanly', () => {
    const error = createAxiosError(503, {
      status: 503,
      errorCode: 'energy_mix_unavailable',
    });

    const parsed = parseApiError(error);

    expect(parsed.status).toBe(503);
    expect(parsed.message).toContain('chwilowo niedostępne');
  });

  it('handles network error when response is missing', () => {
    const error = new AxiosError('Network Error', 'ERR_NETWORK');

    const parsed = parseApiError(error);

    expect(parsed.status).toBeUndefined();
    expect(parsed.message).toContain('połączyć z serwerem API');
  });
});

