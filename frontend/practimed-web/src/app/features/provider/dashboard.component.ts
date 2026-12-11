import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ProviderFacilityDetail } from '../../core/provider/provider.models';

@Component({
  selector: 'app-provider-dashboard',
  standalone: true,
  imports: [RouterLink],
  template: `
    <h1 class="pm-page-title">لوحة المنشأة</h1>

    @if (facility(); as f) {
      <section class="pm-card pm-status">
        <div>
          <p class="pm-status__label">حالة الاعتماد</p>
          <p class="pm-status__value" [class.pm-status__value--pending]="f.approvalStatus !== 'Approved'">
            {{ f.approvalStatus === 'Approved' ? 'ظاهرة للزوار' : 'موقوفة عن الزوار — تواصل مع الإدارة' }}
          </p>
        </div>
        <div class="pm-status__meta">
          <span>{{ f.facilityTypeNameAr }}</span>
          <span>{{ f.governorateNameAr }} — {{ f.cityArea }}</span>
        </div>
      </section>

      <div class="pm-grid pm-grid--3 pm-mt">
        <a class="pm-card pm-tile" routerLink="/provider/equipment">
          <span class="material-symbols-outlined" aria-hidden="true">precision_manufacturing</span>
          <strong>{{ f.equipmentCount }}</strong>
          <span>جهاز مسجّل</span>
        </a>
        <a class="pm-card pm-tile" routerLink="/provider/training">
          <span class="material-symbols-outlined" aria-hidden="true">school</span>
          <strong>{{ f.trainingCount }}</strong>
          <span>فرصة تدريب</span>
        </a>
        <a class="pm-card pm-tile" routerLink="/provider/facility">
          <span class="material-symbols-outlined" aria-hidden="true">apartment</span>
          <strong>{{ f.specialties.length }}</strong>
          <span>تخصص معلن</span>
        </a>
      </div>

      @if (!f.isGold) {
        <section class="pm-card pm-mt">
          <h2 class="pm-card__title">مميزات باقة Gold</h2>
          <p class="pm-muted">
            دي إضافات بتفتحها باقة Gold. مش مفعّلة على باقتك دلوقتي، وكل حاجة عندك شغالة زي ما هي.
          </p>
          <div class="pm-grid pm-grid--3 pm-mt">
            @for (perk of goldPerks; track perk.title) {
              <article class="pm-card pm-locked">
                <span class="material-symbols-outlined" aria-hidden="true">{{ perk.icon }}</span>
                <strong class="pm-locked__title">{{ perk.title }}</strong>
                <span class="pm-muted">{{ perk.detail }}</span>
                <span class="pm-badge pm-badge--gold">متاح في Gold</span>
              </article>
            }
          </div>
          <div class="pm-actions pm-mt">
            <a class="pm-btn pm-btn--primary" routerLink="/provider/plan">اعرف تفاصيل Gold ورقّي باقتك</a>
          </div>
        </section>
      }

      <section class="pm-card pm-mt">
        <h2 class="pm-card__title">التخصصات المعلنة</h2>
        <div class="pm-chips">
          @for (specialty of f.specialties; track specialty.id) {
            <span class="pm-chip pm-chip--static">{{ specialty.nameAr }}</span>
          }
        </div>
      </section>
    } @else {
      <p class="pm-muted">جارٍ تحميل بيانات المنشأة…</p>
    }

    @if (uploadsUnavailable()) {
      <p class="pm-alert pm-alert--error pm-mt" role="status">
        رفع الصور غير متاح حالياً. حاول مرة أخرى بعد قليل.
      </p>
    }
  `
})
export class ProviderDashboardComponent {
  /**
   * What Gold adds, listed on a Free dashboard so the facility can see what it is missing. Nothing
   * inside these cards is filled in: a locked card shows what the feature gives, never a number.
   */
  readonly goldPerks = [
    { icon: 'insights', title: 'الإحصائيات', detail: 'مشاهدات ملفك وأجهزتك وتدريبك، ونقرات التواصل.' },
    { icon: 'auto_awesome', title: 'القسم الإضافي في الملف', detail: 'مساحة «ما يميز هذه المنشأة» في صفحة معملك.' },
    { icon: 'workspace_premium', title: 'شارة Gold', detail: 'شارة على ملفك، منفصلة عن شارة الاعتماد.' },
    { icon: 'trending_up', title: 'الظهور المميز', detail: 'موضعان في أول صفحة نتائج، بعلامة «إعلان».' },
    { icon: 'article', title: 'المقالات', detail: 'تنشر مقالات على المنصة، بمراجعة إدارية قبل النشر.' },
    { icon: 'school', title: 'ترويج التدريبات', detail: 'حتى ٣ تدريبات تظهر أولاً في نتائج البحث.' }
  ];

  private readonly api = inject(ProviderApiService);

  readonly facility = signal<ProviderFacilityDetail | null>(null);
  /** Only a failed probe is worth showing; a working one is not the provider's business. */
  readonly uploadsUnavailable = signal(false);

  constructor() {
    this.api.getFacility().subscribe({
      next: (facility) => this.facility.set(facility),
      error: () => this.facility.set(null)
    });
    this.api.imageStatus().subscribe({
      next: (status) => this.uploadsUnavailable.set(!status.writable),
      error: () => this.uploadsUnavailable.set(false)
    });
  }
}
