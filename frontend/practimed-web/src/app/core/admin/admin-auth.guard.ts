import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AdminAuthService } from './admin-auth.service';
import { defaultAdminRoute } from './admin-capabilities';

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
  if (auth.signedIn()) {
    return router.createUrlTree(['/admin']);
  }

  return auth.loadMe().pipe(
    map(() => router.createUrlTree(['/admin'])),
    catchError(() => of(true))
  );
};

/**
 * Sends an admin to the dashboard when the section needs a permission they do not hold, so a
 * screen they cannot use never renders. The API refuses the same calls; this keeps the UI honest.
 */
export const adminPermissionGuard = (...permissions: string[]): CanActivateFn => (_route, state) => {
  const auth = inject(AdminAuthService);
  const router = inject(Router);
  const decide = () => {
    if (permissions.some((p) => auth.can(p))) {
      return true;
    }

    const target = defaultAdminRoute(auth.me());
    return router.createUrlTree([target === state.url ? '/admin/no-access' : target]);
  };

  if (auth.signedIn()) {
    return decide();
  }

  return auth.loadMe().pipe(
    map(decide),
    catchError(() => of(router.createUrlTree(['/admin/login'])))
  );
};

/** Team management is Super Admin only, at the API and on the screen. */
export const adminSuperAdminGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AdminAuthService);
  const router = inject(Router);
  const decide = () => {
    if (auth.isSuperAdmin()) {
      return true;
    }

    const target = defaultAdminRoute(auth.me());
    return router.createUrlTree([target === state.url ? '/admin/no-access' : target]);
  };

  if (auth.signedIn()) {
    return decide();
  }

  return auth.loadMe().pipe(
    map(decide),
    catchError(() => of(router.createUrlTree(['/admin/login'])))
  );
};
