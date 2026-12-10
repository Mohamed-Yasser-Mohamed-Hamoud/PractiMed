import { HttpErrorResponse } from '@angular/common/http';
import { Component, effect, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ReviewsService } from '../../../core/student/student-api.service';
import { Review, ReviewTargetType } from '../../../core/student/student.models';
import { SessionService } from '../../../core/session/session.service';
import { uiDateLocale } from '../../../core/services/language.service';

/**
 * The comments and ratings on one profile. Any signed-in account can add one, as many times as it
 * likes; the author can edit or remove their own, and nobody can touch anyone else's. Read-only mode
 * shows the same list without the form, for a page that must not invite a comment.
 */
@Component({
  selector: 'app-reviews-section',
  imports: [RouterLink],
  template: `
    <section class="pm-card pm-reviews">
      <div class="pm-reviews__head">
        <div>
          <h2 class="pm-card__title">
            {{ title() }}
            <span class="pm-badge pm-badge--neutral">{{ count() }}</span>
          </h2>
          @if (count() > 0) {
            <p class="pm-reviews__summary">
              <span class="pm-reviews__score">{{ average() }}</span>
              <span class="pm-muted">من ٥ · {{ count() }} تعليق</span>
            </p>
          } @else {
            <p class="pm-muted">لا توجد تعليقات بعد.</p>
          }
        </div>
        @if (average() !== null) {
          <div class="pm-reviews__stars" [attr.aria-label]="'متوسط التقييم ' + average() + ' من ٥'">
            @for (star of starSlots; track star) {
              <span class="material-symbols-outlined" [class.is-filled]="star <= (average() ?? 0)" aria-hidden="true">
                star
              </span>
            }
          </div>
        }
      </div>

      @if (!readOnly()) {
        @if (session.signedIn()) {
          <div class="pm-reviews__form">
            <p class="pm-reviews__form-title">أضف تعليقك</p>
            <p class="pm-muted pm-reviews__hint">
              أي حساب مسجّل يمكنه التعليق، ويمكنك التعليق أكثر من مرة. لا يمكنك تعديل تعليق كتبه غيرك.
            </p>
            <div class="pm-reviews__form-row">
              <label class="pm-field">
                <span>التقييم</span>
                <select
                  [value]="rating() ?? ''"
                  (change)="rating.set(pickRating($any($event.target).value))">
                  <option value="">بدون تقييم</option>
                  <option value="5">٥ — ممتاز</option>
                  <option value="4">٤ — جيد جداً</option>
                  <option value="3">٣ — جيد</option>
                  <option value="2">٢ — مقبول</option>
                  <option value="1">١ — ضعيف</option>
                </select>
              </label>
            </div>
            <label class="pm-field">
              <span>التعليق</span>
              <textarea
                rows="3"
                maxlength="1000"
                [value]="note()"
                (input)="note.set($any($event.target).value)"
                placeholder="اكتب ملاحظتك هنا…"></textarea>
            </label>
            @if (error()) {
              <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
            }
            <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy()" (click)="submit()">
              {{ busy() ? 'جارٍ الإرسال…' : 'إرسال التعليق' }}
            </button>
          </div>
        } @else {
          <p class="pm-reviews__signin">
            <a routerLink="/student/login">سجّل الدخول كطالب</a>
            أو
            <a routerLink="/provider/login">كمقدم خدمة</a>
            لتضيف تعليقاً.
          </p>
        }
      }

      @if (loading()) {
        <p class="pm-muted">جارٍ تحميل التعليقات…</p>
      } @else if (loadError()) {
        <p class="pm-alert pm-alert--error" role="alert">{{ loadError() }}</p>
      } @else if (reviews().length === 0) {
        <p class="pm-muted">{{ emptyText() }}</p>
      } @else {
        <ul class="pm-reviews__list">
          @for (review of reviews(); track review.id) {
            <li class="pm-reviews__item">
              <div class="pm-reviews__item-head">
                <div>
                  <p class="pm-reviews__author">
                    {{ review.authorName }}
                    @if (review.isDemo) {
                      <span class="pm-badge pm-badge--demo">تعليق تجريبي</span>
                    }
                  </p>
                  <p class="pm-muted pm-reviews__meta">
                    {{ review.authorFacilityName || (review.authorRole === 'Student' ? 'طالب' : 'مقدم خدمة') }}
                    · {{ formatDate(review.createdAt) }}
                    @if (review.updatedAt) {
                      · معدّل
                    }
                  </p>
                </div>
                @if (review.rating) {
                  <div class="pm-reviews__stars" [attr.aria-label]="'تقييم ' + review.rating + ' من ٥'">
                    @for (star of starSlots; track star) {
                      <span class="material-symbols-outlined" [class.is-filled]="star <= (review.rating ?? 0)" aria-hidden="true">
                        star
                      </span>
                    }
                  </div>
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
                <div class="pm-reviews__actions">
                  <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy()" (click)="saveEdit(review.id)">
                    حفظ التعديل
                  </button>
                  <button type="button" class="pm-btn pm-btn--outline" [disabled]="busy()" (click)="cancelEdit()">
                    إلغاء
                  </button>
                </div>
              } @else {
                <p class="pm-reviews__note">{{ review.note }}</p>
                @if (review.canEdit) {
                  <div class="pm-reviews__actions">
                    <button type="button" class="pm-btn pm-btn--outline" (click)="startEdit(review)">تعديل</button>
                    <button type="button" class="pm-btn pm-btn--outline" [disabled]="busy()" (click)="remove(review)">
                      حذف
                    </button>
                  </div>
                }
              }
            </li>
          }
        </ul>
      }
    </section>
  `,
  styles: [
    `
      .pm-reviews__head {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: var(--pm-gutter-md);
        flex-wrap: wrap;
      }

      .pm-reviews__summary {
        display: flex;
        align-items: baseline;
        gap: 6px;
        margin: 0;
      }

      .pm-reviews__score {
        font-size: 24px;
        font-weight: 700;
        color: var(--pm-primary);
      }

      .pm-reviews__stars {
        display: inline-flex;
        gap: 2px;
        color: var(--pm-outline);
      }

      .pm-reviews__stars .is-filled {
        color: #b8860b;
        font-variation-settings: 'FILL' 1;
      }

      .pm-reviews__form {
        margin-top: var(--pm-gutter-md);
        padding: var(--pm-gutter-md);
        border-radius: var(--pm-radius-md);
        background: var(--pm-surface-container-low);
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-sm);
      }

      .pm-reviews__form-title {
        margin: 0;
        font-weight: 700;
      }

      .pm-reviews__hint {
        margin: 0;
        font-size: 13px;
      }

      .pm-reviews__form-row {
        max-width: 220px;
      }

      .pm-reviews__signin {
        margin: var(--pm-gutter-md) 0 0;
      }

      .pm-reviews__list {
        list-style: none;
        margin: var(--pm-gutter-md) 0 0;
        padding: 0;
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-md);
      }

      .pm-reviews__item {
        border-top: 1px solid var(--pm-outline-variant);
        padding-top: var(--pm-gutter-md);
        display: flex;
        flex-direction: column;
        gap: 6px;
      }

      .pm-reviews__item-head {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: var(--pm-gutter-sm);
      }

      .pm-reviews__author {
        margin: 0;
        font-weight: 600;
      }

      .pm-reviews__meta {
        margin: 0;
        font-size: 12px;
      }

      .pm-reviews__note {
        margin: 0;
        white-space: pre-line;
      }

      .pm-reviews__actions {
        display: flex;
        gap: var(--pm-gutter-sm);
      }
    `
  ]
})
export class ReviewsSectionComponent {
  private readonly reviewsApi = inject(ReviewsService);
  readonly session = inject(SessionService);

  readonly targetType = input.required<ReviewTargetType>();
  readonly targetId = input.required<number>();
  readonly title = input('التعليقات والتقييمات');
  readonly emptyText = input('كن أول من يعلّق على هذا الملف.');
  readOnly = input(false);

  /** Fires after this account added, edited or removed a comment, so the page can refresh its counts. */
  readonly changed = output<void>();

  readonly starSlots = [1, 2, 3, 4, 5];
  readonly reviews = signal<Review[]>([]);
  readonly average = signal<number | null>(null);
  readonly count = signal(0);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly loadError = signal<string | null>(null);

  readonly note = signal('');
  readonly rating = signal<number | null>(5);

  readonly editingId = signal<number | null>(null);
  readonly editNote = signal('');
  readonly editRating = signal<number | null>(null);

  private lastLoadedKey = '';

  constructor() {
    this.session.load().subscribe();

    effect(() => {
      const key = `${this.targetType()}:${this.targetId()}`;
      if (key === this.lastLoadedKey) {
        return;
      }
      this.lastLoadedKey = key;
      this.reload();
    });
  }

  pickRating(value: string): number | null {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed >= 1 && parsed <= 5 ? parsed : null;
  }

  formatDate(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale(), { year: 'numeric', month: 'long', day: 'numeric' });
  }

  reload(): void {
    this.loading.set(true);
    this.loadError.set(null);

    const request =
      this.targetType() === 'Student'
        ? this.reviewsApi.forStudent(this.targetId())
        : this.reviewsApi.forFacility(this.targetId());

    request.subscribe({
      next: (payload) => {
        this.reviews.set(payload.reviews);
        this.average.set(payload.averageRating);
        this.count.set(payload.reviewCount);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.loadError.set('تعذّر تحميل التعليقات الآن. أعد المحاولة بعد قليل.');
      }
    });
  }

  submit(): void {
    if (this.busy()) {
      return;
    }

    const note = this.note().trim();
    if (note.length < 2) {
      this.error.set('اكتب تعليقاً من حرفين على الأقل.');
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.reviewsApi
      .create({ targetType: this.targetType(), targetId: this.targetId(), rating: this.rating(), note })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.note.set('');
          this.reload();
          this.changed.emit();
        },
        error: (response: HttpErrorResponse) => {
          this.busy.set(false);
          this.error.set(
            response.status === 401
              ? 'انتهت الجلسة. سجّل الدخول من جديد.'
              : 'تعذّر إرسال التعليق. راجع النص وحاول مرة أخرى.'
          );
        }
      });
  }

  startEdit(review: Review): void {
    this.editingId.set(review.id);
    this.editNote.set(review.note);
    this.editRating.set(review.rating);
    this.error.set(null);
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  saveEdit(id: number): void {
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
        this.reload();
        this.changed.emit();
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
        this.reload();
        this.changed.emit();
      },
      error: () => {
        this.busy.set(false);
        this.error.set('تعذّر حذف التعليق. أعد المحاولة.');
      }
    });
  }
}
