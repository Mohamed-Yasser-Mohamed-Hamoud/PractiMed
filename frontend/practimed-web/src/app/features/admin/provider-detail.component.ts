import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminProviderDetail } from '../../core/admin/admin.models';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';
import { arabicDates, serverMoment, serverMomentText } from '../../core/services/server-time';

/** One provider in full: approval, suspension, the manual plan change and its history. */
@Component({
  selector: 'app-admin-provider-detail',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">{{ detail()?.summary?.nameAr || 'منشأة' }}</h1>
      <a routerLink="/admin/providers" class="pm-btn pm-btn--outline">رجوع</a>
    </div>

    @if (error()) {
      <p class="pm-alert pm-alert--error">{{ error() }}</p>
    }
    @if (notice()) {
      <p class="pm-alert">{{ notice() }}</p>
    }

    @if (detail(); as d) {
      <div class="pm-admin-grid">
        <section class="pm-card pm-card--pad">
          <h2 class="pm-card__title">بيانات المنشأة</h2>
          <dl class="pm-admin-dl">
            <dt>النوع</dt><dd>{{ d.summary.facilityTypeNameAr }}</dd>
            <dt>المحافظة</dt><dd>{{ d.summary.governorateNameAr }} — {{ d.summary.cityArea }}</dd>
            <dt>المالك</dt><dd>{{ d.summary.ownerName }} <span dir="ltr">({{ d.summary.ownerEmail }})</span></dd>
            <dt>الهاتف</dt><dd dir="ltr">{{ d.contactPhone || '—' }}</dd>
            <dt>واتساب</dt><dd dir="ltr">{{ d.contactWhatsApp || '—' }}</dd>
            <dt>التخصصات</dt><dd>{{ d.specialties.join('، ') || '—' }}</dd>
            <dt>الأجهزة / التدريبات / المقالات</dt>
            <dd class="tabular-nums">{{ d.summary.equipmentCount }} / {{ d.summary.trainingCount }} / {{ d.summary.articleCount }}</dd>
            <dt>الحالة</dt>
            <dd>
              <span class="pm-badge" [class.pm-badge--pending]="d.summary.approvalStatus !== 'Approved'">
                {{ d.summary.approvalStatus === 'Approved' ? 'معتمدة' : d.summary.approvalStatus === 'Pending' ? 'قيد المراجعة' : 'مرفوضة' }}
              </span>
              @if (!d.summary.isActive) { <span class="pm-badge pm-badge--danger">موقوفة</span> }
            </dd>
          </dl>
          <p class="pm-text-muted">{{ d.descriptionAr }}</p>
          @if (d.highlightsAr) {
            <h3 class="pm-admin-subtitle">القسم الإضافي (Gold)</h3>
            <p class="pm-text-muted">{{ d.highlightsAr }}</p>
          }
        </section>

        <section class="pm-card pm-card--pad">
          <h2 class="pm-card__title">الاعتماد والإيقاف</h2>
          @if (auth.can('providers.approve')) {
            <div class="pm-actions">
              <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy()" (click)="decide('Approved')">اعتماد المنشأة</button>
              <button type="button" class="pm-btn pm-btn--danger" [disabled]="busy()" (click)="decide('Rejected')">رفض</button>
            </div>
          } @else {
            <p class="pm-text-muted">تحتاج صلاحية «مراجعة طلبات المنشآت» لتغيير حالة الاعتماد.</p>
          }

          @if (auth.can('providers.manage')) {
            <div class="pm-actions pm-mt-sm">
              @if (d.summary.isActive) {
                <button type="button" class="pm-btn pm-btn--danger" [disabled]="busy()" (click)="suspend(true)">إيقاف الحساب</button>
              } @else {
                <button type="button" class="pm-btn pm-btn--outline" [disabled]="busy()" (click)="suspend(false)">إعادة التفعيل</button>
              }
            </div>
          }

          @if (auth.can('providers.manage')) {
            <h2 class="pm-card__title pm-mt">حذف الحساب</h2>
            @if (!confirmDelete()) {
              <p class="pm-text-muted">
                يحذف هذا الحساب نهائياً: المنشأة وملفها وتخصصاتها وصورها وأجهزتها وفرص التدريب ومقالاتها وتعليقاتها،
                ويصبح بريده متاحاً للتسجيل من جديد. سجلّ المدفوعات وإيصالاتها يبقى لدى الإدارة كسجلّ مالي غير مرتبط بالشخص.
              </p>
              <button type="button" class="pm-btn pm-btn--danger" [disabled]="busy()" (click)="askDelete()">
                حذف الحساب نهائياً
              </button>
            } @else {
              <p class="pm-alert pm-alert--error" role="alert">
                تأكيد أخير: سيُحذف هذا الحساب ومنشأته الآن، ولا يمكن التراجع عن الحذف.
              </p>
              <div class="pm-actions">
                <button type="button" class="pm-btn pm-btn--danger" [disabled]="busy()" (click)="deleteAccount()">
                  نعم، احذف الحساب
                </button>
                <button type="button" class="pm-btn pm-btn--ghost" [disabled]="busy()" (click)="cancelDelete()">إلغاء</button>
              </div>
            }
          }

          <h2 class="pm-card__title pm-mt">الباقة</h2>
          <p class="pm-text-muted">
            الحالة الآن:
            @if (d.summary.isGoldActive) {
              <span class="pm-badge pm-badge--gold">Gold نشطة</span>
            } @else {
              <span class="pm-badge pm-badge--neutral">Free</span>
            }
          </p>

          @if (auth.can('subscriptions.manage')) {
            <form class="pm-admin-form" [formGroup]="planForm" (ngSubmit)="changePlan()">
              <label class="pm-field">
                <span>الباقة</span>
                <select formControlName="plan">
                  <option value="Gold">Gold</option>
                  <option value="Free">Free</option>
                </select>
              </label>
              <label class="pm-field">
                <span>تاريخ البداية</span>
                <input type="date" formControlName="startsAt" />
              </label>
              <label class="pm-field">
                <span>تاريخ الانتهاء</span>
                <input type="date" formControlName="expiresAt" />
              </label>
              <label class="pm-field pm-field--full">
                <span>ملاحظة داخلية (من دفع، ومتى)</span>
                <input type="text" formControlName="note" maxlength="300" />
              </label>
              <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy() || planForm.invalid">
                {{ planForm.value.plan === 'Gold' ? 'تفعيل Gold' : 'إرجاع إلى Free' }}
              </button>
            </form>
          } @else {
            <p class="pm-text-muted">تحتاج صلاحية «إدارة الاشتراكات» لتغيير الباقة.</p>
          }

          <h2 class="pm-card__title pm-mt">سجل الاشتراكات</h2>
          @if (d.subscriptions.length === 0) {
            <p class="pm-text-muted">لا يوجد سجل بعد.</p>
          } @else {
            <div class="pm-subhistory">
              @for (g of d.subscriptions; track $index) {
                <article class="pm-subhistory__item">
                  <header class="pm-subhistory__head">
                    <span class="pm-subhistory__plan">{{ g.requestedAt ? when(g.requestedAt) : '—' }}</span>
                    <span class="pm-subhistory__meta">من {{ g.fromPlan }} إلى {{ g.toPlan || g.plan }}</span>
                    <span class="pm-subhistory__meta">تبدأ من {{ g.startsAt ? day(g.startsAt) : '—' }}@if (g.expiresAt) { وتنتهي {{ day(g.expiresAt) }} }</span>
                    @if (g.amount !== null) {
                      <span class="pm-subhistory__meta">
                        {{ g.amount }} {{ currencyWord(g.currency) }}
                        @if (g.reference) { · المرجع <span dir="ltr">{{ g.reference }}</span> }
                      </span>
                    }
                    <span class="pm-badge"
                          [class.pm-badge--ok]="g.status === 'Approved'"
                          [class.pm-badge--bad]="g.status === 'Rejected'"
                          [class.pm-badge--neutral]="g.status === 'Pending' || g.status === 'Admin'">{{ statusWord(g.status) }}</span>
                  </header>
                  <ol class="pm-subhistory__steps">
                    @for (step of g.steps; track $index) {
                      <li>
                        <span class="pm-subhistory__label">{{ step.label }}</span>
                        <span class="pm-subhistory__date tabular-nums">{{ when(step.at) }}</span>
                        @if (step.detail && g.status !== 'Admin') { <span class="pm-subhistory__detail">{{ readDates(step.detail) }}</span> }
                      </li>
                    }
                  </ol>
                </article>
              }
            </div>
          }
        </section>
      </div>

      <section class="pm-card pm-card--pad pm-mt">
        <h2 class="pm-card__title">مؤشرات آخر ٣٠ يوماً</h2>
        <div class="pm-admin-metrics">
          @for (m of d.metrics; track m.metric) {
            <div class="pm-admin-metric">
              <span>{{ m.metricNameAr }}</span>
              <strong class="tabular-nums">{{ m.last30Days }}</strong>
              <span class="pm-text-muted tabular-nums">الإجمالي {{ m.total }}</span>
            </div>
          }
        </div>
      </section>

      <section class="pm-card pm-card--pad pm-mt">
        <h2 class="pm-card__title">مقالات المنشأة</h2>
        @if (d.articles.length === 0) {
          <p class="pm-text-muted">لا توجد مقالات.</p>
        } @else {
          <div class="pm-table-wrap">
            <table class="pm-table">
              <thead><tr><th>العنوان</th><th>الحالة</th><th>آخر تحديث</th></tr></thead>
              <tbody>
                @for (a of d.articles; track a.id) {
                  <tr>
                    <td data-label="العنوان">{{ a.titleAr }}</td>
                    <td data-label="الحالة">{{ statusLabel(a.status) }}</td>
                    <td data-label="آخر تحديث" class="tabular-nums">{{ fmt(a.updatedAt) }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
        <a routerLink="/admin/articles" class="pm-link-btn pm-mt-sm">الانتقال إلى مراجعة المقالات</a>
      </section>
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class AdminProviderDetailComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  readonly auth = inject(AdminAuthService);

  readonly detail = signal<AdminProviderDetail | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal(false);
  readonly confirmDelete = signal(false);

  private facilityId = 0;

  readonly planForm = this.fb.group({
    plan: ['Gold', [Validators.required]],
    startsAt: [today(), [Validators.required]],
    expiresAt: [inDays(30)],
    note: ['']
  });

  ngOnInit(): void {
    this.facilityId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  load(): void {
    this.api.provider(this.facilityId).subscribe({
      next: (value) => {
        this.detail.set(value);
        if (value.summary.planExpiresAt) {
          this.planForm.patchValue({ expiresAt: value.summary.planExpiresAt.slice(0, 10) });
        }
      },
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  decide(decision: 'Approved' | 'Rejected'): void {
    this.run(this.api.decide(this.facilityId, decision, null), decision === 'Approved' ? 'تم اعتماد المنشأة.' : 'تم رفض المنشأة.');
  }

  askDelete(): void {
    this.confirmDelete.set(true);
  }

  cancelDelete(): void {
    this.confirmDelete.set(false);
  }

  /** Deleting takes the whole account, so it leaves this page for the provider list. */
  deleteAccount(): void {
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    this.api.deleteProvider(this.facilityId).subscribe({
      next: () => {
        this.busy.set(false);
        this.router.navigate(['/admin/providers']);
      },
      error: (response) => {
        this.busy.set(false);
        this.confirmDelete.set(false);
        this.error.set(describeHttpError(response).message);
      }
    });
  }

  suspend(suspend: boolean): void {
    this.run(this.api.suspend(this.facilityId, suspend, null), suspend ? 'تم إيقاف الحساب.' : 'تمت إعادة التفعيل.');
  }

  changePlan(): void {
    const value = this.planForm.getRawValue();
    const plan = value.plan ?? 'Gold';

    if (plan === 'Gold' && !value.expiresAt) {
      this.error.set('تاريخ الانتهاء مطلوب لتفعيل Gold.');
      return;
    }

    this.run(
      this.api.changePlan(this.facilityId, {
        plan,
        startsAt: plan === 'Gold' ? isoDay(value.startsAt) : null,
        expiresAt: plan === 'Gold' ? isoDay(value.expiresAt) : null,
        note: value.note ?? null
      }),
      plan === 'Gold' ? 'تم تفعيل باقة Gold.' : 'تم إرجاع المنشأة إلى Free.'
    );
  }

  private run(request: ReturnType<AdminApiService['provider']>, message: string): void {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    request.subscribe({
      next: (value) => {
        this.detail.set(value);
        this.busy.set(false);
        this.notice.set(message);
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  statusWord(status: string): string {
    const words: Record<string, string> = {
      Pending: 'قيد المراجعة',
      Approved: 'مقبول',
      Rejected: 'مرفوض',
      Admin: 'تغيير إداري'
    };
    return words[status] ?? status;
  }

  currencyWord(currency: string | null): string {
    return !currency || currency === 'EGP' ? 'جنيه' : currency;
  }

  when(value: string): string {
    return serverMomentText(value);
  }

  readDates(text: string): string {
    return arabicDates(text);
  }

  day(value: string): string {
    return serverMoment(value).toLocaleDateString(uiDateLocale());
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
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
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function inDays(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return date.toISOString().slice(0, 10);
}

/** A date input is a local day; the API takes an instant, so the day is pinned to its start in UTC. */
function isoDay(value: string | null | undefined): string | null {
  return value ? new Date(`${value}T00:00:00Z`).toISOString() : null;
}
