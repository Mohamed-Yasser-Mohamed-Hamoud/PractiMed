import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminAuditEntry, Paged } from '../../core/admin/admin.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** The admin audit log: who did what, to which record, and when. */
@Component({
  selector: 'app-admin-audit',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">سجل العمليات</h1>
    </div>

    <form class="pm-card pm-card--pad pm-admin-filters" [formGroup]="form" (ngSubmit)="load(1)">
      <label class="pm-field">
        <span>نوع العملية</span>
        <select formControlName="action">
          <option value="All">الكل</option>
          <option value="provider.approved">اعتماد منشأة</option>
          <option value="provider.rejected">رفض منشأة</option>
          <option value="provider.suspended">إيقاف منشأة</option>
          <option value="provider.reactivated">إعادة تفعيل منشأة</option>
          <option value="plan.changed">تغيير باقة</option>
          <option value="article.published">نشر مقال</option>
          <option value="article.rejected">رفض مقال</option>
          <option value="admin.created">إنشاء حساب إداري</option>
          <option value="admin.permissions">تعديل صلاحيات</option>
          <option value="admin.status">تعطيل أو تفعيل حساب</option>
        </select>
      </label>
      <button type="submit" class="pm-btn pm-btn--primary">تطبيق</button>
    </form>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }

    @if (result(); as page) {
      @if (page.totalCount === 0) {
        <div class="pm-card pm-card--pad pm-mt-sm"><p class="pm-text-muted">لا توجد عمليات مسجلة.</p></div>
      } @else {
        <div class="pm-table-wrap">
          <table class="pm-table">
            <thead><tr><th>الوقت</th><th>المستخدم</th><th>العملية</th><th>التفاصيل</th></tr></thead>
            <tbody>
              @for (row of page.items; track row.id) {
                <tr>
                  <td data-label="الوقت" class="tabular-nums">{{ fmt(row.createdAt) }}</td>
                  <td data-label="المستخدم">
                    <span dir="ltr">{{ row.actorEmail }}</span>
                    <span class="pm-table__sub">{{ row.actorRole }}</span>
                  </td>
                  <td data-label="العملية">{{ label(row.action) }}</td>
                  <td data-label="التفاصيل">
                    {{ row.details || '—' }}
                    @if (row.targetType) {
                      <span class="pm-table__sub">{{ row.targetType }} #{{ row.targetId }}</span>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        @if (page.totalPages > 1) {
          <div class="pm-admin-pager">
            <button type="button" class="pm-btn pm-btn--outline" [disabled]="page.page <= 1" (click)="load(page.page - 1)">السابق</button>
            <span class="tabular-nums">{{ page.page }} / {{ page.totalPages }}</span>
            <button type="button" class="pm-btn pm-btn--outline" [disabled]="page.page >= page.totalPages" (click)="load(page.page + 1)">التالي</button>
          </div>
        }
      }
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class AdminAuditComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);

  readonly result = signal<Paged<AdminAuditEntry> | null>(null);
  readonly error = signal<string | null>(null);
  readonly form = this.fb.group({ action: ['All'] });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.api.audit({ action: this.form.value.action ?? 'All', page }).subscribe({
      next: (value) => this.result.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  label(action: string): string {
    const labels: Record<string, string> = {
      'provider.approved': 'اعتماد منشأة',
      'provider.rejected': 'رفض منشأة',
      'provider.suspended': 'إيقاف منشأة',
      'provider.reactivated': 'إعادة تفعيل منشأة',
      'plan.changed': 'تغيير باقة',
      'article.published': 'نشر مقال',
      'article.rejected': 'رفض مقال',
      'admin.created': 'إنشاء حساب إداري',
      'admin.permissions': 'تعديل صلاحيات',
      'admin.status': 'تعطيل أو تفعيل حساب',
      'admin.bootstrapped': 'تهيئة المدير الأعلى'
    };
    return labels[action] ?? action;
  }

  fmt(value: string): string {
    return new Date(value).toLocaleString(uiDateLocale(), { dateStyle: 'short', timeStyle: 'short' });
  }
}
