import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ImageStatus, ProviderFacilityDetail } from '../../core/provider/provider.models';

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
            {{ f.approvalStatus === 'Approved' ? 'معتمدة وظاهرة للزوار' : 'قيد المراجعة — لا تظهر للزوار بعد' }}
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

    @if (images(); as status) {
      <section class="pm-card pm-mt">
        <h2 class="pm-card__title">تخزين الصور</h2>
        <p class="pm-muted">
          {{ status.writable ? 'مجلد التخزين جاهز على الخادم.' : 'تنبيه: مجلد التخزين غير قابل للكتابة على الخادم.' }}
          <span dir="ltr">({{ status.store }})</span>
        </p>
      </section>
    }
  `
})
export class ProviderDashboardComponent {
  private readonly api = inject(ProviderApiService);

  readonly facility = signal<ProviderFacilityDetail | null>(null);
  readonly images = signal<ImageStatus | null>(null);

  constructor() {
    this.api.getFacility().subscribe({
      next: (facility) => this.facility.set(facility),
      error: () => this.facility.set(null)
    });
    this.api.imageStatus().subscribe({
      next: (status) => this.images.set(status),
      error: () => this.images.set(null)
    });
  }
}
