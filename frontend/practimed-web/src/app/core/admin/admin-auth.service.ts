import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AdminMe } from './admin.models';

/** Session state for the admin panel: the cookie is httpOnly, so only the identity is kept here. */
@Injectable({ providedIn: 'root' })
export class AdminAuthService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/admin/auth`;

  readonly me = signal<AdminMe | null>(null);
  readonly signedIn = computed(() => this.me() !== null);
  readonly isSuperAdmin = computed(() => this.me()?.isSuperAdmin === true);
  private csrfToken: string | null = null;

  can(permission: string): boolean {
    const me = this.me();
    return me !== null && (me.isSuperAdmin || me.permissions.includes(permission));
  }

  getCsrfToken(): Observable<{ token: string }> {
    return this.http
      .get<{ token: string }>(`${this.base}/csrf`, { withCredentials: true })
      .pipe(tap((response) => (this.csrfToken = response.token)));
  }

  ensureCsrfToken(): Observable<{ token: string }> {
    if (this.csrfToken) {
      return new Observable<{ token: string }>((subscriber) => {
        subscriber.next({ token: this.csrfToken! });
        subscriber.complete();
      });
    }

    return this.getCsrfToken();
  }

  invalidateCsrf(): void {
    this.csrfToken = null;
  }

  login(email: string, password: string): Observable<AdminMe> {
    return this.http
      .post<AdminMe>(`${this.base}/login`, { email, password }, { withCredentials: true })
      .pipe(tap((me) => {
        this.me.set(me);
        this.invalidateCsrf();
      }));
  }

  logout(): Observable<void> {
    return this.http
      .post<void>(`${this.base}/logout`, {}, { withCredentials: true })
      .pipe(tap(() => {
        this.me.set(null);
        this.invalidateCsrf();
      }));
  }

  loadMe(): Observable<AdminMe> {
    return this.http
      .get<AdminMe>(`${this.base}/me`, { withCredentials: true })
      .pipe(tap((me) => this.me.set(me)));
  }

  clear(): void {
    this.me.set(null);
    this.invalidateCsrf();
  }
}
