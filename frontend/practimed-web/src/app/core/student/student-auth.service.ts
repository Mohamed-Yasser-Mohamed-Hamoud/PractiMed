import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CsrfService } from '../csrf/csrf.service';
import { SessionService } from '../session/session.service';
import { RegisterStudent, StudentMe } from './student.models';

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

  register(body: RegisterStudent): Observable<StudentMe> {
    return this.http
      .post<StudentMe>(`${this.base}/register`, body, { withCredentials: true })
      .pipe(tap((me) => this.accept(me)));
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
  deleteAccount(password: string, confirmText: string): Observable<void> {
    return this.http
      .post<void>(`${this.base}/delete-account`, { password, confirmText }, { withCredentials: true })
      .pipe(tap(() => this.clear()));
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
