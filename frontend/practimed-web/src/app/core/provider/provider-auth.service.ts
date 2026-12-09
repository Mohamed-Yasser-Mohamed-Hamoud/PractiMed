import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ProviderMe, RegisterProvider } from './provider.models';

/**
 * Session state for the provider portal. The session itself is an httpOnly cookie the API sets, so
 * nothing here stores a token; the antiforgery token is fetched separately because it is bound to the
 * signed-in identity and has to be re-fetched after register, login and logout.
 */
@Injectable({ providedIn: 'root' })
export class ProviderAuthService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/provider/auth`;

  readonly me = signal<ProviderMe | null>(null);
  readonly signedIn = computed(() => this.me() !== null);
  private csrfToken: string | null = null;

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

  currentCsrfToken(): string | null {
    return this.csrfToken;
  }

  invalidateCsrf(): void {
    this.csrfToken = null;
  }

  register(body: RegisterProvider): Observable<ProviderMe> {
    return this.http
      .post<ProviderMe>(`${this.base}/register`, body, { withCredentials: true })
      .pipe(tap((me) => {
        this.me.set(me);
        this.invalidateCsrf();
      }));
  }

  login(email: string, password: string): Observable<ProviderMe> {
    return this.http
      .post<ProviderMe>(`${this.base}/login`, { email, password }, { withCredentials: true })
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

  loadMe(): Observable<ProviderMe> {
    return this.http
      .get<ProviderMe>(`${this.base}/me`, { withCredentials: true })
      .pipe(tap((me) => this.me.set(me)));
  }

  clear(): void {
    this.me.set(null);
    this.invalidateCsrf();
  }
}
