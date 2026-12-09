import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface SessionUser {
  userId: number;
  fullName: string;
  role: string;
  facilityName: string | null;
}

interface SessionMe {
  signedIn: boolean;
  user: SessionUser | null;
}

/**
 * Who is signed in, whichever account type it is. The public pages ask this so a comment form only
 * appears for a signed-in visitor, and both portals use it to know the account they are showing.
 */
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/auth`;

  readonly user = signal<SessionUser | null>(null);
  readonly loaded = signal(false);
  readonly signedIn = computed(() => this.user() !== null);
  readonly isStudent = computed(() => this.user()?.role === 'Student');
  readonly isProvider = computed(() => this.user()?.role === 'Provider');

  load(): Observable<SessionUser | null> {
    return this.http.get<SessionMe>(`${this.base}/me`, { withCredentials: true }).pipe(
      map((response) => (response.signedIn ? response.user : null)),
      tap((user) => {
        this.user.set(user);
        this.loaded.set(true);
      }),
      catchError(() => {
        this.user.set(null);
        this.loaded.set(true);
        return of(null);
      })
    );
  }

  set(user: SessionUser | null): void {
    this.user.set(user);
    this.loaded.set(true);
  }

  clear(): void {
    this.user.set(null);
  }
}
