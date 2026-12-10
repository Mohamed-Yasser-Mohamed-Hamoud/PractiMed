import { Component, computed, inject, signal } from '@angular/core';
import { ReviewsSectionComponent } from '../../shared/components/reviews/reviews-section.component';
import { SessionService } from '../../core/session/session.service';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ReviewTargetType } from '../../core/student/student.models';

/**
 * التعليقات: every comment and rating another account left on this account's own profile. It reads
 * the feedback system that already exists, so nothing is stored twice: a facility shows the comments
 * on its facility profile, a student the comments on their student profile, newest first.
 */
@Component({
  selector: 'app-feedback',
  standalone: true,
  imports: [ReviewsSectionComponent],
  template: `
    <section class="pm-container pm-section">
      <h1 class="pm-page-title">التعليقات</h1>
      <p class="pm-muted">
        كل تعليق أو تقييم كتبه حساب آخر على ملفك، الأحدث أولاً. لا يظهر هنا إلا ما يخص حسابك.
      </p>

      @if (target(); as t) {
        <app-reviews-section [targetType]="t.type" [targetId]="t.id" [readOnly]="true" [title]="t.title" />
      } @else if (!loading()) {
        <p class="pm-muted">لا توجد تعليقات بعد.</p>
      }
    </section>
  `
})
export class FeedbackComponent {
  private readonly session = inject(SessionService);
  private readonly providerApi = inject(ProviderApiService);

  readonly loading = signal(true);
  private readonly facilityId = signal<number | null>(null);

  readonly target = computed<{ type: ReviewTargetType; id: number; title: string } | null>(() => {
    const who = this.session.user();
    if (who?.role === 'Student') {
      return { type: 'Student' as ReviewTargetType, id: who.userId, title: 'تعليقات على ملفك الطلابي' };
    }
    const id = this.facilityId();
    if (who?.role === 'Provider' && id) {
      return { type: 'Facility' as ReviewTargetType, id, title: 'تعليقات على ملف المنشأة' };
    }
    return null;
  });

  constructor() {
    this.session.load().subscribe({
      next: (who) => {
        if (who?.role !== 'Provider') {
          this.loading.set(false);
          return;
        }
        this.providerApi.getFacility().subscribe({
          next: (facility) => {
            this.facilityId.set(facility.id);
            this.loading.set(false);
          },
          error: () => this.loading.set(false)
        });
      },
      error: () => this.loading.set(false)
    });
  }
}
