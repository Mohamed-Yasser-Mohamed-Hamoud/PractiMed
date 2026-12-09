import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable, of } from 'rxjs';
import { environment } from '../../../environments/environment';

/**
 * The antiforgery token every write sends as X-CSRF-TOKEN. One cache for the whole app, because the
 * token is bound to the signed-in identity: it has to be dropped whenever the session changes.
 */
@Injectable({ providedIn: 'root' })
export class CsrfService {
  private readonly http = inject(HttpClient);
  private token: string | null = null;

  get(): Observable<string> {
    if (this.token) {
      return of(this.token);
    }

    return this.http
      .get<{ token: string }>(`${environment.apiBaseUrl}/auth/csrf`, { withCredentials: true })
      .pipe(
        map((response) => {
          this.token = response.token;
          return response.token;
        })
      );
  }

  invalidate(): void {
    this.token = null;
  }
}
