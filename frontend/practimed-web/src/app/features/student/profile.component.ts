import { Component, inject } from '@angular/core';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { academicYearLabel } from '../../core/student/student.models';
import { ChangePasswordCardComponent } from '../../shared/components/change-password/change-password-card.component';
import { ReviewsSectionComponent } from '../../shared/components/reviews/reviews-section.component';

/** The student's own page: their details, their average score, and every comment they received. */
@Component({
  selector: 'app-student-profile',
  standalone: true,
  imports: [ReviewsSectionComponent, ChangePasswordCardComponent],
  template: `
    <h1 class="pm-page-title">ملفي</h1>

    @if (auth.me(); as me) {
      <section class="pm-card">
        <dl class="pm-facts">
          <div>
            <dt>الاسم</dt>
            <dd>{{ me.fullName }}</dd>
          </div>
          <div>
            <dt>البريد الإلكتروني</dt>
            <dd dir="ltr">{{ me.email }}</dd>
          </div>
          <div>
            <dt>رقم الموبايل</dt>
            <dd dir="ltr">{{ me.phoneNumber || '—' }}</dd>
          </div>
          <div>
            <dt>الجامعة</dt>
            <dd>{{ me.university }}</dd>
          </div>
          <div>
            <dt>السنة الدراسية</dt>
            <dd>{{ yearLabel(me.academicYear) }}</dd>
          </div>
          <div>
            <dt>متوسط التقييم</dt>
            <dd>
              @if (me.averageRating !== null) {
                <strong>{{ me.averageRating }} من ٥</strong>
                <span class="pm-muted"> · {{ me.reviewCount }} تعليق</span>
              } @else {
                <span class="pm-muted">لا يوجد تقييم بعد</span>
              }
            </dd>
          </div>
        </dl>
        <p class="pm-muted pm-mt">
          بياناتك هذه لا تظهر لأي حساب آخر: المنشآت ترى اسمك وجامعتك وسنتك الدراسية فقط.
        </p>
      </section>

      <div class="pm-mt">
        <app-change-password [change]="changePassword" />
      </div>

      <div class="pm-mt">
        <app-reviews-section
          title="التقييمات والتعليقات التي وصلتك"
          targetType="Student"
          [targetId]="me.userId"
          [readOnly]="true" />
      </div>
    } @else {
      <p class="pm-muted">جارٍ التحميل…</p>
    }
  `
})
export class StudentProfileComponent {
  readonly changePassword = (current: string, next: string) => this.auth.changePassword(current, next);

  readonly auth = inject(StudentAuthService);

  yearLabel(year: number): string {
    return academicYearLabel(year);
  }
}
