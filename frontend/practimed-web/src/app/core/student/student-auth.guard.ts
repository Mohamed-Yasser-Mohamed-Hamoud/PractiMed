import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { StudentAuthService } from './student-auth.service';

/** Sends a visitor to the student sign-in page unless the API confirms a student session. */
export const studentAuthGuard: CanActivateFn = (_route, state) => {
  const auth = inject(StudentAuthService);
  const router = inject(Router);

  if (auth.signedIn()) {
    return true;
  }

  return auth.loadMe().pipe(
    map(() => true),
    catchError(() => of(router.createUrlTree(['/student/login'], { queryParams: { returnUrl: state.url } })))
  );
};

/** Keeps a signed-in student out of the sign-in and registration screens. */
export const studentGuestGuard: CanActivateFn = () => {
  const auth = inject(StudentAuthService);
  const router = inject(Router);
  if (auth.signedIn()) {
    return router.createUrlTree(['/']);
  }

  // A page load can reach here with a live session cookie but a cold signal, for example straight
  // after the Google redirect. Ask the API once and leave the sign-in page instead of showing it.
  // He is already signed in, so he goes to the home page, the same place signing in would take him.
  return auth.loadMe().pipe(
    map(() => router.createUrlTree(['/'])),
    catchError(() => of(true))
  );
};
