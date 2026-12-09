import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { ProviderAuthService } from './provider-auth.service';
import { AdminAuthService } from '../admin/admin-auth.service';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

/**
 * Adds the antiforgery header the API requires on every write, fetching a token first when the
 * client does not have one. The portal and the admin panel are separate sessions with separate
 * tokens, so each family of endpoints takes its token from its own service. A rejected token is
 * dropped so the next attempt fetches a fresh one instead of replaying a stale header.
 */
export const csrfInterceptor: HttpInterceptorFn = (request, next) => {
  const providerAuth = inject(ProviderAuthService);
  const adminAuth = inject(AdminAuthService);

  if (SAFE_METHODS.has(request.method)) {
    return next(request);
  }

  const isAdmin = request.url.includes('/api/admin');
  const isProvider = request.url.includes('/api/provider');

  if (!isAdmin && !isProvider) {
    return next(request);
  }

  const auth = isAdmin ? adminAuth : providerAuth;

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
