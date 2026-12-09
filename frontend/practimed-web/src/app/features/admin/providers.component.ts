import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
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
  `
})
export class AdminProvidersComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);

  readonly result = signal<Paged<AdminProviderRow> | null>(null);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.group({ q: [''], status: ['All'], plan: ['All'] });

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

  approvalLabel(status: string): string {
    return status === 'Approved' ? 'معتمدة' : status === 'Pending' ? 'قيد المراجعة' : 'مرفوضة';
  }

  fmtDate(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
