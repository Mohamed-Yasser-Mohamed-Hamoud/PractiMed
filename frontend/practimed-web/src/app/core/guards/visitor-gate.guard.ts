import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { StudentAuthService } from '../student/student-auth.service';
import { ProviderAuthService } from '../provider/provider-auth.service';
import { AdminAuthService } from '../admin/admin-auth.service';

/**
 * The catalogue, facility profiles, articles and equipment pages are for members.
 * A visitor (nobody signed in) is sent to the student sign-in page and brought back
 * to the page they asked for. A signed-in provider or student passes straight through.
 */
export const visitorGateGuard: CanActivateFn = (_route, state) => {
  const student = inject(StudentAuthService);
  const provider = inject(ProviderAuthService);
  const admin = inject(AdminAuthService);
  const router = inject(Router);

  const toLogin = () => router.createUrlTree(['/student/login'], { queryParams: { returnUrl: state.url } });

  if (student.signedIn() || provider.signedIn() || admin.signedIn()) {
    return true;
  }

  return student.loadMe().pipe(
    map(() => true),
    catchError(() =>
      provider.loadMe().pipe(
        map(() => true),
        catchError(() => admin.loadMe().pipe(map(() => true), catchError(() => of(toLogin()))))
      )
    )
  );
};
