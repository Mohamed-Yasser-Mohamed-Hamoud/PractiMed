import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { ProviderAuthService } from './provider-auth.service';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

/**
 * Adds the antiforgery header the API requires on every provider write, fetching a token first when
 * the client does not have one. A rejected token is dropped so the next attempt fetches a fresh one
 * instead of replaying a stale header.
 */
export const csrfInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(ProviderAuthService);
  const needsCsrf = request.url.includes('/api/provider') && !SAFE_METHODS.has(request.method);

  if (!needsCsrf) {
    return next(request);
  }

  return auth.ensureCsrfToken().pipe(
    switchMap(({ token }) => next(request.clone({ setHeaders: { 'X-CSRF-TOKEN': token } }))),
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 400) {
        auth.invalidateCsrf();
      }
      return throwError(() => error);
    })
  );
};
