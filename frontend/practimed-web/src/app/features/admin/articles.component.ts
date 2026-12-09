import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminArticleRow, Paged } from '../../core/admin/admin.models';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** Article moderation: read the submission, then publish it or reject it with a reason. */
@Component({
  selector: 'app-admin-articles',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">المقالات والمراجعة</h1>
      <span class="pm-badge pm-badge--neutral">النشر بعد المراجعة فقط</span>
    </div>

    <form class="pm-card pm-card--pad pm-admin-filters" [formGroup]="filter" (ngSubmit)="load(1)">
      <label class="pm-field">
        <span>الحالة</span>
        <select formControlName="status">
          <option value="PendingReview">قيد المراجعة</option>
          <option value="Published">منشورة</option>
          <option value="Draft">مسودات</option>
          <option value="Rejected">مرفوضة</option>
          <option value="All">الكل</option>
        </select>
      </label>
      <button type="submit" class="pm-btn pm-btn--primary">تطبيق</button>
    </form>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert">{{ notice() }}</p> }

    @if (result(); as page) {
      @if (page.totalCount === 0) {
        <div class="pm-card pm-card--pad pm-mt-sm"><p class="pm-text-muted">لا توجد مقالات في هذه الحالة.</p></div>
      } @else {
        <div class="pm-admin-cards pm-mt-sm">
          @for (row of page.items; track row.id) {
            <article class="pm-card pm-card--pad">
              <div class="pm-admin-card-head">
                <h2 class="pm-card__title">{{ row.titleAr }}</h2>
                <span class="pm-badge" [class.pm-badge--pending]="row.status !== 'Published'">{{ statusLabel(row.status) }}</span>
              </div>
              <p class="pm-text-muted">{{ row.facilityNameAr }} · {{ fmt(row.updatedAt) }}</p>
              <p class="pm-text-muted">{{ row.summaryAr }}</p>
              @if (row.rejectionReason) {
                <p class="pm-alert pm-alert--error">سبب الرفض: {{ row.rejectionReason }}</p>
              }

              @if (row.status === 'PendingReview') {
                @if (auth.can('articles.review')) {
                  <form [formGroup]="review" class="pm-admin-form">
                    <label class="pm-field pm-field--full">
                      <span>سبب الرفض (مطلوب عند الرفض فقط)</span>
                      <input type="text" formControlName="reason" maxlength="400" />
                    </label>
                  </form>
                  <div class="pm-actions">
                    <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy() === row.id" (click)="decide(row, 'Publish')">نشر</button>
                    <button type="button" class="pm-btn pm-btn--danger" [disabled]="busy() === row.id" (click)="decide(row, 'Reject')">رفض</button>
                  </div>
                } @else {
                  <p class="pm-text-muted">تحتاج صلاحية مراجعة المقالات.</p>
                }
              }
            </article>
          }
        </div>
      }
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class AdminArticlesComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);
  readonly auth = inject(AdminAuthService);

  readonly result = signal<Paged<AdminArticleRow> | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal<number | null>(null);

  readonly filter = this.fb.group({ status: ['PendingReview'] });
  readonly review = this.fb.group({ reason: [''] });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.api.articles({ status: this.filter.value.status ?? 'PendingReview', page, pageSize: 20 }).subscribe({
      next: (value) => this.result.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  decide(row: AdminArticleRow, decision: 'Publish' | 'Reject'): void {
    const reason = this.review.value.reason?.trim() ?? '';
    if (decision === 'Reject' && reason.length === 0) {
      this.error.set('سبب الرفض مطلوب حتى يعرف مقدم الخدمة ما يجب تعديله.');
      return;
    }

    this.busy.set(row.id);
    this.error.set(null);
    this.api.review(row.id, decision, decision === 'Reject' ? reason : null).subscribe({
      next: () => {
        this.busy.set(null);
        this.notice.set(decision === 'Publish' ? 'تم نشر المقال.' : 'تم رفض المقال وإبلاغ مقدم الخدمة بالسبب.');
        this.review.reset();
        this.load(1);
      },
      error: (err: unknown) => {
        this.busy.set(null);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  statusLabel(status: string): string {
    const labels: Record<string, string> = {
      Draft: 'مسودة',
      PendingReview: 'قيد المراجعة',
      Published: 'منشور',
      Rejected: 'مرفوض'
    };
    return labels[status] ?? status;
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
