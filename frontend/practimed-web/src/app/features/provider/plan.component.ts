import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ProviderPaymentInfo, ProviderPlan } from '../../core/provider/provider.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';
import { arabicDates, serverMoment, serverMomentText } from '../../core/services/server-time';

/**
 * The provider's own plan: read-only, because only an admin can change it. A provider who is not on
 * Gold can pay for it by a manual wallet transfer, which an admin then approves.
 */
@Component({
  selector: 'app-provider-plan',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">الباقة</h1>
      @if (plan(); as p) {
        <span class="pm-badge" [class.pm-badge--gold]="p.isGold" [class.pm-badge--neutral]="!p.isGold">
          {{ p.isGold ? 'Gold نشطة' : 'Free' }}
        </span>
      }
    </div>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }

    @if (plan(); as p) {
      <div class="pm-admin-grid">
        <section class="pm-card pm-card--pad">
          <h2 class="pm-card__title">حالتك الحالية</h2>
          <dl class="pm-admin-dl">
            <dt>الباقة</dt><dd>{{ p.isGold ? 'Gold' : 'Free' }}@if (!p.isGold && p.plan === 'Gold') { <span class="pm-text-muted"> (انتهت)</span> }</dd>
            <dt>تاريخ البداية</dt><dd class="tabular-nums">{{ p.startedAt ? fmt(p.startedAt) : '—' }}</dd>
            <dt>تاريخ الانتهاء</dt><dd class="tabular-nums">{{ p.expiresAt ? fmt(p.expiresAt) : '—' }}</dd>
            <dt>ملاحظة الإدارة</dt><dd>{{ p.note || '—' }}</dd>
          </dl>

          @if (p.isGold) {
            <p class="pm-text-muted">
              باقتك مفعّلة: شارة Gold على ملفك، الظهور المميز في نتائج البحث، المقالات، الإحصائيات،
              وترويج التدريبات. عند انتهاء الباقة يعود الحساب إلى Free تلقائياً دون حذف أي بيانات:
              إضافات Gold (المقالات والملف الموسّع والترويج والظهور المميز) تختفي من الزوار،
              وترجع زي ما هي بالظبط أول ما تجدد.
            </p>
          } @else {
            <p class="pm-text-muted">
              أنت على الباقة المجانية وكل ما كان متاحاً لك سابقاً ما زال متاحاً. يمكنك تفعيل Gold
              بالتحويل اليدوي من صفحة الباقة، ولا تُفعّل الباقة إلا بعد مراجعة الإدارة للتحويل.
            </p>
          }
        </section>

        <section class="pm-card pm-card--pad">
          <h2 class="pm-card__title">ما يضيفه Gold</h2>
          <ul class="pm-admin-feed">
            <li><span class="pm-admin-feed__action">شارة Gold</span><span class="pm-admin-feed__detail">منفصلة تماماً عن شارة الاعتماد؛ الدفع لا يعني التوثيق.</span></li>
            <li><span class="pm-admin-feed__action">ظهور مميز</span><span class="pm-admin-feed__detail">موضعان فقط في أول صفحة نتائج، بعلامة «إعلان»، وبتدوير عادل.</span></li>
            <li><span class="pm-admin-feed__action">مقالات</span><span class="pm-admin-feed__detail">بمراجعة إدارية قبل النشر.</span></li>
            <li><span class="pm-admin-feed__action">إحصائيات</span><span class="pm-admin-feed__detail">مشاهدات الملف والأجهزة والتدريب ونقرات التواصل.</span></li>
            <li><span class="pm-admin-feed__action">ترويج التدريبات</span><span class="pm-admin-feed__detail">حتى ٣ تدريبات بعنوان واضح.</span></li>
            <li><span class="pm-admin-feed__action">ملف موسّع</span><span class="pm-admin-feed__detail">قسم إضافي في الملف التعريفي.</span></li>
          </ul>

          <div class="pm-gold-note">
            <p class="pm-gold-note__title">قبل ما تدفع، اعرف حاجتين</p>
            <p><strong>مدة الاشتراك شهر واحد.</strong> بعد الشهر ترجع للباقة المجانية تلقائياً لو ما جددتش.</p>
            <p><strong>بياناتك مش بتضيع.</strong> كل اللي أضفته بيتحفظ زي ما هو، وإضافات Gold بتختفي من الزوار لما الباقة تنتهي، وترجع زي ما كان بالظبط لما تجدد، وتقدر تضيف تاني.</p>
          </div>
        </section>
      </div>

      @if (!p.isGold) {
        <section class="pm-card pm-card--pad pm-mt">
          <h2 class="pm-card__title">تفعيل Gold بالتحويل اليدوي</h2>

          <div class="pm-gold-note">
            <p class="pm-gold-note__title">قبل ما تدفع، اعرف حاجتين</p>
            <p><strong>مدة الاشتراك شهر واحد.</strong> بعد الشهر ترجع للباقة المجانية تلقائياً لو ما جددتش.</p>
            <p><strong>بياناتك مش بتضيع.</strong> كل اللي أضفته بيتحفظ زي ما هو، وإضافات Gold بتختفي من الزوار لما الباقة تنتهي، وترجع زي ما كان بالظبط لما تجدد، وتقدر تضيف تاني.</p>
          </div>

          @if (payment(); as pay) {
            @if (!pay.isConfigured) {
              <p class="pm-alert pm-alert--info">التفعيل متاح بالتواصل معنا</p>
              <p class="pm-text-muted">التحويل اليدوي غير مُهيّأ بعد. تواصل مع إدارة المنصة لتفعيل باقتك.</p>
            } @else if (pay.hasPending && pay.latest; as latest) {
              <div class="pm-alert pm-alert--waiting">
                <p><strong>طلبك قيد المراجعة</strong></p>
                <dl class="pm-admin-dl">
                  <dt>المبلغ</dt><dd class="tabular-nums">{{ money(latest.amount) }} {{ latest.currency }}</dd>
                  <dt>رقم العملية أو المرجع</dt><dd class="tabular-nums">{{ latest.reference }}</dd>
                  <dt>أُرسل في</dt><dd class="tabular-nums">{{ fmt(latest.submittedAt) }}</dd>
                </dl>
                <p class="pm-text-muted">
                  ماذا بعد: تراجع الإدارة التحويل، وعند التأكيد تُفعّل باقة Gold تلقائياً وتظهر تواريخها في «حالتك الحالية».
                  المدة المعتادة للمراجعة: يوم عمل واحد.
                </p>
              </div>
            } @else {
              <p class="pm-text-muted">
                حوّل المبلغ إلى محفظة المنصة من تطبيق المحفظة على هاتفك، ثم أرسل بيانات التحويل هنا.
                لا نطلب أي بيانات بطاقة، والتفعيل يتم بعد مراجعة الإدارة للتحويل.
              </p>

              <dl class="pm-admin-dl">
                <dt>السعر</dt><dd class="tabular-nums">{{ money(pay.price) }} جنيه</dd>
                <dt>محفظة التحويل</dt><dd class="tabular-nums">{{ pay.walletNumber }}</dd>
                @if (pay.walletHolder) {
                  <dt>اسم المحفظة</dt><dd>{{ pay.walletHolder }}</dd>
                }
              </dl>

              @if (!payOpen()) {
                <button type="button" class="pm-btn pm-btn--primary" (click)="payOpen.set(true)">اشتراك</button>
              }

              @if (payOpen()) {
              @if (formError()) { <p class="pm-alert pm-alert--error">{{ formError() }}</p> }

              <form [formGroup]="form" (ngSubmit)="submit()" class="pm-form">
                <label class="pm-field">
                  <span>المبلغ المحوّل</span>
                  <input type="number" formControlName="amount" step="0.01" min="0" inputmode="decimal" />
                </label>
                <label class="pm-field">
                  <span>رقم العملية أو المرجع</span>
                  <input type="text" formControlName="reference" maxlength="100" autocomplete="off" />
                </label>
                <label class="pm-field">
                  <span>صورة الإيصال (اختياري)</span>
                  <input type="file" accept="image/jpeg,image/png,image/webp" (change)="onFile($event)" />
                </label>
                <button type="submit" class="pm-btn pm-btn--primary" [disabled]="submitting()">
                  {{ submitting() ? 'جارٍ الإرسال…' : 'إرسال طلب التفعيل' }}
                </button>
                <button type="button" class="pm-btn pm-btn--ghost" (click)="payOpen.set(false)">إلغاء</button>
              </form>
              }
            }
          } @else if (!error()) {
            <p class="pm-text-muted">جارٍ التحميل…</p>
          }
        </section>
      }

      <section class="pm-card pm-card--pad pm-mt">
        <h2 class="pm-card__title">سجل الاشتراكات</h2>
        @if (p.subscriptions.length === 0) {
          <p class="pm-text-muted">لا يوجد سجل بعد.</p>
        } @else {
          <div class="pm-subhistory">
            @for (g of p.subscriptions; track $index) {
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
                      @if (step.detail && g.status !== 'Admin') { <span class="pm-subhistory__detail">{{ detail(step.detail) }}</span> }
                    </li>
                  }
                </ol>
              </article>
            }
          </div>
        }
      </section>
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class ProviderPlanComponent implements OnInit {
  private readonly api = inject(ProviderApiService);
  private readonly fb = inject(FormBuilder);

  readonly plan = signal<ProviderPlan | null>(null);
  readonly payment = signal<ProviderPaymentInfo | null>(null);
  readonly error = signal<string | null>(null);
  readonly formError = signal<string | null>(null);
  readonly submitting = signal(false);
  /** The transfer form stays closed until the provider presses «اشتراك». */
  readonly payOpen = signal(false);

  private receipt: File | null = null;

  readonly form = this.fb.group({
    amount: [null as number | null, [Validators.required]],
    reference: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(100)]]
  });

  ngOnInit(): void {
    this.api.getPlan().subscribe({
      next: (value) => this.plan.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
    this.loadPayment();
  }

  private loadPayment(): void {
    this.api.getPaymentInfo().subscribe({
      next: (value) => this.payment.set(value),
      error: () => this.payment.set(null)
    });
  }

  onFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.receipt = input.files && input.files.length > 0 ? input.files[0] : null;
  }

  submit(): void {
    const info = this.payment();
    if (!info || this.submitting()) {
      return;
    }

    this.formError.set(null);
    const amount = this.form.value.amount;
    const reference = (this.form.value.reference ?? '').trim();

    if (amount === null || amount === undefined || Number(amount) <= 0) {
      this.formError.set('أدخل المبلغ الذي حوّلته.');
      return;
    }

    if (info.price !== null && Math.abs(Number(amount) - info.price) > 0.001) {
      this.formError.set(`المبلغ لا يطابق سعر الباقة: المطلوب ${this.money(info.price)} ${info.currency}.`);
      return;
    }

    if (reference.length < 4) {
      this.formError.set('أدخل رقم العملية أو المرجع من محفظتك (٤ أحرف على الأقل).');
      return;
    }

    this.submitting.set(true);
    this.api.submitPayment(Number(amount), reference, this.receipt).subscribe({
      next: (value) => {
        this.submitting.set(false);
        this.receipt = null;
        this.form.reset({ amount: null, reference: '' });
        this.payment.set(value);
      },
      error: (err: unknown) => {
        this.submitting.set(false);
        this.formError.set(describeHttpError(err).message);
      }
    });
  }

  money(value: number | null): string {
    if (value === null || value === undefined) {
      return '—';
    }
    return new Intl.NumberFormat(uiDateLocale() === 'en-GB' ? 'en-GB' : 'ar-EG', {
      maximumFractionDigits: 2
    }).format(value);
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

  detail(text: string): string {
    return arabicDates(text);
  }

  day(value: string): string {
    return serverMoment(value).toLocaleDateString(uiDateLocale());
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
