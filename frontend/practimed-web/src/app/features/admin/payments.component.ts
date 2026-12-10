import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminPaymentRow, AdminPaymentSettings, AdminPayments } from '../../core/admin/admin.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/**
 * The manual wallet queue. A provider claims a transfer, an admin checks it here, and approving it
 * runs the same activation as the manual plan change on the facility page. No gateway is involved
 * and no card data exists anywhere in this flow.
 */
@Component({
  selector: 'app-admin-payments',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">المدفوعات</h1>
      @if (data(); as d) {
        <span class="pm-badge pm-badge--neutral">{{ d.pendingCount }} قيد المراجعة</span>
      }
    </div>

    <p class="pm-text-muted">طلبات التحويل اليدوي — لا توجد بوابة دفع، ولا تُطلب أي بيانات بطاقة.</p>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert pm-alert--info">{{ notice() }}</p> }

    <section class="pm-card pm-card--pad pm-mt">
      <h2 class="pm-card__title">إعدادات الدفع</h2>
      @if (settings(); as s) {
        <p class="pm-text-muted">
          حتى يضبط السعر ورقم المحفظة معاً، لا يظهر نموذج التحويل للمنشآت وتظهر صفحة الباقة «التفعيل متاح بالتواصل معنا».
        </p>
        <form [formGroup]="settingsForm" (ngSubmit)="saveSettings()" class="pm-form">
          <label class="pm-field">
            <span>سعر باقة Gold (جنيه)</span>
            <input type="number" formControlName="price" step="0.01" min="0" inputmode="decimal" [placeholder]="s.price === null ? 'غير محدد' : ''" />
          </label>
          <label class="pm-field">
            <span>رقم محفظة التحويل</span>
            <input type="text" formControlName="walletNumber" maxlength="40" autocomplete="off" [placeholder]="s.walletNumber ?? 'غير محدد'" />
          </label>
          <label class="pm-field">
            <span>اسم صاحب المحفظة (اختياري)</span>
            <input type="text" formControlName="walletHolder" maxlength="80" autocomplete="off" />
          </label>
          <label class="pm-field">
            <span>مدة التفعيل بالأيام</span>
            <input type="number" formControlName="durationDays" min="1" max="3650" inputmode="numeric" />
          </label>
          <button type="submit" class="pm-btn pm-btn--primary" [disabled]="saving()">
            {{ saving() ? 'جارٍ الحفظ…' : 'حفظ الإعدادات' }}
          </button>
        </form>
      } @else if (!error()) {
        <p class="pm-text-muted">جارٍ التحميل…</p>
      }
    </section>

    @if (data(); as d) {
      @if (d.rows.length === 0) {
        <p class="pm-text-muted pm-mt">لا توجد طلبات بعد.</p>
      } @else {
        <div class="pm-table-wrap pm-mt">
          <table class="pm-table">
            <thead>
              <tr>
                <th>المنشأة</th><th>الحساب</th><th>المبلغ</th><th>المرجع</th><th>أُرسل</th><th>الإيصال</th><th>الحالة</th><th></th>
              </tr>
            </thead>
            <tbody>
              @for (row of d.rows; track row.id) {
                <tr>
                  <td data-label="المنشأة">
                    @if (row.facilityId) {
                      <a [routerLink]="['/admin/providers', row.facilityId]">{{ row.facilityName }}</a>
                      @if (row.isDemoData) {
                        <span class="pm-badge pm-badge--demo">منشأة تجريبية</span>
                      }
                    } @else {
                      <span class="pm-text-muted">{{ row.facilityName || 'حساب محذوف — سجل مالي' }}</span>
                    }
                  </td>
                  <td data-label="الحساب">{{ row.ownerEmail || '—' }}</td>
                  <td data-label="المبلغ" class="tabular-nums">{{ money(row.amount) }} {{ row.currency }}</td>
                  <td data-label="المرجع" class="tabular-nums">{{ row.reference }}</td>
                  <td data-label="أُرسل" class="tabular-nums">{{ fmt(row.submittedAt) }}</td>
                  <td data-label="الإيصال">
                    @if (row.hasReceipt) {
                      <a [href]="receiptUrl(row.id)" target="_blank" rel="noopener">عرض الإيصال</a>
                    } @else {
                      <span class="pm-text-muted">لا يوجد إيصال</span>
                    }
                  </td>
                  <td data-label="الحالة">
                    @switch (row.status) {
                      @case ('Pending') { <span class="pm-badge pm-badge--neutral">قيد المراجعة</span> }
                      @case ('Approved') {
                        <span class="pm-badge pm-badge--gold">مقبول</span>
                        @if (row.activatedUntil) {
                          <span class="pm-table__sub">حتى {{ fmt(row.activatedUntil) }}</span>
                        }
                      }
                      @default {
                        <span class="pm-badge pm-badge--neutral">مرفوض</span>
                        @if (row.rejectionReason) {
                          <span class="pm-table__sub">سبب الرفض: {{ row.rejectionReason }}</span>
                        }
                      }
                    }
                  </td>
                  <td class="pm-table__actions" data-label="">
                    @if (row.status === 'Pending') {
                      @if (rejectFor() === row.id) {
                        <div class="pm-form pm-form--inline">
                          <label class="pm-field">
                            <span>سبب الرفض</span>
                            <input type="text" [value]="rejectReason()" (input)="rejectReason.set($any($event.target).value)" maxlength="500" />
                          </label>
                          <button type="button" class="pm-btn pm-btn--danger" [disabled]="busy()" (click)="confirmReject(row)">تأكيد الرفض</button>
                          <button type="button" class="pm-btn pm-btn--ghost" (click)="cancelReject()">إلغاء</button>
                        </div>
                      } @else if (approveFor() === row.id) {
                        <div class="pm-form pm-form--inline">
                          <p class="pm-text-muted">
                            سيتم تفعيل Gold لهذه المنشأة لمدة {{ settings()?.durationDays ?? 30 }} <span>يوم</span>،
                            وتُضاف المدة إلى أي وقت متبقٍ.
                          </p>
                          <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy()" (click)="confirmApprove(row)">تأكيد التفعيل</button>
                          <button type="button" class="pm-btn pm-btn--ghost" (click)="cancelApprove()">إلغاء</button>
                        </div>
                      } @else {
                        <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy()" (click)="startApprove(row)">موافقة وتفعيل</button>
                        <button type="button" class="pm-btn pm-btn--ghost" [disabled]="busy()" (click)="startReject(row)">رفض</button>
                      }
                    } @else if (row.reviewedAt) {
                      <span class="pm-text-muted">{{ row.reviewedByEmail || '—' }} · {{ fmt(row.reviewedAt) }}</span>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    }
  `
})
export class AdminPaymentsComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);

  readonly data = signal<AdminPayments | null>(null);
  readonly settings = signal<AdminPaymentSettings | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal(false);
  readonly saving = signal(false);
  readonly approveFor = signal<number | null>(null);
  readonly rejectFor = signal<number | null>(null);
  readonly rejectReason = signal('');

  readonly settingsForm = this.fb.group({
    price: [null as number | null],
    walletNumber: [''],
    walletHolder: [''],
    durationDays: [30 as number | null]
  });

  ngOnInit(): void {
    this.load();
    this.loadSettings();
  }

  private load(): void {
    this.api.payments().subscribe({
      next: (value) => this.data.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  private loadSettings(): void {
    this.api.paymentSettings().subscribe({
      next: (value) => {
        this.settings.set(value);
        this.settingsForm.setValue({
          price: value.price,
          walletNumber: value.walletNumber ?? '',
          walletHolder: value.walletHolder ?? '',
          durationDays: value.durationDays
        });
      },
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  saveSettings(): void {
    if (this.saving()) {
      return;
    }

    const raw = this.settingsForm.value;
    const price = raw.price === null || raw.price === undefined || String(raw.price) === '' ? null : Number(raw.price);
    const walletNumber = (raw.walletNumber ?? '').trim();
    const walletHolder = (raw.walletHolder ?? '').trim();

    this.error.set(null);
    this.notice.set(null);
    this.saving.set(true);

    this.api.savePaymentSettings({
      price,
      walletNumber: walletNumber === '' ? null : walletNumber,
      walletHolder: walletHolder === '' ? null : walletHolder,
      durationDays: raw.durationDays === null || raw.durationDays === undefined ? null : Number(raw.durationDays)
    }).subscribe({
      next: (value) => {
        this.saving.set(false);
        this.settings.set(value);
        this.notice.set('تم حفظ الإعدادات.');
      },
      error: (err: unknown) => {
        this.saving.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  startApprove(row: AdminPaymentRow): void {
    this.approveFor.set(row.id);
    this.rejectFor.set(null);
  }

  cancelApprove(): void {
    this.approveFor.set(null);
  }

  confirmApprove(row: AdminPaymentRow): void {
    if (this.busy()) {
      return;
    }

    const days = this.settings()?.durationDays ?? 30;
    this.error.set(null);
    this.notice.set(null);
    this.busy.set(true);
    this.api.approvePayment(row.id, days).subscribe({
      next: (value) => {
        this.busy.set(false);
        this.cancelApprove();
        this.data.set(value);
        this.notice.set('تم التفعيل وسُجّل في سجل العمليات.');
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  startReject(row: AdminPaymentRow): void {
    this.rejectFor.set(row.id);
    this.rejectReason.set('');
  }

  cancelReject(): void {
    this.rejectFor.set(null);
    this.rejectReason.set('');
  }

  confirmReject(row: AdminPaymentRow): void {
    if (this.busy()) {
      return;
    }

    const reason = this.rejectReason().trim();
    if (reason.length < 3) {
      this.error.set('اكتب سبب الرفض ليصل إلى المنشأة.');
      return;
    }

    this.error.set(null);
    this.notice.set(null);
    this.busy.set(true);
    this.api.rejectPayment(row.id, reason).subscribe({
      next: (value) => {
        this.busy.set(false);
        this.cancelReject();
        this.data.set(value);
        this.notice.set('تم رفض الطلب وإبلاغ السبب للمنشأة.');
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  receiptUrl(id: number): string {
    return this.api.receiptUrl(id);
  }

  money(value: number): string {
    return new Intl.NumberFormat(uiDateLocale() === 'en-GB' ? 'en-GB' : 'ar-EG', {
      maximumFractionDigits: 2
    }).format(value);
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
