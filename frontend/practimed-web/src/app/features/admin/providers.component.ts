import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { AdminProviderRow, Paged } from '../../core/admin/admin.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** Every provider, with the filters an admin needs to find one. */
@Component({
  selector: 'app-admin-providers',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">المنشآت</h1>
      <a routerLink="/admin/approvals" class="pm-btn pm-btn--outline">طلبات الاعتماد</a>
    </div>

    <form class="pm-card pm-card--pad pm-admin-filters" [formGroup]="form" (ngSubmit)="load(1)">
      <label class="pm-field">
        <span>بحث</span>
        <input type="search" formControlName="q" placeholder="اسم المنشأة أو بريد المالك" />
      </label>
      <label class="pm-field">
        <span>حالة الاعتماد</span>
        <select formControlName="status">
          <option value="All">الكل</option>
          <option value="Pending">قيد المراجعة</option>
          <option value="Approved">معتمدة</option>
          <option value="Rejected">مرفوضة</option>
        </select>
      </label>
      <label class="pm-field">
        <span>الباقة</span>
        <select formControlName="plan">
          <option value="All">الكل</option>
          <option value="Gold">Gold</option>
          <option value="Free">Free</option>
          <option value="Expired">Gold منتهية</option>
        </select>
      </label>
      <button type="submit" class="pm-btn pm-btn--primary">تطبيق</button>
    </form>

    @if (error()) {
      <p class="pm-alert pm-alert--error">{{ error() }}</p>
    }

    @if (notice()) {
      <p class="pm-alert">{{ notice() }}</p>
    }

    @if (result(); as page) {
      <p class="pm-text-muted pm-mt-sm">{{ page.totalCount }} منشأة</p>
      <div class="pm-table-wrap">
        <table class="pm-table">
          <thead>
            <tr>
              <th>المنشأة</th>
              <th>المالك</th>
              <th>الاعتماد</th>
              <th>الباقة</th>
              <th>تنتهي في</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (row of page.items; track row.facilityId) {
              <tr [class.is-muted]="!row.isActive">
                <td data-label="المنشأة">
                  <strong>{{ row.nameAr }}</strong>
                  @if (row.isDemoData) {
                    <span class="pm-badge pm-badge--demo">منشأة تجريبية</span>
                  }
                  <span class="pm-table__sub">{{ row.facilityTypeNameAr }} · {{ row.governorateNameAr }}</span>
                </td>
                <td data-label="المالك">
                  {{ row.ownerName }}
                  <span class="pm-table__sub" dir="ltr">{{ row.ownerEmail }}</span>
                </td>
                <td data-label="الاعتماد">
                  <span class="pm-badge" [class.pm-badge--pending]="row.approvalStatus !== 'Approved'">
                    {{ approvalLabel(row.approvalStatus) }}
                  </span>
                  @if (!row.isActive) {
                    <span class="pm-badge pm-badge--danger">موقوفة</span>
                  }
                </td>
                <td data-label="الباقة">
                  @if (row.isGoldActive) {
                    <span class="pm-badge pm-badge--gold">Gold</span>
                  } @else {
                    <span class="pm-badge pm-badge--neutral">{{ row.plan === 'Gold' ? 'Gold منتهية' : 'Free' }}</span>
                  }
                </td>
                <td data-label="تنتهي في" class="tabular-nums">{{ row.planExpiresAt ? fmtDate(row.planExpiresAt) : '—' }}</td>
                <td class="pm-table__actions" data-label="">
                  @if (auth.can('subscriptions.manage')) {
                    <button type="button" class="pm-btn pm-btn--ghost" (click)="openPlan(row)">الباقة</button>
                  }
                  <a [routerLink]="['/admin/providers', row.facilityId]" class="pm-btn pm-btn--ghost">إدارة</a>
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
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }

    @if (planRow(); as target) {
      <div class="pm-confirm" role="dialog" aria-modal="true" aria-labelledby="pm-plan-title">
        <div class="pm-confirm__panel pm-card pm-card--pad">
          <h2 class="pm-card__title" id="pm-plan-title">تغيير باقة المنشأة</h2>

          <p class="pm-text-muted">
            <strong>{{ target.nameAr }}</strong>
            <span class="pm-table__sub" dir="ltr">{{ target.ownerEmail }}</span>
          </p>

          <p class="pm-text-muted">
            الباقة الحالية:
            @if (target.isGoldActive) {
              <span class="pm-badge pm-badge--gold">Gold</span>
            } @else {
              <span class="pm-badge pm-badge--neutral">{{ target.plan === 'Gold' ? 'Gold منتهية' : 'Free' }}</span>
            }
            @if (target.planExpiresAt) {
              <span class="tabular-nums">· تنتهي في {{ fmtDate(target.planExpiresAt) }}</span>
            }
          </p>

          <form [formGroup]="planForm" (ngSubmit)="submitPlan()">
            <label class="pm-field">
              <span>الباقة الجديدة</span>
              <select formControlName="plan">
                <option value="Free">Free</option>
                <option value="Gold">Gold</option>
              </select>
            </label>

            @if (planForm.value.plan === 'Gold') {
              <label class="pm-field">
                <span>تاريخ الانتهاء <span class="pm-field__req" aria-hidden="true">*</span></span>
                <input type="date" formControlName="expiresAt" />
                <small class="pm-field__hint">الاشتراك شهر واحد. التاريخ متظبط على ٣٠ يوم من النهارده — غيّره لو الحالة مختلفة.</small>
              </label>
            } @else {
              <p class="pm-alert pm-alert--info">لو رجعت Free، المقالات ومميزات Gold بتختفي عن الزوار فورًا. البيانات نفسها بتفضل زي ما هي في قاعدة البيانات وترجع زي ما كانت بالظبط أول ما ترجع Gold.</p>
            }

            <label class="pm-field">
              <span>ملاحظة داخلية (اختياري)</span>
              <input type="text" formControlName="note" maxlength="300" placeholder="مثال: رجّعت الحساب Free بالغلط" />
            </label>

            @if (planError()) {
              <p class="pm-alert pm-alert--error" role="alert">{{ planError() }}</p>
            }

            <div class="pm-actions">
              <button type="submit" class="pm-btn pm-btn--primary" [disabled]="planBusy()">
                {{ planBusy() ? 'جارٍ الحفظ…' : 'تأكيد التغيير' }}
              </button>
              <button type="button" class="pm-btn pm-btn--ghost" [disabled]="planBusy()" (click)="closePlan()">إلغاء</button>
            </div>
          </form>
        </div>
      </div>
    }
  `
})
export class AdminProvidersComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);
  readonly auth = inject(AdminAuthService);

  readonly result = signal<Paged<AdminProviderRow> | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly form = this.fb.group({ q: [''], status: ['All'], plan: ['All'] });

  // The plan control on the row itself, for the case where an account was set to Gold by mistake:
  // one click opens the confirmation, and nothing is written until تأكيد التغيير is pressed.
  readonly planRow = signal<AdminProviderRow | null>(null);
  readonly planBusy = signal(false);
  readonly planError = signal<string | null>(null);
  readonly planForm = this.fb.group({
    plan: ['Free', [Validators.required]],
    expiresAt: [''],
    note: ['']
  });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    const { q, status, plan } = this.form.getRawValue();
    this.api.providers({ q: q ?? '', status: status ?? 'All', plan: plan ?? 'All', page }).subscribe({
      next: (value) => {
        this.result.set(value);
        this.error.set(null);
      },
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  openPlan(row: AdminProviderRow): void {
    this.planError.set(null);
    this.notice.set(null);
    this.planForm.reset({
      plan: row.isGoldActive ? 'Free' : 'Gold',
      // Gold needs a date after the start: reuse the row's expiry only while it is still ahead,
      // otherwise the lapsed date would be submitted back and the change would be rejected.
      expiresAt: row.isGoldActive && row.planExpiresAt ? row.planExpiresAt.slice(0, 10) : inDays(30),
      note: ''
    });
    this.planRow.set(row);
  }

  closePlan(): void {
    if (!this.planBusy()) {
      this.planRow.set(null);
    }
  }

  submitPlan(): void {
    const row = this.planRow();
    if (!row) {
      return;
    }

    const value = this.planForm.getRawValue();
    const plan = value.plan ?? 'Free';

    if (plan === 'Gold' && !value.expiresAt) {
      this.planError.set('تاريخ الانتهاء مطلوب لتفعيل Gold.');
      return;
    }

    this.planBusy.set(true);
    this.planError.set(null);

    this.api
      .changePlan(row.facilityId, {
        plan,
        startsAt: null,
        expiresAt: plan === 'Gold' ? isoDay(value.expiresAt) : null,
        note: value.note?.trim() ? value.note.trim() : null
      })
      .subscribe({
        next: () => {
          this.planBusy.set(false);
          this.planRow.set(null);
          this.notice.set(plan === 'Gold' ? 'تم تفعيل باقة Gold.' : 'تم إرجاع المنشأة إلى Free.');
          this.load(this.result()?.page ?? 1);
        },
        error: (err: unknown) => {
          this.planBusy.set(false);
          this.planError.set(describeHttpError(err).message);
        }
      });
  }

  approvalLabel(status: string): string {
    return status === 'Approved' ? 'معتمدة' : status === 'Pending' ? 'قيد المراجعة' : 'مرفوضة';
  }

  fmtDate(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}

/** A yyyy-mm-dd default for the Gold expiry, so the common one-month case needs no typing. */
function inDays(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return date.toISOString().slice(0, 10);
}

function isoDay(value: string | null | undefined): string | null {
  return value ? new Date(`${value}T00:00:00Z`).toISOString() : null;
}
