import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AdminAuthService } from '../admin/admin-auth.service';
import { CsrfService } from '../csrf/csrf.service';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

/**
 * Adds the antiforgery header the API requires on every write. The admin panel, the provider portal
 * and the student and comment pages are separate sessions with separate tokens, so the token comes
 * from the service that owns that family of endpoints. A rejected token is dropped so the next
 * attempt fetches a fresh one instead of replaying a stale header.
 */
export const csrfInterceptor: HttpInterceptorFn = (request, next) => {
  if (SAFE_METHODS.has(request.method)) {
    return next(request);
  }

  const adminAuth = inject(AdminAuthService);
  const csrf = inject(CsrfService);

  if (request.url.includes('/api/admin')) {
    return adminAuth.ensureCsrfToken().pipe(
      switchMap(({ token }) => next(request.clone({ setHeaders: { 'X-CSRF-TOKEN': token } }))),
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 400) {
          adminAuth.invalidateCsrf();
        }
        return throwError(() => error);
      })
    );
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
