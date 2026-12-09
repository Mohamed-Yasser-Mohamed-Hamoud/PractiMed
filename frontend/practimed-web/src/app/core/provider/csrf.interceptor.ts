import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { CsrfService } from '../csrf/csrf.service';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

/**
 * Paths that require the antiforgery header on a write. The provider portal, the student pages and
 * the comment endpoints all sit behind the same cookie session, so they all use the same token.
 */
const PROTECTED_PATHS = ['/api/provider', '/api/student', '/api/reviews'];

/**
 * Adds the antiforgery header the API requires on every write, fetching a token first when the
 * client does not have one. A rejected token is dropped so the next attempt fetches a fresh one
 * instead of replaying a stale header.
 */
export const csrfInterceptor: HttpInterceptorFn = (request, next) => {
  const csrf = inject(CsrfService);
  const needsCsrf =
    !SAFE_METHODS.has(request.method) && PROTECTED_PATHS.some((path) => request.url.includes(path));

  if (!needsCsrf) {
    return next(request);
  }

  return csrf.get().pipe(
    switchMap((token) => next(request.clone({ setHeaders: { 'X-CSRF-TOKEN': token } }))),
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 400) {
        csrf.invalidate();
      }
      return throwError(() => error);
    })
  );
};
