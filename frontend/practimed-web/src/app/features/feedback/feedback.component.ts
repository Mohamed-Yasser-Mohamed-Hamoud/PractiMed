import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SessionService } from '../../core/session/session.service';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ReviewsService } from '../../core/student/student-api.service';
import { Review, ReviewTargetType } from '../../core/student/student.models';
import { uiDateLocale } from '../../core/services/language.service';

type FeedbackTab = 'received' | 'written';

/**
 * التعليقات: both directions of the feedback system, one tab each. «جاتلي» is what other accounts
 * left on this profile; «كتبتها» is what this account wrote elsewhere, with a link to each one and
 * the author's own edit and delete. Each tab keeps its own list and its own page size, so a long
 * history never pushes the other tab down the page.
 */
@Component({
  selector: 'app-feedback',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="pm-container pm-section" [class.pm-gold-portal]="goldAccent()">
      <h1 class="pm-page-title">التعليقات</h1>
      <p class="pm-muted">
        تعليقاتك في تبويبين: اللي جاتلك على ملفك، واللي كتبتها على ملفات غيرك. كل تبويب بيحمّل لوحده.
      </p>

      <div class="pm-fb-tabs" role="tablist">
        <button
          type="button"
          role="tab"
          class="pm-fb-tab"
          [class.is-active]="tab() === 'received'"
          [attr.aria-selected]="tab() === 'received'"
          (click)="tab.set('received')">
          جاتلي
          <span class="pm-badge">{{ received().length }}</span>
        </button>
        <button
          type="button"
          role="tab"
          class="pm-fb-tab"
          [class.is-active]="tab() === 'written'"
          [attr.aria-selected]="tab() === 'written'"
          (click)="tab.set('written')">
          كتبتها
          <span class="pm-badge">{{ written().length }}</span>
        </button>
      </div>

      @if (tab() === 'received') {
        <section class="pm-card pm-fb-panel" role="tabpanel">
          @if (loadingReceived()) {
            <p class="pm-muted">جارٍ تحميل التعليقات…</p>
          } @else if (receivedError()) {
            <p class="pm-alert pm-alert--error" role="alert">{{ receivedError() }}</p>
          } @else if (received().length === 0) {
            <p class="pm-muted">لم يصل إليك أي تعليق بعد.</p>
          } @else {
            <ul class="pm-fb-list">
              @for (review of receivedPage(); track review.id) {
                <li class="pm-fb-item">
                  <div class="pm-fb-item__head">
                    <div>
                      <p class="pm-fb-item__who">{{ review.authorName }}</p>
                      <p class="pm-muted pm-fb-item__meta">
                        {{ review.authorFacilityName || (review.authorRole === 'Student' ? 'طالب' : 'مقدم خدمة') }}
                        · {{ formatDate(review.createdAt) }}
                      </p>
                    </div>
                    @if (review.rating) {
                      <span class="pm-fb-item__rating">{{ review.rating }} / ٥</span>
                    }
                  </div>
                  <p class="pm-fb-item__note">{{ review.note }}</p>
                </li>
              }
            </ul>

            @if (received().length > receivedPage().length) {
              <button type="button" class="pm-btn pm-btn--outline pm-fb-more" (click)="showMoreReceived()">
                عرض المزيد
              </button>
            }
          }
        </section>
      } @else {
        <section class="pm-card pm-fb-panel" role="tabpanel">
          @if (loadingWritten()) {
            <p class="pm-muted">جارٍ تحميل التعليقات…</p>
          } @else if (writtenError()) {
            <p class="pm-alert pm-alert--error" role="alert">{{ writtenError() }}</p>
          } @else if (written().length === 0) {
            <p class="pm-muted">لم تكتب أي تعليق بعد.</p>
          } @else {
            <ul class="pm-fb-list">
              @for (review of writtenPage(); track review.id) {
                <li class="pm-fb-item">
                  <div class="pm-fb-item__head">
                    <div>
                      <p class="pm-fb-item__who">
                        <a [routerLink]="linkFor(review)">{{ review.targetName }}</a>
                        <span class="pm-badge pm-badge--neutral">{{ targetLabel(review) }}</span>
                      </p>
                      <p class="pm-muted pm-fb-item__meta">
                        {{ formatDate(review.createdAt) }}
                        @if (review.updatedAt) {
                          · معدّل
                        }
                      </p>
                    </div>
                    @if (review.rating) {
                      <span class="pm-fb-item__rating">{{ review.rating }} / ٥</span>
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
                    @if (writtenError()) {
                      <p class="pm-alert pm-alert--error" role="alert">{{ writtenError() }}</p>
                    }
                    <div class="pm-fb-item__actions">
                      <button type="button" class="pm-btn pm-btn--primary" [disabled]="busy()" (click)="save(review.id)">
                        حفظ التعديل
                      </button>
                      <button type="button" class="pm-btn pm-btn--outline" [disabled]="busy()" (click)="editingId.set(null)">
                        إلغاء
                      </button>
                    </div>
                  } @else {
                    <p class="pm-fb-item__note">{{ review.note }}</p>
                    <div class="pm-fb-item__actions">
                      <button type="button" class="pm-btn pm-btn--outline" (click)="startEdit(review)">تعديل</button>
                      <button type="button" class="pm-btn pm-btn--outline" [disabled]="busy()" (click)="remove(review)">
                        حذف
                      </button>
                    </div>
                  }
                </li>
              }
            </ul>

            @if (written().length > writtenPage().length) {
              <button type="button" class="pm-btn pm-btn--outline pm-fb-more" (click)="showMoreWritten()">
                عرض المزيد
              </button>
            }
          }
        </section>
      }
    </section>
  `,
  styles: [
    `
      .pm-fb-tabs {
        display: flex;
        gap: 6px;
        margin-top: var(--pm-gutter-md);
        border-bottom: 1px solid var(--pm-outline-variant);
      }

      .pm-fb-tab {
        display: inline-flex;
        align-items: center;
        gap: 8px;
        padding: 10px 18px;
        border: none;
        border-bottom: 3px solid transparent;
        background: none;
        font: inherit;
        font-weight: 600;
        color: var(--pm-on-surface-variant);
        cursor: pointer;
      }

      .pm-fb-tab.is-active {
        color: var(--pm-primary);
        border-bottom-color: var(--pm-primary);
      }

      .pm-fb-panel {
        margin-top: var(--pm-gutter-md);
      }

      .pm-fb-list {
        list-style: none;
        margin: 0;
        padding: 0;
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-md);
      }

      .pm-fb-item {
        border-top: 1px solid var(--pm-outline-variant);
        padding-top: var(--pm-gutter-md);
        display: flex;
        flex-direction: column;
        gap: 6px;
      }

      .pm-fb-item:first-child {
        border-top: none;
        padding-top: 0;
      }

      /* A Gold facility's own comment boxes carry the Gold accent. */
      .pm-gold-portal .pm-fb-item {
        background-color: #FFFCF3;
        border-top-color: #F0DCA8;
        border-inline-start: 3px solid #E8C87A;
        padding: var(--pm-gutter-md);
        border-radius: var(--pm-radius-md);
      }

      .pm-gold-portal .pm-fb-item:first-child {
        padding-top: var(--pm-gutter-md);
      }

      .pm-fb-item__head {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: var(--pm-gutter-sm);
      }

      .pm-fb-item__who {
        margin: 0;
        display: flex;
        align-items: center;
        gap: var(--pm-gutter-sm);
        font-weight: 600;
      }

      .pm-fb-item__meta {
        margin: 0;
        font-size: 12px;
      }

      .pm-fb-item__rating {
        font-weight: 700;
        color: var(--pm-primary);
        white-space: nowrap;
      }

      .pm-fb-item__note {
        margin: 0;
        white-space: pre-line;
      }

      .pm-fb-item__actions {
        display: flex;
        gap: var(--pm-gutter-sm);
      }

      .pm-fb-more {
        margin-top: var(--pm-gutter-md);
      }
    `
  ]
})
export class FeedbackComponent {
  private readonly session = inject(SessionService);
  private readonly providerApi = inject(ProviderApiService);
  private readonly reviewsApi = inject(ReviewsService);

  private static readonly pageSize = 10;

  readonly tab = signal<FeedbackTab>('received');
  /** The facility is on Gold, so its own feedback page carries the same accent as its portal. */
  readonly goldAccent = signal(false);

  readonly received = signal<Review[]>([]);
  readonly written = signal<Review[]>([]);
  readonly loadingReceived = signal(true);
  readonly loadingWritten = signal(true);
  readonly receivedError = signal<string | null>(null);
  readonly writtenError = signal<string | null>(null);

  readonly receivedLimit = signal(FeedbackComponent.pageSize);
  readonly writtenLimit = signal(FeedbackComponent.pageSize);
  readonly receivedPage = computed(() => this.received().slice(0, this.receivedLimit()));
  readonly writtenPage = computed(() => this.written().slice(0, this.writtenLimit()));

  readonly busy = signal(false);
  readonly editingId = signal<number | null>(null);
  readonly editNote = signal('');
  readonly editRating = signal<number | null>(null);

  private readonly target = signal<{ type: ReviewTargetType; id: number } | null>(null);

  constructor() {
    this.session.load().subscribe({
      next: (who) => {
        if (!who) {
          this.loadingReceived.set(false);
          this.loadingWritten.set(false);
          return;
        }

        if (who.role === 'Student') {
          this.target.set({ type: 'Student', id: who.userId });
          this.loadReceived();
        } else if (who.role === 'Provider') {
          this.providerApi.getFacility().subscribe({
            next: (facility) => {
              this.target.set({ type: 'Facility', id: facility.id });
              this.goldAccent.set(facility.isGold === true);
              this.loadReceived();
            },
            error: () => {
              this.loadingReceived.set(false);
              this.receivedError.set('تعذّر تحميل التعليقات الآن. أعد المحاولة بعد قليل.');
            }
          });
        } else {
          this.loadingReceived.set(false);
        }

        this.loadWritten();
      },
      error: () => {
        this.loadingReceived.set(false);
        this.loadingWritten.set(false);
      }
    });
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

  pickRating(value: string): number | null {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed >= 1 && parsed <= 5 ? parsed : null;
  }

  showMoreReceived(): void {
    this.receivedLimit.update((limit) => limit + FeedbackComponent.pageSize);
  }

  showMoreWritten(): void {
    this.writtenLimit.update((limit) => limit + FeedbackComponent.pageSize);
  }

  startEdit(review: Review): void {
    this.writtenError.set(null);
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
      this.writtenError.set('اكتب تعليقاً من حرفين على الأقل.');
      return;
    }

    this.busy.set(true);
    this.writtenError.set(null);
    this.reviewsApi.update(id, { rating: this.editRating(), note }).subscribe({
      next: () => {
        this.busy.set(false);
        this.editingId.set(null);
        this.loadWritten();
      },
      error: () => {
        this.busy.set(false);
        this.writtenError.set('تعذّر حفظ التعديل. أعد المحاولة.');
      }
    });
  }

  remove(review: Review): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.writtenError.set(null);
    this.reviewsApi.remove(review.id).subscribe({
      next: () => {
        this.busy.set(false);
        this.loadWritten();
      },
      error: () => {
        this.busy.set(false);
        this.writtenError.set('تعذّر حذف التعليق. أعد المحاولة.');
      }
    });
  }

  private loadReceived(): void {
    const target = this.target();
    if (!target) {
      this.loadingReceived.set(false);
      return;
    }

    this.loadingReceived.set(true);
    this.receivedError.set(null);

    const request =
      target.type === 'Student' ? this.reviewsApi.forStudent(target.id) : this.reviewsApi.forFacility(target.id);

    request.subscribe({
      next: (payload) => {
        this.received.set(payload.reviews);
        this.loadingReceived.set(false);
      },
      error: () => {
        this.loadingReceived.set(false);
        this.receivedError.set('تعذّر تحميل التعليقات الآن. أعد المحاولة بعد قليل.');
      }
    });
  }

  private loadWritten(): void {
    this.loadingWritten.set(true);
    this.writtenError.set(null);

    this.reviewsApi.mine().subscribe({
      next: (reviews) => {
        // A facility writes about students; a student writes about facilities and students alike.
        const scope = this.target()?.type === 'Facility' ? reviews.filter((r) => r.targetType === 'Student') : reviews;
        this.written.set(scope);
        this.loadingWritten.set(false);
      },
      error: () => {
        this.loadingWritten.set(false);
        this.writtenError.set('تعذّر تحميل تعليقاتك الآن. أعد المحاولة بعد قليل.');
      }
    });
  }
}
