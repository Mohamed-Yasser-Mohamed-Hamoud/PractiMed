import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CsrfService } from '../csrf/csrf.service';
import { SessionService } from '../session/session.service';
import { ProviderMe, RegisterProvider } from './provider.models';

/**
 * Session state for the provider portal. The session itself is an httpOnly cookie the API sets, so
 * nothing here stores a token; the antiforgery token is fetched separately because it is bound to the
 * signed-in identity and has to be re-fetched after register, login and logout.
 */
@Injectable({ providedIn: 'root' })
export class ProviderAuthService {
  private readonly http = inject(HttpClient);
  private readonly csrf = inject(CsrfService);
  private readonly session = inject(SessionService);
  private readonly base = `${environment.apiBaseUrl}/provider/auth`;

  readonly me = signal<ProviderMe | null>(null);
  readonly signedIn = computed(() => this.me() !== null);

  /** One session cookie is shared by the three doors, so the last door to confirm owns the header. */
  private accept(me: ProviderMe): void {
    this.me.set(me);
    this.session.set({
      userId: me.id,
      fullName: me.fullName,
      role: 'Provider',
      facilityName: me.facility?.nameAr ?? null
    });
    this.csrf.invalidate();
  }

  register(body: RegisterProvider): Observable<ProviderMe> {
    return this.http
      .post<ProviderMe>(`${this.base}/register`, body, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  googleSignIn(idToken: string): Observable<ProviderMe> {
    return this.http
      .post<ProviderMe>(`${this.base}/google`, { idToken }, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  login(email: string, password: string): Observable<ProviderMe> {
    return this.http
      .post<ProviderMe>(`${this.base}/login`, { email, password }, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http
      .post<void>(`${this.base}/change-password`, { currentPassword, newPassword }, { withCredentials: true })
      .pipe(tap(() => this.csrf.invalidate()));
  }

  logout(): Observable<void> {
    return this.http
      .post<void>(`${this.base}/logout`, {}, { withCredentials: true })
      .pipe(tap(() => {
        this.me.set(null);
        this.session.clear();
        this.csrf.invalidate();
      }));
  }

  /**
   * Closes the account and the facility for good. The server deletes the rows, so the email is free
   * to register again with either role; nothing is soft-deleted here.
   */
  deleteAccount(password: string, confirmText: string): Observable<void> {
    return this.http
      .post<void>(`${this.base}/delete-account`, { password, confirmText }, { withCredentials: true })
      .pipe(tap(() => {
        this.me.set(null);
        this.session.clear();
        this.csrf.invalidate();
      }));
  }

  loadMe(): Observable<ProviderMe> {
    return this.http
      .get<ProviderMe>(`${this.base}/me`, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  clear(): void {
    this.me.set(null);
    this.csrf.invalidate();
  }
}
