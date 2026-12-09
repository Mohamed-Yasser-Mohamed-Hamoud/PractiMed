import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { ProviderAuthService } from './provider-auth.service';

/** Sends a visitor to the portal sign-in page unless the API confirms a provider session. */
export const providerAuthGuard: CanActivateFn = (_route, state) => {
  const auth = inject(ProviderAuthService);
  const router = inject(Router);

  if (auth.signedIn()) {
    return true;
  }

  return auth.loadMe().pipe(
    map(() => true),
    catchError(() => of(router.createUrlTree(['/provider/login'], { queryParams: { returnUrl: state.url } })))
  );
};

/** Keeps a signed-in provider out of the sign-in and registration screens. */
export const providerGuestGuard: CanActivateFn = () => {
  const auth = inject(ProviderAuthService);
  const router = inject(Router);
  if (auth.signedIn()) {
    return router.createUrlTree(['/provider']);
  }

  return auth.loadMe().pipe(
    map(() => router.createUrlTree(['/provider'])),
    catchError(() => of(true))
  );
};
