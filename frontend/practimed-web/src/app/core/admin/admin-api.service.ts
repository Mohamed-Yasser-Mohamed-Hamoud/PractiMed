import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AdminArticleRow,
  AdminAuditEntry,
  AdminDashboard,
  AdminNotifications,
  AdminPaymentSettings,
  AdminPayments,
  AdminProviderDetail,
  AdminProviderRow,
  AdminStudentRow,
  AdminTeamMember,
  Paged
} from './admin.models';

/** Every call under /api/admin except authentication. The API checks the permission on each one. */
@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/admin`;

  private params(values: Record<string, string | number | null | undefined>): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(values)) {
      if (value !== null && value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return params;
  }

  notifications(): Observable<AdminNotifications> {
    return this.http.get<AdminNotifications>(`${this.base}/notifications`, { withCredentials: true });
  }

  dashboard(): Observable<AdminDashboard> {
    return this.http.get<AdminDashboard>(`${this.base}/dashboard`, { withCredentials: true });
  }

  providers(filters: { q?: string; status?: string; plan?: string; page?: number; pageSize?: number }): Observable<Paged<AdminProviderRow>> {
    return this.http.get<Paged<AdminProviderRow>>(`${this.base}/providers`, {
      params: this.params(filters),
      withCredentials: true
    });
  }

  provider(id: number): Observable<AdminProviderDetail> {
    return this.http.get<AdminProviderDetail>(`${this.base}/providers/${id}`, { withCredentials: true });
  }

  decide(id: number, decision: 'Approved' | 'Rejected', note: string | null): Observable<AdminProviderDetail> {
    return this.http.post<AdminProviderDetail>(`${this.base}/providers/${id}/approval`, { decision, note }, { withCredentials: true });
  }

  /** Removes the account behind a facility, the same way the provider can do it himself. */
  deleteProvider(id: number): Observable<void> {
    return this.http.post<void>(`${this.base}/providers/${id}/deletion`, {}, { withCredentials: true });
  }

  suspend(id: number, suspend: boolean, note: string | null): Observable<AdminProviderDetail> {
    return this.http.post<AdminProviderDetail>(`${this.base}/providers/${id}/suspension`, { suspend, note }, { withCredentials: true });
  }

  changePlan(id: number, body: { plan: string; startsAt: string | null; expiresAt: string | null; note: string | null }): Observable<AdminProviderDetail> {
    return this.http.post<AdminProviderDetail>(`${this.base}/providers/${id}/plan`, body, { withCredentials: true });
  }

  articles(filters: { status?: string; page?: number; pageSize?: number }): Observable<Paged<AdminArticleRow>> {
    return this.http.get<Paged<AdminArticleRow>>(`${this.base}/articles`, {
      params: this.params(filters),
      withCredentials: true
    });
  }

  review(id: number, decision: 'Publish' | 'Reject', reason: string | null): Observable<AdminArticleRow> {
    return this.http.post<AdminArticleRow>(`${this.base}/articles/${id}/review`, { decision, reason }, { withCredentials: true });
  }

  students(filters: { q?: string; page?: number }): Observable<Paged<AdminStudentRow>> {
    return this.http.get<Paged<AdminStudentRow>>(`${this.base}/students`, {
      params: this.params(filters),
      withCredentials: true
    });
  }

  /** Deactivates or reactivates a student account. Deactivation keeps the data and stops sign-in. */
  setStudentStatus(userId: number, isActive: boolean): Observable<AdminStudentRow> {
    return this.http.post<AdminStudentRow>(`${this.base}/students/${userId}/status`, { isActive }, { withCredentials: true });
  }

  /** Removes a student account and the rows that point at it, permanently. */
  deleteStudent(userId: number): Observable<void> {
    return this.http.post<void>(`${this.base}/students/${userId}/deletion`, {}, { withCredentials: true });
  }

  payments(status?: 'Pending' | 'Approved' | 'Rejected'): Observable<AdminPayments> {
    return this.http.get<AdminPayments>(`${this.base}/payments`, {
      params: this.params({ status }),
      withCredentials: true
    });
  }

  /** Only an admin session can read a receipt; there is no public URL for one. */
  receiptUrl(id: number): string {
    return `${this.base}/payments/${id}/receipt`;
  }

  approvePayment(id: number, days: number | null): Observable<AdminPayments> {
    return this.http.post<AdminPayments>(`${this.base}/payments/${id}/approve`, { days }, { withCredentials: true });
  }

  rejectPayment(id: number, reason: string): Observable<AdminPayments> {
    return this.http.post<AdminPayments>(`${this.base}/payments/${id}/reject`, { reason }, { withCredentials: true });
  }

  paymentSettings(): Observable<AdminPaymentSettings> {
    return this.http.get<AdminPaymentSettings>(`${this.base}/payment-settings`, { withCredentials: true });
  }

  savePaymentSettings(body: {
    price: number | null;
    walletNumber: string | null;
    walletHolder: string | null;
    durationDays: number | null;
  }): Observable<AdminPaymentSettings> {
    return this.http.put<AdminPaymentSettings>(`${this.base}/payment-settings`, body, { withCredentials: true });
  }

  audit(filters: { action?: string; page?: number }): Observable<Paged<AdminAuditEntry>> {
    return this.http.get<Paged<AdminAuditEntry>>(`${this.base}/audit`, {
      params: this.params(filters),
      withCredentials: true
    });
  }

  team(): Observable<AdminTeamMember[]> {
    return this.http.get<AdminTeamMember[]>(`${this.base}/team`, { withCredentials: true });
  }

  createTeamMember(body: { fullName: string; email: string; password: string; permissions: string[] }): Observable<AdminTeamMember> {
    return this.http.post<AdminTeamMember>(`${this.base}/team`, body, { withCredentials: true });
  }

  setPermissions(id: number, permissions: string[]): Observable<AdminTeamMember> {
    return this.http.put<AdminTeamMember>(`${this.base}/team/${id}/permissions`, { permissions }, { withCredentials: true });
  }

  setAccountStatus(id: number, isActive: boolean): Observable<AdminTeamMember> {
    return this.http.post<AdminTeamMember>(`${this.base}/team/${id}/status`, { isActive }, { withCredentials: true });
  }
}
