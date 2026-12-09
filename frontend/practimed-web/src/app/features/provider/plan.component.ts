import { Component, inject, OnInit, signal } from '@angular/core';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ProviderPlan } from '../../core/provider/provider.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** The provider's own plan: read-only, because only an admin can change it. */
@Component({
  selector: 'app-provider-plan',
  standalone: true,
  imports: [],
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
              وترويج التدريبات. عند انتهاء الباقة يعود الحساب إلى Free تلقائياً دون حذف أي بيانات،
              وتبقى المقالات المنشورة ظاهرة للزوار.
            </p>
          } @else {
            <p class="pm-text-muted">
              أنت على الباقة المجانية وكل ما كان متاحاً لك سابقاً ما زال متاحاً. للترقية إلى Gold
              تواصل مع إدارة المنصة؛ التفعيل يدوي في هذه المرحلة ولا توجد أي مدفوعات داخل الموقع.
            </p>
            <p class="pm-text-muted">لا يمكن ترقية الحساب أو تعديل التواريخ من هنا، وهذا مقصود.</p>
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
        </section>
      </div>

      <section class="pm-card pm-card--pad pm-mt">
        <h2 class="pm-card__title">سجل الاشتراك</h2>
        @if (p.history.length === 0) {
          <p class="pm-text-muted">لا يوجد سجل بعد.</p>
        } @else {
          <ul class="pm-admin-feed">
            @for (h of p.history; track h.id) {
              <li>
                <span class="pm-admin-feed__action">{{ h.fromPlan }} ← {{ h.toPlan }}</span>
                <span class="pm-admin-feed__meta">{{ fmt(h.createdAt) }}</span>
                <span class="pm-admin-feed__detail">
                  {{ h.startsAt ? fmt(h.startsAt) : '—' }} إلى {{ h.expiresAt ? fmt(h.expiresAt) : '—' }}
                </span>
              </li>
            }
          </ul>
        }
      </section>
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class ProviderPlanComponent implements OnInit {
  private readonly api = inject(ProviderApiService);
  readonly plan = signal<ProviderPlan | null>(null);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.api.getPlan().subscribe({
      next: (value) => this.plan.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
