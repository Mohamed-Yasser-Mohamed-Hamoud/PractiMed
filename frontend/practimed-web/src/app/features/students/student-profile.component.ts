import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { StudentApiService } from '../../core/student/student-api.service';
import { academicYearLabel, StudentProfile } from '../../core/student/student.models';
import { ReviewsSectionComponent } from '../../shared/components/reviews/reviews-section.component';

/**
 * One student's profile as another signed-in account reads it: name, university, year and the
 * comments received. Email and mobile are not part of the API response, so they cannot leak here.
 */
@Component({
  selector: 'app-public-student-profile',
  standalone: true,
  imports: [RouterLink, ReviewsSectionComponent],
  template: `
    <div class="pm-container pm-detail">
      @if (loading()) {
        <p class="pm-muted">جارٍ تحميل ملف الطالب…</p>
      } @else if (needsSignIn()) {
        <h1 class="pm-page-title">سجّل الدخول لعرض ملف الطالب</h1>
        <p class="pm-muted">ملفات الطلاب متاحة لحساب مسجّل فقط.</p>
        <div class="pm-actions pm-mt">
          <a routerLink="/student/login" class="pm-btn pm-btn--primary">دخول الطلاب</a>
          <a routerLink="/provider/login" class="pm-btn pm-btn--outline">دخول مقدمي الخدمة</a>
        </div>
      } @else if (notFound()) {
        <h1 class="pm-page-title">ملف الطالب غير موجود</h1>
        <p class="pm-muted">ربما حُذف الحساب أو أن الرابط غير صحيح.</p>
        <a routerLink="/provider/student-reviews" class="pm-btn pm-btn--outline pm-mt">رجوع إلى تقييم الطلاب</a>
      } @else if (profile(); as student) {
        <h1 class="pm-page-title">{{ student.fullName }}</h1>
        <section class="pm-card">
          <dl class="pm-facts">
            <div>
              <dt>الجامعة</dt>
              <dd>{{ student.university }}</dd>
            </div>
            <div>
              <dt>السنة الدراسية</dt>
              <dd>{{ yearLabel(student.academicYear) }}</dd>
            </div>
            <div>
              <dt>متوسط التقييم</dt>
              <dd>
                @if (student.averageRating !== null) {
                  <strong>{{ student.averageRating }} من ٥</strong>
                  <span class="pm-muted"> · {{ student.reviewCount }} تعليق</span>
                } @else {
                  <span class="pm-muted">لا يوجد تقييم بعد</span>
                }
              </dd>
            </div>
          </dl>
        </section>

        <div class="pm-mt">
          <app-reviews-section title="تعليقات المنشآت على هذا الطالب" targetType="Student" [targetId]="student.userId" />
        </div>
      }
    </div>
  `,
  styles: [
    `
      .pm-detail {
        padding-block: var(--pm-gutter-lg);
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-md);
      }
    `
  ]
})
export class PublicStudentProfileComponent {
  private readonly api = inject(StudentApiService);
  private readonly route = inject(ActivatedRoute);

  readonly profile = signal<StudentProfile | null>(null);
  readonly loading = signal(true);
  readonly notFound = signal(false);
  readonly needsSignIn = signal(false);

  constructor() {
    this.route.paramMap.subscribe((params) => {
      const id = Number(params.get('id'));
      if (!Number.isFinite(id) || id <= 0) {
        this.notFound.set(true);
        this.loading.set(false);
        return;
      }

      this.loading.set(true);
      this.notFound.set(false);
      this.api.getProfile(id).subscribe({
        next: (profile) => {
          this.profile.set(profile);
          this.loading.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.loading.set(false);
          this.needsSignIn.set(error.status === 401);
          this.notFound.set(error.status === 404);
        }
      });
    });
  }

  yearLabel(year: number): string {
    return academicYearLabel(year);
  }
}
