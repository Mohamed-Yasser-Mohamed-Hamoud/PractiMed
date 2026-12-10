import { Component, inject, OnInit, signal } from '@angular/core';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ProviderAnalytics } from '../../core/provider/provider.models';
import { describeHttpError } from '../../core/http-error';
import { serverMoment } from '../../core/services/server-time';
import { uiDateLocale } from '../../core/services/language.service';

/** Five counters and three ranges. A click is a click: nothing here claims a call happened. */
@Component({
  selector: 'app-provider-analytics',
  standalone: true,
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">الإحصائيات</h1>
      @if (!data()?.locked) {
        <div class="pm-actions">
          <button type="button" class="pm-btn" [class.pm-btn--primary]="range() === '7'" [class.pm-btn--outline]="range() !== '7'" (click)="load('7')">٧ أيام</button>
          <button type="button" class="pm-btn" [class.pm-btn--primary]="range() === '30'" [class.pm-btn--outline]="range() !== '30'" (click)="load('30')">٣٠ يوماً</button>
          <button type="button" class="pm-btn" [class.pm-btn--primary]="range() === 'all'" [class.pm-btn--outline]="range() !== 'all'" (click)="load('all')">الكل</button>
        </div>
      }
    </div>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }

    @if (data(); as d) {
      @if (d.locked) {
        <section class="pm-card pm-card--pad pm-mt">
          <h2 class="pm-card__title">الإحصائيات متاحة في باقة Gold</h2>
          <p class="pm-text-muted">
            هذه الصفحة تعرض أرقام منشأتك: مشاهدات الملف والأجهزة والتدريب، ونقرات الاتصال وواتساب،
            وظهورك في نتائج البحث، مع عدد تعليقات الطلاب ومقالاتك. تُفتح مع باقة Gold، ولا يظهر هنا
            أي رقم قبل الاشتراك.
          </p>
          <p class="pm-mt-sm">
            <a href="/provider/plan" class="pm-btn pm-btn--primary">اعرف باقة Gold واشترك</a>
          </p>
        </section>
      } @else {
      <p class="pm-text-muted pm-mt-sm">
        الفترة: من {{ day(d.fromDate) }} إلى {{ day(d.toDate) }}
      </p>
      @if (d.isReadOnlyHistory) {
        <p class="pm-alert">
          سجل للقراءة فقط: انتهت باقة Gold، وهذه الأرقام محفوظة من الفترة السابقة. لا تُحتسب إحصائيات جديدة
          حتى تجديد الاشتراك.
        </p>
      }
      <div class="pm-admin-stats pm-admin-stats--six">
        @for (metric of d.metrics; track metric.metric) {
          <article class="pm-admin-stat">
            <span class="pm-admin-stat__label">{{ metric.metricNameAr }}</span>
            <strong class="pm-admin-stat__value tabular-nums">
              {{ range() === '7' ? metric.last7Days : range() === '30' ? metric.last30Days : metric.lifetime }}
            </strong>
            <span class="pm-admin-stat__hint tabular-nums">الإجمالي منذ البداية {{ metric.lifetime }}</span>
          </article>
        }
      </div>
      <div class="pm-admin-stats pm-admin-stats--six pm-mt-sm">
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">التعليقات</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.commentsCount }}</strong>
          <span class="pm-admin-stat__hint">ما كتبه الطلاب على ملف المنشأة</span>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">المقالات</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.articlesCount }}</strong>
          <span class="pm-admin-stat__hint">مقالات المنشأة بكل حالاتها</span>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">الترويجات</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.promotedCount }}</strong>
          <span class="pm-admin-stat__hint">تدريبات مروّجة الآن</span>
        </article>
      </div>
      <p class="pm-text-muted pm-mt-sm">
        الأرقام من داخل PractiMed فقط: مشاهدات صفحة المنشأة والأجهزة والتدريب، ونقرات زر الهاتف وواتساب.
        نقرة الزر ليست دليلاً على مكالمة أو تعاقد، والزائر يُحسب مرة واحدة يومياً لكل مؤشر.
        تُحفظ التفاصيل اليومية حتى ١٢ شهراً، والإجمالي محفوظ دائماً.
      </p>
      }
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class ProviderAnalyticsComponent implements OnInit {
  /** The period is shown as the two ends the API counted between, in the reader's own date shape. */
  day(value: string): string {
    return serverMoment(value).toLocaleDateString(uiDateLocale());
  }

  private readonly api = inject(ProviderApiService);
  readonly data = signal<ProviderAnalytics | null>(null);
  readonly range = signal<'7' | '30' | 'all'>('7');
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load('7');
  }

  load(range: '7' | '30' | 'all'): void {
    this.range.set(range);
    this.api.getAnalytics(range).subscribe({
      next: (value) => this.data.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }
}
