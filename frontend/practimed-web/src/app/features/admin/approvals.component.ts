import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminProviderRow } from '../../core/admin/admin.models';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** Pending facility registrations, with the one decision each one needs. */
@Component({
  selector: 'app-admin-approvals',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">طلبات الاعتماد</h1>
      <a routerLink="/admin/providers" class="pm-btn pm-btn--outline">كل المنشآت</a>
    </div>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert">{{ notice() }}</p> }

    @if (rows().length === 0) {
      <div class="pm-card pm-card--pad">
        <p class="pm-text-muted">لا توجد طلبات بانتظار المراجعة.</p>
      </div>
    } @else {
      <div class="pm-admin-cards">
        @for (row of rows(); track row.facilityId) {
          <article class="pm-card pm-card--pad">
            <h2 class="pm-card__title">{{ row.nameAr }}</h2>
            <p class="pm-text-muted">{{ row.facilityTypeNameAr }} · {{ row.governorateNameAr }} — {{ row.cityArea }}</p>
            <p class="pm-text-muted" dir="ltr">{{ row.ownerEmail }}</p>
            <p class="pm-text-muted">أُضيفت في {{ fmt(row.createdAt) }}</p>
            <div class="pm-actions">
              @if (auth.can('providers.approve')) {
                <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy() === row.facilityId" (click)="decide(row, 'Approved')">اعتماد</button>
                <button type="button" class="pm-btn pm-btn--danger" [disabled]="busy() === row.facilityId" (click)="decide(row, 'Rejected')">رفض</button>
              } @else {
                <span class="pm-text-muted">تحتاج صلاحية مراجعة الطلبات.</span>
              }
              <a [routerLink]="['/admin/providers', row.facilityId]" class="pm-btn pm-btn--ghost">التفاصيل</a>
            </div>
          </article>
        }
      </div>
    }
  `
})
export class AdminApprovalsComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  readonly auth = inject(AdminAuthService);

  readonly rows = signal<AdminProviderRow[]>([]);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal<number | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.providers({ status: 'Pending', page: 1, pageSize: 50 }).subscribe({
      next: (value) => this.rows.set(value.items),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  decide(row: AdminProviderRow, decision: 'Approved' | 'Rejected'): void {
    this.busy.set(row.facilityId);
    this.api.decide(row.facilityId, decision, null).subscribe({
      next: () => {
        this.busy.set(null);
        this.notice.set(decision === 'Approved' ? `تم اعتماد ${row.nameAr}.` : `تم رفض ${row.nameAr}.`);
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
