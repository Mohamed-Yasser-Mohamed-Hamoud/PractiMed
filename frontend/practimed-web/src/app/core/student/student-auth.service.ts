import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CsrfService } from '../csrf/csrf.service';
import { SessionService } from '../session/session.service';
import { PendingAccount, RegisterStudent, StudentMe } from './student.models';

/**
 * Session state for the student pages. The session itself is the same httpOnly cookie the portal
 * uses; this service only mirrors who is signed in so the pages can render without a round trip.
 */
@Injectable({ providedIn: 'root' })
export class StudentAuthService {
  private readonly http = inject(HttpClient);
  private readonly csrf = inject(CsrfService);
  private readonly session = inject(SessionService);
  private readonly base = `${environment.apiBaseUrl}/student/auth`;

  readonly me = signal<StudentMe | null>(null);
  readonly signedIn = computed(() => this.me() !== null);

  /**
   * Creates the account without signing anyone in: the server mails a code to that address, and the
   * account stays closed until the code is entered on the verify page.
   */
  register(body: RegisterStudent): Observable<PendingAccount> {
    return this.http.post<PendingAccount>(`${this.base}/register`, body, { withCredentials: true });
  }

  /** Enters the code from the email; on success the server sets the session cookie. */
  verifyCode(email: string, code: string): Observable<StudentMe> {
    return this.http
      .post<StudentMe>(`${this.base}/verify-code`, { email, code }, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  /** Asks for a fresh code on the same address. */
  resendCode(email: string): Observable<{ sent: boolean }> {
    return this.http.post<{ sent: boolean }>(`${this.base}/resend-code`, { email }, { withCredentials: true });
  }

  login(email: string, password: string): Observable<StudentMe> {
    return this.http
      .post<StudentMe>(`${this.base}/login`, { email, password }, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  googleSignIn(idToken: string): Observable<StudentMe> {
    return this.http
      .post<StudentMe>(`${this.base}/google`, { idToken }, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http
      .post<void>(`${this.base}/change-password`, { currentPassword, newPassword }, { withCredentials: true })
      .pipe(tap(() => this.csrf.invalidate()));
  }

  /** Saves the fields the student owns; the email is the sign-in identity and is not sent. */
  updateProfile(payload: {
    fullName: string;
    phoneNumber: string;
    university: string;
    academicYear: number;
  }): Observable<StudentMe> {
    return this.http
      .put<StudentMe>(`${this.base}/profile`, payload, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  logout(): Observable<void> {
    return this.http
      .post<void>(`${this.base}/logout`, {}, { withCredentials: true })
      .pipe(
        tap(() => {
          this.me.set(null);
          this.session.clear();
          this.csrf.invalidate();
        })
      );
  }

  /**
   * Closes the account for good. The server deletes the row, so the email is free to register again
   * with either role; nothing is soft-deleted here.
   */
  deleteAccount(payload: { confirmText: string; currentPassword?: string; code?: string }): Observable<void> {
    return this.http
      .post<void>(`${this.base}/delete-account`, payload, { withCredentials: true })
      .pipe(tap(() => this.clear()));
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
  ): Observable<StudentMe> {
    return this.http
      .post<StudentMe>(
        `${this.base}/reset-password`,
        { email, code, newPassword, confirmPassword },
        { withCredentials: true }
      )
      .pipe(tap((me) => this.accept(me)));
  }

  loadMe(): Observable<StudentMe> {
    return this.http
      .get<StudentMe>(`${this.base}/me`, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
  }

  clear(): void {
    this.me.set(null);
    this.session.clear();
    this.csrf.invalidate();
  }

  private accept(me: StudentMe): void {
    this.me.set(me);
    this.session.set({ userId: me.userId, fullName: me.fullName, role: 'Student', facilityName: null });
    // The antiforgery token is bound to the identity that asked for it.
    this.csrf.invalidate();
  }
}
