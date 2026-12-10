import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ProviderArticle } from '../../core/provider/provider.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { PublicArticle } from '../../core/models/practimed.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** Gold articles: writing one publishes it at once, and an edit republishes it. */
@Component({
  selector: 'app-provider-articles',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">المقالات</h1>
      @if (isGold()) {
        <button type="button" class="pm-btn pm-btn--primary" (click)="startCreate()">مقال جديد</button>
      }
    </div>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert">{{ notice() }}</p> }

    @if (!ready()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    } @else {
      @if (!isGold()) {
        <div class="pm-alert pm-articles-gold">
          <p>
            @if (hadGold()) {
              سجل للقراءة فقط: انتهت باقة Gold، ومقالاتك المنشورة تبقى ظاهرة للزوار والطلاب كما هي.
              لا يمكن كتابة مقال جديد أو تعديل مقال أو حذفه حتى تجديد الاشتراك.
            } @else {
              الكتابة متاحة في باقة Gold: تقدر تقرأ مقالات منشأتك ومقالات المنشآت التانية هنا،
              وكتابة مقال جديد أو تعديل مقال تحتاج باقة Gold.
            }
          </p>
          <p class="pm-mt-sm">
            <a href="/provider/plan" class="pm-btn pm-btn--primary">اعرف باقة Gold واشترك</a>
          </p>
        </div>
      }

      <div class="pm-actions pm-mt-sm" role="tablist" aria-label="أقسام المقالات">
        <button type="button" role="tab" class="pm-btn"
          [class.pm-btn--primary]="tab() === 'own'" [class.pm-btn--outline]="tab() !== 'own'"
          [attr.aria-selected]="tab() === 'own'" (click)="tab.set('own')">مقالاتي</button>
        <button type="button" role="tab" class="pm-btn"
          [class.pm-btn--primary]="tab() === 'others'" [class.pm-btn--outline]="tab() !== 'others'"
          [attr.aria-selected]="tab() === 'others'" (click)="tab.set('others')">مقالات المنشآت التانية</button>
      </div>

      @if (tab() === 'own') {
        @if (editing() && isGold()) {
          <form class="pm-card pm-card--pad" [formGroup]="form" (ngSubmit)="save()">
            <h2 class="pm-card__title">{{ currentId() ? 'تعديل مقال' : 'مقال جديد' }}</h2>
            <div class="pm-admin-form">
              <label class="pm-field pm-field--full">
                <span>العنوان</span>
                <input type="text" formControlName="titleAr" maxlength="200" />
                <small class="pm-field__hint">مطلوب · من ٥ إلى ٢٠٠ حرف</small>
              </label>
              <label class="pm-field pm-field--full">
                <span>الملخص</span>
                <textarea rows="2" formControlName="summaryAr" maxlength="400"></textarea>
                <small class="pm-field__hint">مطلوب · من ٢٠ إلى ٤٠٠ حرف</small>
              </label>
              <label class="pm-field pm-field--full">
                <span>النص (بدون HTML)</span>
                <textarea rows="10" formControlName="bodyAr" maxlength="20000"></textarea>
                <small class="pm-field__hint">مطلوب · ١٠٠ حرف على الأقل</small>
              </label>
            </div>
            <div class="pm-actions">
              <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy() || form.invalid">
                {{ busy() ? 'جاري النشر...' : 'نشر المقال' }}
              </button>
              <button type="button" class="pm-btn pm-btn--ghost" (click)="cancel()">إلغاء</button>
            </div>
            @if (form.invalid) {
              <p class="pm-field__hint pm-mt-sm">النشر يحتاج إكمال العنوان والملخص والنص.</p>
            }
          </form>
        }

        @if (items().length === 0) {
          <div class="pm-card pm-card--pad pm-mt-sm">
            <p class="pm-text-muted">
              @if (isGold()) {
                لا توجد مقالات بعد. أي مقال تكتبه يظهر للزوار فورًا.
              } @else {
                لا توجد مقالات محفوظة لهذه المنشأة.
              }
            </p>
          </div>
        } @else {
          <div class="pm-card-grid">
            @for (item of items(); track item.id) {
              <article class="pm-card pm-article-card">
                <div class="pm-article-card__body">
                  <div class="pm-article-card__head">
                    <span class="pm-badge" [class.pm-badge--pending]="item.status !== 'Published'">{{ statusLabel(item.status) }}</span>
                    <span class="pm-article-card__meta text-body-sm tabular-nums">{{ fmt(item.updatedAt) }}</span>
                  </div>
                  <h2 class="pm-article-card__title text-title-lg">{{ item.titleAr }}</h2>
                  <p class="text-body-sm">{{ item.summaryAr }}</p>
                  @if (item.rejectionReason) {
                    <p class="pm-field__hint">سبب الرفض: {{ item.rejectionReason }}</p>
                  }
                </div>
                @if (isGold()) {
                  <footer class="pm-article-card__footer pm-actions">
                    <button type="button" class="pm-btn pm-btn--outline" (click)="startEdit(item)">تعديل</button>
                    @if (confirmingId() === item.id) {
                      <button type="button" class="pm-btn pm-btn--danger" (click)="remove(item)">تأكيد الحذف</button>
                      <button type="button" class="pm-btn pm-btn--ghost" (click)="confirmingId.set(null)">إلغاء</button>
                    } @else {
                      <button type="button" class="pm-btn pm-btn--danger" (click)="confirmingId.set(item.id)">حذف</button>
                    }
                  </footer>
                }
              </article>
            }
          </div>
        }
      } @else {
        @if (others().length === 0) {
          <div class="pm-card pm-card--pad pm-mt-sm">
            <p class="pm-text-muted">لا توجد مقالات منشورة من منشآت أخرى بعد.</p>
          </div>
        } @else {
          <div class="pm-card-grid">
            @for (item of others(); track item.id) {
              <article class="pm-card pm-article-card">
                <div class="pm-article-card__body">
                  <div class="pm-article-card__head">
                    <span class="pm-article-card__meta text-body-sm">{{ item.facilityNameAr }} — {{ item.governorateNameAr }}</span>
                  </div>
                  <h2 class="pm-article-card__title text-title-lg">{{ item.titleAr }}</h2>
                  <p class="text-body-sm">{{ item.summaryAr }}</p>
                </div>
                <footer class="pm-article-card__footer pm-actions">
                  <a class="pm-btn pm-btn--outline" [href]="'/articles/' + encode(item.slug)">قراءة المقال</a>
                </footer>
              </article>
            }
          </div>
        }
      }
    }
  `
})
export class ProviderArticlesComponent implements OnInit {
  private readonly api = inject(ProviderApiService);
  private readonly publicApi = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);

  /** Every published article on the platform: what a facility without Gold reads instead of writing. */
  readonly published = signal<PublicArticle[]>([]);
  readonly ownFacilityId = signal<number | null>(null);
  /** «مقالاتي» or «مقالات المنشآت التانية». The same two tabs for a Free and a Gold facility. */
  readonly tab = signal<'own' | 'others'>('own');

  /** Published articles from other facilities, the same set a visitor reads. */
  others(): PublicArticle[] {
    const own = this.ownFacilityId();
    return this.published().filter((a) => a.facilityId !== own);
  }

  readonly items = signal<ProviderArticle[]>([]);
  readonly editing = signal(false);
  /** The article whose delete button is waiting for a second click. */
  readonly confirmingId = signal<number | null>(null);
  /** The server decides Gold; this only mirrors it so a Free provider never sees a dead button. */
  readonly isGold = signal(false);
  /** True when the facility ever held Gold: a lapsed plan keeps its articles as read-only history. */
  readonly hadGold = signal(false);
  /** Nothing renders until the plan answers, so a Gold provider never sees the lock card flash. */
  readonly ready = signal(false);
  readonly currentId = signal<number | null>(null);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly form = this.fb.group({
    titleAr: ['', [Validators.required, Validators.minLength(5)]],
    summaryAr: ['', [Validators.required, Validators.minLength(20)]],
    bodyAr: ['', [Validators.required, Validators.minLength(100)]]
  });

  ngOnInit(): void {
    this.api.getPlan().subscribe({
      next: (plan) => {
        this.isGold.set(plan.isGold);
        this.hadGold.set(plan.isGold || plan.hadGold === true || plan.history.some((h) => h.toPlan === 'Gold'));
        this.ready.set(true);
        this.loadPublished();
      },
      // A plan that cannot be read must not unlock the editor: the server still refuses the save.
      error: () => {
        this.isGold.set(false);
        this.hadGold.set(false);
        this.ready.set(true);
      }
    });
    this.load();
  }

  /** The reading surface for a facility that cannot write: the same articles visitors see. */
  loadPublished(): void {
    this.publicApi.getArticles().subscribe({
      next: (page) => this.published.set(page.items),
      error: () => this.published.set([])
    });
    this.api.getFacility().subscribe({
      next: (facility) => this.ownFacilityId.set(facility.id),
      error: () => this.ownFacilityId.set(null)
    });
  }

  encode(slug: string): string {
    return encodeURIComponent(slug);
  }

  load(): void {
    this.api.listArticles().subscribe({
      next: (value) => this.items.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  startCreate(): void {
    if (!this.isGold()) {
      return;
    }
    this.currentId.set(null);
    this.form.reset();
    this.editing.set(true);
  }

  startEdit(item: ProviderArticle): void {
    if (!this.isGold()) {
      return;
    }
    this.currentId.set(item.id);
    this.form.setValue({ titleAr: item.titleAr, summaryAr: item.summaryAr, bodyAr: item.bodyAr });
    this.editing.set(true);
  }

  cancel(): void {
    this.editing.set(false);
    this.currentId.set(null);
  }

  save(): void {
    if (this.form.invalid || !this.isGold()) {
      return;
    }

    this.busy.set(true);
    const body = this.form.getRawValue() as { titleAr: string; summaryAr: string; bodyAr: string };
    const isEdit = this.currentId() !== null;
    const request = this.currentId()
      ? this.api.updateArticle(this.currentId()!, body)
      : this.api.createArticle(body);

    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.editing.set(false);
        this.currentId.set(null);
        this.notice.set(isEdit ? 'تم تحديث المقال.' : 'تم نشر المقال.');
        this.load();
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  remove(item: ProviderArticle): void {
    if (!this.isGold()) {
      return;
    }
    this.api.deleteArticle(item.id).subscribe({
      next: () => {
        this.confirmingId.set(null);
        this.notice.set('تم حذف المقال.');
        this.load();
      },
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  statusLabel(status: string): string {
    const labels: Record<string, string> = {
      Draft: 'مسودة',
      PendingReview: 'قيد المراجعة',
      Published: 'منشور',
      Rejected: 'مرفوض'
    };
    return labels[status] ?? status;
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
