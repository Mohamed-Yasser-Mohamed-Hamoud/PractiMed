import { HttpErrorResponse } from '@angular/common/http';
import { describeHttpError } from './http-error';

describe('describeHttpError', () => {
  const from = (status: number) => new HttpErrorResponse({ status });

  it('reports an offline connection for status 0', () => {
    const failure = describeHttpError(from(0));
    expect(failure.kind).toBe('offline');
    expect(failure.title).toContain('الاتصال');
  });

  it('reports a missing item for 404', () => {
    expect(describeHttpError(from(404)).kind).toBe('not-found');
  });

  it('reports a bad request for 400 and 422', () => {
    expect(describeHttpError(from(400)).kind).toBe('bad-request');
    expect(describeHttpError(from(422)).kind).toBe('bad-request');
  });

  it('reports a temporary outage for 5xx', () => {
    const failure = describeHttpError(from(503));
    expect(failure.kind).toBe('server');
    expect(failure.message).toContain('أعد المحاولة');
  });

  it('falls back to a generic message for unknown failures', () => {
    expect(describeHttpError(new Error('boom')).kind).toBe('unknown');
  });

  it('never exposes developer instructions to the visitor', () => {
    for (const status of [0, 400, 404, 429, 500, 503]) {
      const failure = describeHttpError(from(status));
      expect(failure.message).not.toContain('واجهة البرمجة');
      expect(failure.message.toLowerCase()).not.toContain('api');
    }
  });
});
