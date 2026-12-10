import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { ProviderArticle } from '../../core/provider/provider.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** Gold articles: draft, submit for review, and read the admin's answer. */
@Component({
  selector: 'app-provider-articles',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">المقالات</h1>
      <button
        type="button"
        class="pm-btn pm-btn--primary"
        [disabled]="!isGold()"
        [attr.aria-describedby]="isGold() ? null : 'articles-gold-only'"
        (click)="startCreate()"
      >
        مقال جديد
      </button>
    </div>

    @if (!isGold()) {
      <p class="pm-alert" id="articles-gold-only">
        المقالات متاحة في باقة Gold فقط. يمكنك ترقية باقة منشأتك من صفحة «الباقة»، والمقالات المنشورة تبقى ظاهرة للزوار.
      </p>
    }

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert">{{ notice() }}</p> }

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
          <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy() || form.invalid || !isGold()">
            {{ busy() ? 'جاري الحفظ...' : 'حفظ كمسودة' }}
          </button>
          <button type="button" class="pm-btn pm-btn--ghost" (click)="cancel()">إلغاء</button>
        </div>
        @if (form.invalid) {
          <p class="pm-field__hint pm-mt-sm">المسودة تُحفظ بعد إكمال العنوان والملخص والنص.</p>
        }
      </form>
    }

    @if (items().length === 0) {
      <div class="pm-card pm-card--pad pm-mt-sm">
        <p class="pm-text-muted">
          @if (isGold()) {
            لا توجد مقالات بعد. المقالات تُنشر بعد مراجعة الإدارة.
          } @else {
            لا توجد مقالات بعد. المقالات متاحة في باقة Gold.
          }
        </p>
      </div>
    } @else {
      <div class="pm-table-wrap">
        <table class="pm-table">
          <thead><tr><th>العنوان</th><th>الحالة</th><th>آخر تحديث</th><th></th></tr></thead>
          <tbody>
            @for (item of items(); track item.id) {
              <tr>
                <td data-label="العنوان">
                  {{ item.titleAr }}
                  @if (item.rejectionReason) { <span class="pm-table__sub">سبب الرفض: {{ item.rejectionReason }}</span> }
                </td>
                <td data-label="الحالة">
                  <span class="pm-badge" [class.pm-badge--pending]="item.status !== 'Published'">{{ statusLabel(item.status) }}</span>
                </td>
                <td data-label="آخر تحديث" class="tabular-nums">{{ fmt(item.updatedAt) }}</td>
                <td class="pm-table__actions" data-label="">
                  @if (!isGold()) {
                    <span class="pm-text-muted">التعديل متاح في باقة Gold</span>
                  } @else if (item.status === 'Draft' || item.status === 'Rejected') {
                    <button type="button" class="pm-btn pm-btn--ghost" (click)="startEdit(item)">تعديل</button>
                    <button type="button" class="pm-btn pm-btn--outline" (click)="submit(item)">إرسال للمراجعة</button>
                    <button type="button" class="pm-btn pm-btn--danger" (click)="remove(item)">حذف</button>
                  } @else if (item.status === 'Published') {
                    <button type="button" class="pm-btn pm-btn--ghost" (click)="startEdit(item)">تعديل</button>
                    <span class="pm-text-muted">التعديل يعيد المقال إلى المراجعة</span>
                  } @else {
                    <span class="pm-text-muted">بانتظار المراجعة</span>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `
})
export class ProviderArticlesComponent implements OnInit {
  private readonly api = inject(ProviderApiService);
  private readonly fb = inject(FormBuilder);

  readonly items = signal<ProviderArticle[]>([]);
  readonly editing = signal(false);
  /** The server decides Gold; this only mirrors it so a Free provider never sees a dead button. */
  readonly isGold = signal(false);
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
      next: (plan) => this.isGold.set(plan.isGold),
      // A plan that cannot be read must not unlock the editor: the server still refuses the save.
      error: () => this.isGold.set(false)
    });
    this.load();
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
    const request = this.currentId()
      ? this.api.updateArticle(this.currentId()!, body)
      : this.api.createArticle(body);

    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.editing.set(false);
        this.currentId.set(null);
        this.notice.set('تم حفظ المسودة.');
        this.load();
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  submit(item: ProviderArticle): void {
    this.api.submitArticle(item.id).subscribe({
      next: () => {
        this.notice.set('تم إرسال المقال للمراجعة.');
        this.load();
      },
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  remove(item: ProviderArticle): void {
    this.api.deleteArticle(item.id).subscribe({
      next: () => {
        this.notice.set('تم حذف المسودة.');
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
