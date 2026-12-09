import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { StudentApiService } from '../../core/student/student-api.service';
import { academicYearLabel, StudentListItem } from '../../core/student/student.models';
import { ReviewsSectionComponent } from '../../shared/components/reviews/reviews-section.component';
import { MyReviewsComponent } from '../../shared/components/reviews/my-reviews.component';

/**
 * تقييم الطلاب: the facility picks a student, then rates and comments on that student's profile.
 * The same comment endpoints serve every signed-in account, so this screen is only a picker in front
 * of them; the rules (any account may comment, only the author may edit) live on the server.
 */
@Component({
  selector: 'app-provider-student-reviews',
  standalone: true,
  imports: [RouterLink, ReviewsSectionComponent, MyReviewsComponent],
  template: `
    <h1 class="pm-page-title">تقييم الطلاب</h1>
    <p class="pm-muted">
      ابحث عن الطالب الذي تعاملت معه، ثم اترك له تقييماً من ١ إلى ٥ وملاحظة. تقييمك يظهر في ملفه،
      ويمكنك تعديله أو حذفه في أي وقت. لا يمكنك تعديل تقييم كتبته منشأة أخرى.
    </p>

    <section class="pm-card pm-mt">
      <h2 class="pm-card__title">اختر الطالب</h2>
      <div class="pm-search">
        <label class="pm-field">
          <span>ابحث بالاسم أو الجامعة</span>
          <input
            type="search"
            [value]="query()"
            (input)="query.set($any($event.target).value)"
            (keyup.enter)="search()"
            placeholder="مثال: سارة، جامعة المنصورة" />
        </label>
        <button type="button" class="pm-btn pm-btn--primary" [disabled]="loading()" (click)="search()">
          {{ loading() ? 'جارٍ البحث…' : 'بحث' }}
        </button>
      </div>

      @if (error()) {
        <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
      }

      @if (!loading() && students().length === 0) {
        <p class="pm-muted pm-mt">لا يوجد طالب مطابق. جرّب اسماً آخر.</p>
      } @else if (students().length > 0) {
        <div class="pm-table-wrap pm-mt">
          <table class="pm-table">
            <thead>
              <tr>
                <th scope="col">الطالب</th>
                <th scope="col">الجامعة</th>
                <th scope="col">السنة</th>
                <th scope="col">التقييم</th>
                <th scope="col"></th>
              </tr>
            </thead>
            <tbody>
              @for (student of students(); track student.userId) {
                <tr [class.is-selected]="selectedId() === student.userId">
                  <td>{{ student.fullName }}</td>
                  <td>{{ student.university }}</td>
                  <td>{{ yearLabel(student.academicYear) }}</td>
                  <td>
                    @if (student.averageRating !== null) {
                      {{ student.averageRating }} / ٥
                      <span class="pm-muted">({{ student.reviewCount }})</span>
                    } @else {
                      <span class="pm-muted">—</span>
                    }
                  </td>
                  <td class="pm-table__actions">
                    <button type="button" class="pm-btn pm-btn--outline" (click)="select(student)">
                      {{ selectedId() === student.userId ? 'محدَّد' : 'تقييم' }}
                    </button>
                    <a class="pm-btn pm-btn--ghost" [routerLink]="['/students', student.userId]">الملف</a>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>

    @if (selected(); as student) {
      <div class="pm-mt">
        <app-reviews-section
          [title]="'تقييمك للطالب: ' + student.fullName"
          targetType="Student"
          [targetId]="student.userId"
          (changed)="search()" />
      </div>
    }

    <div class="pm-mt">
      <app-my-reviews
        targetType="Student"
        title="تقييماتك للطلاب"
        emptyText="لم تكتب تقييماً لأي طالب بعد." />
    </div>
  `,
  styles: [
    `
      .pm-search {
        display: flex;
        align-items: flex-end;
        gap: var(--pm-gutter-sm);
        flex-wrap: wrap;
      }

      .pm-search .pm-field {
        flex: 1 1 240px;
      }

      .pm-table tr.is-selected {
        background: var(--pm-surface-container-low);
      }
    `
  ]
})
export class ProviderStudentReviewsComponent {
  private readonly api = inject(StudentApiService);

  readonly query = signal('');
  readonly students = signal<StudentListItem[]>([]);
  readonly selected = signal<StudentListItem | null>(null);
  readonly selectedId = signal<number | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  constructor() {
    this.search();
  }

  yearLabel(year: number): string {
    return academicYearLabel(year);
  }

  search(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.list(this.query(), 1, 20).subscribe({
      next: (page) => {
        this.students.set(page.items);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.error.set('تعذّر تحميل قائمة الطلاب الآن. أعد المحاولة بعد قليل.');
      }
    });
  }

  select(student: StudentListItem): void {
    this.selected.set(student);
    this.selectedId.set(student.userId);
  }
}
