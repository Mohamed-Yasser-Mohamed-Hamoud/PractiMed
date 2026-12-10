import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ReviewsService } from '../../../core/student/student-api.service';
import { Review, ReviewTargetType } from '../../../core/student/student.models';
import { uiDateLocale } from '../../../core/services/language.service';

/**
 * The comments this account wrote, wherever it wrote them, so the author can change or remove one.
 * Filtering by target type lets the facility portal show only what it said about students.
 */
@Component({
  selector: 'app-my-reviews',
  imports: [RouterLink],
  template: `
    <section class="pm-card">
      <h2 class="pm-card__title">
        {{ title() }}
        <span class="pm-badge pm-badge--neutral">{{ visible().length }}</span>
      </h2>

      @if (loading()) {
        <p class="pm-muted">جارٍ التحميل…</p>
      } @else if (error()) {
        <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
      } @else if (visible().length === 0) {
        <p class="pm-muted">{{ emptyText() }}</p>
      } @else {
        <ul class="pm-mine">
          @for (review of visible(); track review.id) {
            <li class="pm-mine__item">
              <div class="pm-mine__head">
                <div>
                  <p class="pm-mine__target">
                    <a [routerLink]="linkFor(review)">{{ review.targetName }}</a>
                    <span class="pm-badge pm-badge--neutral">{{ targetLabel(review) }}</span>
                  </p>
                  <p class="pm-muted pm-mine__meta">
                    {{ formatDate(review.createdAt) }}
                    @if (review.updatedAt) {
                      · معدّل
                    }
                  </p>
                </div>
                @if (review.rating) {
                  <span class="pm-mine__rating">{{ review.rating }} / ٥</span>
                }
              </div>

              @if (editingId() === review.id) {
                <label class="pm-field">
                  <span>التقييم</span>
                  <select
                    [value]="editRating() ?? ''"
                    (change)="editRating.set(pickRating($any($event.target).value))">
                    <option value="">بدون تقييم</option>
                    <option value="5">٥</option>
                    <option value="4">٤</option>
                    <option value="3">٣</option>
                    <option value="2">٢</option>
                    <option value="1">١</option>
                  </select>
                </label>
                <label class="pm-field">
                  <span>التعليق</span>
                  <textarea
                    rows="3"
                    maxlength="1000"
                    [value]="editNote()"
                    (input)="editNote.set($any($event.target).value)"></textarea>
                </label>
                @if (error()) {
                  <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
                }
                <div class="pm-mine__actions">
                  <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy()" (click)="save(review.id)">
                    حفظ التعديل
                  </button>
                  <button type="button" class="pm-btn pm-btn--outline" [disabled]="busy()" (click)="editingId.set(null)">
                    إلغاء
                  </button>
                </div>
              } @else {
                <p class="pm-mine__note">{{ review.note }}</p>
                <div class="pm-mine__actions">
                  <button type="button" class="pm-btn pm-btn--outline" (click)="startEdit(review)">تعديل</button>
                  <button type="button" class="pm-btn pm-btn--outline" [disabled]="busy()" (click)="remove(review)">
                    حذف
                  </button>
                </div>
              }
            </li>
          }
        </ul>
      }
    </section>
  `,
  styles: [
    `
      .pm-mine {
        list-style: none;
        margin: 0;
        padding: 0;
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-md);
      }

      .pm-mine__item {
        border-top: 1px solid var(--pm-outline-variant);
        padding-top: var(--pm-gutter-md);
        display: flex;
        flex-direction: column;
        gap: 6px;
      }

      .pm-mine__item:first-child {
        border-top: none;
        padding-top: 0;
      }

      .pm-mine__head {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: var(--pm-gutter-sm);
      }

      .pm-mine__target {
        margin: 0;
        display: flex;
        align-items: center;
        gap: var(--pm-gutter-sm);
        font-weight: 600;
      }

      .pm-mine__meta {
        margin: 0;
        font-size: 12px;
      }

      .pm-mine__rating {
        font-weight: 700;
        color: var(--pm-primary);
        white-space: nowrap;
      }

      .pm-mine__note {
        margin: 0;
        white-space: pre-line;
      }

      .pm-mine__actions {
        display: flex;
        gap: var(--pm-gutter-sm);
      }
    `
  ]
})
export class MyReviewsComponent {
  private readonly reviewsApi = inject(ReviewsService);

  /** "All", or one target type to show only those comments. */
  readonly targetType = input<ReviewTargetType | 'All'>('All');
  readonly title = input('التعليقات التي كتبتها');
  readonly emptyText = input('لم تكتب أي تعليق بعد.');

  readonly all = signal<Review[]>([]);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  readonly editingId = signal<number | null>(null);
  readonly editNote = signal('');
  readonly editRating = signal<number | null>(null);

  readonly visible = computed(() => {
    const filter = this.targetType();
    return filter === 'All' ? this.all() : this.all().filter((review) => review.targetType === filter);
  });

  constructor() {
    this.load();
  }

  pickRating(value: string): number | null {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed >= 1 && parsed <= 5 ? parsed : null;
  }

  formatDate(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale(), { year: 'numeric', month: 'long', day: 'numeric' });
  }

  targetLabel(review: Review): string {
    return review.targetType === 'Student' ? 'ملف طالب' : 'ملف منشأة';
  }

  linkFor(review: Review): string {
    return review.targetType === 'Student' ? `/students/${review.targetId}` : `/facilities/${review.targetId}`;
  }

  load(): void {
    this.loading.set(true);
    this.reviewsApi.mine().subscribe({
      next: (reviews) => {
        this.all.set(reviews);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.error.set('تعذّر تحميل تعليقاتك الآن. أعد المحاولة بعد قليل.');
      }
    });
  }

  startEdit(review: Review): void {
    this.error.set(null);
    this.editingId.set(review.id);
    this.editNote.set(review.note);
    this.editRating.set(review.rating);
  }

  save(id: number): void {
    if (this.busy()) {
      return;
    }

    const note = this.editNote().trim();
    if (note.length < 2) {
      this.error.set('اكتب تعليقاً من حرفين على الأقل.');
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.reviewsApi.update(id, { rating: this.editRating(), note }).subscribe({
      next: () => {
        this.busy.set(false);
        this.editingId.set(null);
        this.load();
      },
      error: () => {
        this.busy.set(false);
        this.error.set('تعذّر حفظ التعديل. أعد المحاولة.');
      }
    });
  }

  remove(review: Review): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.reviewsApi.remove(review.id).subscribe({
      next: () => {
        this.busy.set(false);
        this.load();
      },
      error: () => {
        this.busy.set(false);
        this.error.set('تعذّر حذف التعليق. أعد المحاولة.');
      }
    });
  }
}
