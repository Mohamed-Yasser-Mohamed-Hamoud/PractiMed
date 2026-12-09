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
  return auth.signedIn() ? router.createUrlTree(['/student']) : true;
};
