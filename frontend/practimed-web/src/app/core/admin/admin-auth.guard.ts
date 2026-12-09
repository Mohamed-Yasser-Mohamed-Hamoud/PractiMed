import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AdminAuthService } from './admin-auth.service';

/** Sends a visitor to /admin/login unless the API confirms an admin session. */
export const adminAuthGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AdminAuthService);
  const router = inject(Router);

  if (auth.signedIn()) {
    return true;
  }

  return auth.loadMe().pipe(
    map(() => true),
    catchError(() => of(router.createUrlTree(['/admin/login'], { queryParams: { returnUrl: state.url } })))
  );
};

export const adminGuestGuard: CanActivateFn = () => {
  const auth = inject(AdminAuthService);
  const router = inject(Router);
  return auth.signedIn() ? router.createUrlTree(['/admin']) : true;
};

/**
 * Sends an admin to the dashboard when the section needs a permission they do not hold, so a
 * screen they cannot use never renders. The API refuses the same calls; this keeps the UI honest.
 */
export const adminPermissionGuard = (...permissions: string[]): CanActivateFn => () => {
  const auth = inject(AdminAuthService);
  const router = inject(Router);
  const decide = () => (permissions.some((p) => auth.can(p)) ? true : router.createUrlTree(['/admin']));

  if (auth.signedIn()) {
    return decide();
  }

  return auth.loadMe().pipe(
    map(decide),
    catchError(() => of(router.createUrlTree(['/admin/login'])))
  );
};

/** Team management is Super Admin only, at the API and on the screen. */
export const adminSuperAdminGuard: CanActivateFn = () => {
  const auth = inject(AdminAuthService);
  const router = inject(Router);
  const decide = () => (auth.isSuperAdmin() ? true : router.createUrlTree(['/admin']));

  if (auth.signedIn()) {
    return decide();
  }

  return auth.loadMe().pipe(
    map(decide),
    catchError(() => of(router.createUrlTree(['/admin/login'])))
  );
};
