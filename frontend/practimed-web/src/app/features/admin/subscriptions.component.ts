import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminProviderRow, Paged } from '../../core/admin/admin.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** Gold subscriptions: who is on Gold, when it ends, and the way back to Free. */
@Component({
  selector: 'app-admin-subscriptions',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">الاشتراكات</h1>
      <a routerLink="/admin/payments" class="pm-badge pm-badge--neutral">تفعيل يدوي بعد مراجعة التحويل</a>
    </div>

    <form class="pm-card pm-card--pad pm-admin-filters" [formGroup]="form" (ngSubmit)="load(1)">
      <label class="pm-field">
        <span>تصفية</span>
        <select formControlName="plan">
          <option value="Gold">Gold النشطة</option>
          <option value="Expired">Gold المنتهية</option>
          <option value="Free">Free</option>
          <option value="All">الكل</option>
        </select>
      </label>
      <button type="submit" class="pm-btn pm-btn--primary">تطبيق</button>
    </form>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }

    @if (result(); as page) {
      <p class="pm-text-muted pm-mt-sm">{{ page.totalCount }} منشأة</p>
      <div class="pm-table-wrap">
        <table class="pm-table">
          <thead><tr><th>المنشأة</th><th>الباقة</th><th>البداية</th><th>النهاية</th><th></th></tr></thead>
          <tbody>
            @for (row of page.items; track row.facilityId) {
              <tr>
                <td data-label="المنشأة">{{ row.nameAr }}<span class="pm-table__sub">{{ row.governorateNameAr }}</span></td>
                <td data-label="الباقة">
                  @if (row.isGoldActive) {
                    <span class="pm-badge pm-badge--gold">Gold</span>
                  } @else {
                    <span class="pm-badge pm-badge--neutral">{{ row.plan === 'Gold' ? 'منتهية' : 'Free' }}</span>
                  }
                </td>
                <td data-label="البداية" class="tabular-nums">{{ row.planStartedAt ? fmt(row.planStartedAt) : '—' }}</td>
                <td data-label="النهاية" class="tabular-nums">{{ row.planExpiresAt ? fmt(row.planExpiresAt) : '—' }}</td>
                <td class="pm-table__actions" data-label="">
                  <a [routerLink]="['/admin/providers', row.facilityId]" class="pm-btn pm-btn--ghost">إدارة الباقة</a>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class AdminSubscriptionsComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);

  readonly result = signal<Paged<AdminProviderRow> | null>(null);
  readonly error = signal<string | null>(null);
  readonly form = this.fb.group({ plan: ['Gold'] });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.api.providers({ plan: this.form.value.plan ?? 'Gold', page, pageSize: 20 }).subscribe({
      next: (value) => this.result.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
