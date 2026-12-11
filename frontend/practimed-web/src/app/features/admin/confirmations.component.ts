import { Component, inject, OnInit, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { describeHttpError } from '../../core/http-error';
import { environment } from '../../../environments/environment';
import { uiDateLocale } from '../../core/services/language.service';

/** Accounts whose email code has not been entered yet, kept here for support only. */
interface PendingAccount {
  userId: number;
  fullName: string;
  email: string;
  phoneNumber: string | null;
  role: string;
  createdAt: string;
}

@Component({
  selector: 'app-admin-confirmations',
  standalone: true,
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">تأكيد الحسابات</h1>
    </div>

    <p class="pm-text-muted pm-mt-sm">
      الحساب يُفتح بالكود الذي يُرسل إلى بريد صاحبه عند التسجيل، وليس من هنا. هذه الصفحة للمتابعة
      والدعم فقط: تعرض الحسابات التي لم يُدخل كودها بعد، ويمكنك تأكيد حساب بيدك إن تعذّر عليه
      استلام البريد.
    </p>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert">{{ notice() }}</p> }

    @if (rows() === null) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    } @else if (rows()!.length === 0) {
      <div class="pm-card pm-card--pad pm-mt-sm">
        <p class="pm-text-muted">لا توجد حسابات بانتظار التأكيد الآن.</p>
      </div>
    } @else {
      <div class="pm-table-wrap">
        <table class="pm-table">
          <thead><tr><th>الاسم</th><th>البريد</th><th>الهاتف</th><th>النوع</th><th>تاريخ التسجيل</th><th></th></tr></thead>
          <tbody>
            @for (row of rows()!; track row.userId) {
              <tr>
                <td data-label="الاسم">{{ row.fullName }}</td>
                <td data-label="البريد" dir="ltr">{{ row.email }}</td>
                <td data-label="الهاتف" dir="ltr">{{ row.phoneNumber || '—' }}</td>
                <td data-label="النوع">{{ row.role === 'Student' ? 'طالب' : row.role === 'Provider' ? 'منشأة' : row.role }}</td>
                <td data-label="تاريخ التسجيل" class="tabular-nums">{{ fmt(row.createdAt) }}</td>
                <td data-label="تأكيد">
                  <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy() === row.userId" (click)="confirm(row)">
                    {{ busy() === row.userId ? 'جارٍ التأكيد…' : 'تأكيد الحساب' }}
                  </button>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `
})
export class AdminConfirmationsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly rows = signal<PendingAccount[] | null>(null);
  readonly busy = signal<number | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<PendingAccount[]>(`${environment.apiBaseUrl}/admin/accounts/pending`, { withCredentials: true }).subscribe({
      next: (value) => this.rows.set(value),
      error: (err: unknown) => {
        this.rows.set([]);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  confirm(row: PendingAccount): void {
    this.busy.set(row.userId);
    this.error.set(null);
    this.http.post(`${environment.apiBaseUrl}/admin/accounts/${row.userId}/confirm`, {}, { withCredentials: true }).subscribe({
      next: () => {
        this.busy.set(null);
        this.notice.set(`تم تأكيد حساب ${row.fullName}. يستطيع تسجيل الدخول الآن.`);
        this.load();
      },
      error: (err: unknown) => {
        this.busy.set(null);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
