import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CsrfService } from '../csrf/csrf.service';
import { SessionService } from '../session/session.service';
import { PendingAccount, ProviderMe, RegisterProvider } from './provider.models';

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

  /**
   * Creates the facility account without signing anyone in: the server mails a code to that address,
   * and the account stays closed until the code is entered on the verify page.
   */
  register(body: RegisterProvider): Observable<PendingAccount> {
    return this.http.post<PendingAccount>(`${this.base}/register`, body, { withCredentials: true });
  }

  /** Enters the code from the email; on success the server sets the session cookie. */
  verifyCode(email: string, code: string): Observable<ProviderMe> {
    return this.http
      .post<ProviderMe>(`${this.base}/verify-code`, { email, code }, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  /** Asks for a fresh code on the same address. */
  resendCode(email: string): Observable<{ sent: boolean }> {
    return this.http.post<{ sent: boolean }>(`${this.base}/resend-code`, { email }, { withCredentials: true });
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
  deleteAccount(payload: { confirmText: string; currentPassword?: string; code?: string }): Observable<void> {
    return this.http
      .post<void>(`${this.base}/delete-account`, payload, { withCredentials: true })
      .pipe(tap(() => {
        this.me.set(null);
        this.session.clear();
        this.csrf.invalidate();
      }));
  }

  /** Sends the code that confirms a deletion, for an account with no password to type. */
  deleteCode(): Observable<{ sent: boolean; message?: string }> {
    return this.http.post<{ sent: boolean; message?: string }>(
      `${this.base}/delete-code`,
      {},
      { withCredentials: true }
    );
  }

  /** Forgotten password: ask for a code on that address. */
  forgotPassword(email: string): Observable<{ sent: boolean; googleOnly?: boolean; message?: string }> {
    return this.http.post<{ sent: boolean; googleOnly?: boolean; message?: string }>(
      `${this.base}/forgot-password`,
      { email },
      { withCredentials: true }
    );
  }

  /** Forgotten password: the code sets a new one and signs the person in. */
  resetPassword(
    email: string,
    code: string,
    newPassword: string,
    confirmPassword: string
  ): Observable<ProviderMe> {
    return this.http
      .post<ProviderMe>(
        `${this.base}/reset-password`,
        { email, code, newPassword, confirmPassword },
        { withCredentials: true }
      )
      .pipe(tap((me) => this.accept(me)));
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
