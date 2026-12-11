import { Component, inject, signal } from '@angular/core';
import { arabicDuration, egpPrice } from '../../core/services/arabic-text';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { Specialty } from '../../core/models/practimed.models';
import { ProviderImage, TrainingListItem } from '../../core/provider/provider.models';
import { fieldErrors, formFailureMessage } from '../../shared/form-errors';

@Component({
  selector: 'app-provider-training',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">فرص التدريب</h1>
      <button type="button" class="pm-btn pm-btn--primary" (click)="startCreate()">إضافة فرصة</button>
    </div>

    @if (isGold()) {
      <p class="pm-muted">حتى ٣ تدريبات مروّجة، وتظهر أولاً في نتائج البحث.</p>
    } @else {
      <p class="pm-muted">ترويج التدريبات متاح في باقة Gold.</p>
    }

    @if (promoMessage(); as promo) {
      <p class="pm-alert" [class.pm-alert--error]="promoFailed()" [class.pm-alert--info]="!promoFailed()">{{ promo }}</p>
    }

    @if (items().length === 0 && !loading()) {
      <p class="pm-muted">لا توجد فرص تدريب مسجّلة بعد.</p>
    }

    <div class="pm-manage-grid">
      @for (item of items(); track item.id) {
        <article class="pm-card pm-manage-card">
          <div class="pm-manage-card__head">
            <span class="pm-badge pm-badge--neutral">{{ item.specialtyNameAr }}</span>
            <span class="pm-badge" [class.pm-badge--ok]="item.isAvailable" [class.pm-badge--bad]="!item.isAvailable">
              {{ item.isAvailable ? 'متاحة' : 'غير متاحة' }}
            </span>
            @if (isGold() && isPromoted(item.id)) {
              <span class="pm-badge pm-badge--gold">مروّجة</span>
            }
          </div>

          <h3 class="pm-manage-card__title">{{ item.titleAr }}</h3>

          <p class="pm-manage-card__meta">
            <span class="tabular-nums">السعر: {{ priceText(item.priceEgp) }}</span>
            @if (item.durationAr) { <span>المدة: {{ duration(item.durationAr) }}</span> }
            <span>الصور: <span class="tabular-nums">{{ item.imageCount }}</span></span>
          </p>

          <div class="pm-manage-card__actions">
            <button type="button" class="pm-btn pm-btn--ghost" (click)="startEdit(item.id)">تعديل</button>
            @if (isGold()) {
              <button
                type="button"
                class="pm-btn"
                [class.pm-btn--primary]="isPromoted(item.id)"
                [class.pm-btn--outline]="!isPromoted(item.id)"
                [disabled]="promoBusy() === item.id"
                (click)="togglePromotion(item)"
              >
                {{ isPromoted(item.id) ? 'إلغاء الترويج' : 'ترويج' }}
              </button>
            }
            <button type="button" class="pm-btn pm-btn--danger" (click)="remove(item)">حذف</button>
          </div>
        </article>
      }
    </div>

    @if (editing()) {
      <form class="pm-card pm-mt" [formGroup]="form" (ngSubmit)="save()">
        <h2 class="pm-card__title">{{ currentId() ? 'تعديل فرصة' : 'فرصة جديدة' }}</h2>
        <p class="pm-muted">
          الحقول المعلَّمة بـ <span class="pm-field__req" aria-hidden="true">*</span> مطلوبة، والقواعد مكتوبة تحت كل حقل.
        </p>

        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>عنوان الفرصة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="titleAr" />
            <small class="pm-field__hint">{{ hint('titleAr') }}</small>
            @if (fieldError('titleAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>التخصص <span class="pm-field__req" aria-hidden="true">*</span></span>
            <select formControlName="specialtyId">
              @for (specialty of specialties(); track specialty.id) {
                <option [ngValue]="specialty.id">{{ specialty.nameAr }}</option>
              }
            </select>
            <small class="pm-field__hint">{{ hint('specialtyId') }}</small>
            @if (fieldError('specialtyId'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>سعر الدورة (جنيه) <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="number" inputmode="decimal" min="1" max="1000000" step="1" formControlName="priceEgp" />
            <small class="pm-field__hint">{{ hint('priceEgp') }}</small>
            @if (fieldError('priceEgp'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>المدة</span>
            <input type="text" formControlName="durationAr" />
            <small class="pm-field__hint">{{ hint('durationAr') }}</small>
            @if (fieldError('durationAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>طريقة الحضور</span>
            <input type="text" formControlName="attendanceModeAr" />
            <small class="pm-field__hint">{{ hint('attendanceModeAr') }}</small>
            @if (fieldError('attendanceModeAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field pm-field--full">
            <span>الوصف <span class="pm-field__req" aria-hidden="true">*</span></span>
            <textarea rows="3" formControlName="descriptionAr"></textarea>
            <small class="pm-field__hint">{{ hint('descriptionAr') }}</small>
            @if (fieldError('descriptionAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>تفاصيل الإشراف</span>
            <input type="text" formControlName="supervisionDetailsAr" />
            <small class="pm-field__hint">{{ hint('supervisionDetailsAr') }}</small>
            @if (fieldError('supervisionDetailsAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>المتطلبات</span>
            <input type="text" formControlName="requirementsAr" />
            <small class="pm-field__hint">{{ hint('requirementsAr') }}</small>
            @if (fieldError('requirementsAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
        </div>

        @if (message()) {
          <p class="pm-alert" [class.pm-alert--error]="failed()" role="status">{{ message() }}</p>
        }

        <div class="pm-actions pm-mt">
          <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
            {{ busy() ? 'جارٍ الحفظ…' : 'حفظ' }}
          </button>
          <button type="button" class="pm-btn pm-btn--ghost" (click)="cancel()">إلغاء</button>
        </div>

        <div class="pm-mt">
          <h3 class="pm-card__title">صور الفرصة</h3>
          <p class="pm-muted">حد أقصى ٥ صور، ٥ ميجابايت للصورة.</p>
          @if (uploadMessage()) {
            <p class="pm-alert" [class.pm-alert--error]="uploadFailed()" role="status">{{ uploadMessage() }}</p>
          }
          <label class="pm-file">
            <input type="file" accept="image/jpeg,image/png,image/webp" (change)="upload($event)" />
            <span class="pm-file__button">اختر صورة</span>
            <span class="pm-file__name">{{ fileName() || 'لم يتم اختيار ملف' }}</span>
          </label>
          @if (!currentId() && pendingPreview()) {
            <ul class="pm-thumbs">
              <li class="pm-thumb">
                <img [src]="pendingPreview()!" alt="الصورة المختارة" />
                <span class="pm-muted">ستُرفع الصورة بعد حفظ الفرصة.</span>
              </li>
            </ul>
          }
          @if (images().length > 0) {
            <ul class="pm-thumbs">
              @for (image of images(); track image.id) {
                <li class="pm-thumb">
                  <img [src]="image.imageUrl" alt="صورة الفرصة" loading="lazy" />
                  <button type="button" class="pm-btn pm-btn--danger" (click)="removeImage(image.id)">حذف</button>
                </li>
              }
            </ul>
          }
        </div>
      </form>
    }
  `
})
export class ProviderTrainingComponent {
  /** «2 شهر» is read as «شهرين», the same way the public pages read it. */
  duration(value: string | null | undefined): string {
    return arabicDuration(value);
  }

  /** A course written before the price field says so, instead of showing an unexplained zero. */
  priceText(value: number | null | undefined): string {
    return egpPrice(value) || 'غير محدد';
  }

  private readonly api = inject(ProviderApiService);
  private readonly publicApi = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly items = signal<TrainingListItem[]>([]);
  readonly specialties = signal<Specialty[]>([]);
  readonly loading = signal(true);
  readonly editing = signal(false);
  readonly currentId = signal<number | null>(null);
  readonly busy = signal(false);
  readonly message = signal<string | null>(null);
  readonly failed = signal(false);
  readonly serverErrors = signal<Record<string, string>>({});
  readonly images = signal<ProviderImage[]>([]);
  readonly fileName = signal<string | null>(null);
  readonly uploadMessage = signal<string | null>(null);
  readonly uploadFailed = signal(false);
  readonly pendingFile = signal<File | null>(null);
  readonly pendingPreview = signal<string | null>(null);
  readonly isGold = signal(false);
  readonly promotedIds = signal<ReadonlySet<number>>(new Set<number>());
  readonly promoBusy = signal<number | null>(null);
  readonly promoMessage = signal<string | null>(null);
  readonly promoFailed = signal(false);

  /** The rules, written on the form instead of hidden on the server. */
  private readonly rules: Record<string, { hint: string; error: string }> = {
    titleAr: { hint: 'مطلوب · من ٣ إلى ٢٠٠ حرف', error: 'اكتب عنوان الفرصة، ٣ أحرف على الأقل.' },
    specialtyId: { hint: 'مطلوب · اختر التخصص', error: 'اختر التخصص.' },
    descriptionAr: {
      hint: 'مطلوب · ٢٠ حرفاً على الأقل، و٢٠٠٠ كحد أقصى',
      error: 'الوصف ٢٠ حرفاً على الأقل، و٢٠٠٠ كحد أقصى.'
    },
    priceEgp: {
      hint: 'مطلوب · بالجنيه المصري، من ١ إلى ١٠٠٠٠٠٠',
      error: 'اكتب سعر الدورة بالجنيه، من ١ إلى ١٠٠٠٠٠٠.'
    },
    durationAr: { hint: 'اختياري · حتى ١٠٠ حرف', error: 'المدة حتى ١٠٠ حرف.' },
    attendanceModeAr: { hint: 'اختياري · حتى ١٠٠ حرف', error: 'طريقة الحضور حتى ١٠٠ حرف.' },
    supervisionDetailsAr: { hint: 'اختياري · حتى ٥٠٠ حرف', error: 'تفاصيل الإشراف حتى ٥٠٠ حرف.' },
    requirementsAr: { hint: 'اختياري · حتى ٥٠٠ حرف', error: 'المتطلبات حتى ٥٠٠ حرف.' }
  };

  /** What the field is called when the banner has to name it. */
  private readonly labels: Record<string, string> = {
    titleAr: 'عنوان الفرصة',
    specialtyId: 'التخصص',
    descriptionAr: 'الوصف',
    priceEgp: 'سعر الدورة',
    durationAr: 'المدة',
    attendanceModeAr: 'طريقة الحضور',
    supervisionDetailsAr: 'تفاصيل الإشراف',
    requirementsAr: 'المتطلبات',
    scheduleAr: 'الجدول',
    certificateInfoAr: 'معلومات الشهادة',
    learningObjectivesText: 'الأهداف التعليمية'
  };

  readonly form = this.fb.group({
    titleAr: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(200)]],
    descriptionAr: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(2000)]],
    specialtyId: [null as number | null, Validators.required],
    priceEgp: [null as number | null, [Validators.required, Validators.min(1), Validators.max(1000000)]],
    durationAr: ['', Validators.maxLength(100)],
    attendanceModeAr: ['', Validators.maxLength(100)],
    supervisionDetailsAr: ['', Validators.maxLength(500)],
    requirementsAr: ['', Validators.maxLength(500)],
    isAvailable: [true],
    isSupervised: [true]
  });

  constructor() {
    this.publicApi.getSpecialties().subscribe((items) => this.specialties.set(items));
    // The header's "add" link lands here with ?new=1; open the create form, then drop the flag
    // so the same link works again after the form is closed.
    this.route.queryParamMap.subscribe((params) => {
      const edit = params.get('edit');
      if (edit) {
        this.startEdit(Number(edit));
        void this.router.navigate([], {
          relativeTo: this.route,
          queryParams: { edit: null },
          queryParamsHandling: 'merge',
          replaceUrl: true
        });
        return;
      }
      if (params.get('new') !== '1') {
        return;
      }
      this.startCreate();
      void this.router.navigate([], {
        relativeTo: this.route,
        queryParams: { new: null },
        queryParamsHandling: 'merge',
        replaceUrl: true
      });
    });
    this.reload();
    this.api.getFacility().subscribe({
      next: (facility) => {
        const gold = facility.isGold === true;
        this.isGold.set(gold);
        if (gold) {
          this.loadPromotions(facility.id, facility.nameAr);
        }
      },
      error: () => this.isGold.set(false)
    });
  }

  /**
   * The portal's own list does not carry the promotion flag, so the current state comes from the
   * public search, which reports it per training. Anything it does not return reads as not promoted;
   * toggling then asks the server, which owns the truth and the three-training cap.
   */
  private loadPromotions(facilityId: number, facilityName: string): void {
    this.publicApi.search({ q: facilityName, type: 'training', pageSize: 50 }).subscribe({
      next: (page) => {
        const ids = page.items
          .filter((item) => item.itemType === 'training' && item.facilityId === facilityId && item.isPromoted)
          .map((item) => item.id);
        this.promotedIds.set(new Set(ids));
      },
      error: () => undefined
    });
  }

  isPromoted(id: number): boolean {
    return this.promotedIds().has(id);
  }

  togglePromotion(item: TrainingListItem): void {
    if (this.promoBusy() !== null) {
      return;
    }
    const next = !this.isPromoted(item.id);
    this.promoBusy.set(item.id);
    this.promoMessage.set(null);
    this.api.setPromotion(item.id, next).subscribe({
      next: (result) => {
        this.promoBusy.set(null);
        this.promoFailed.set(false);
        this.promotedIds.update((current) => {
          const updated = new Set(current);
          if (result.isPromoted) {
            updated.add(item.id);
          } else {
            updated.delete(item.id);
          }
          return updated;
        });
        this.promoMessage.set(result.isPromoted ? 'تم ترويج الفرصة.' : 'تم إلغاء الترويج.');
      },
      error: (response) => {
        this.promoBusy.set(null);
        this.promoFailed.set(true);
        this.promoMessage.set(
          formFailureMessage(response, 'تعذّر تغيير الترويج. حاول مرة أخرى.')
        );
      }
    });
  }

  reload(): void {
    this.loading.set(true);
    this.api.listTraining().subscribe({
      next: (items) => {
        this.items.set(items);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  startCreate(): void {
    this.currentId.set(null);
    this.images.set([]);
    this.pendingFile.set(null);
    this.pendingPreview.set(null);
    this.uploadMessage.set(null);
    this.form.reset({ isAvailable: true, isSupervised: true, specialtyId: null, priceEgp: null });
    this.serverErrors.set({});
    this.message.set(null);
    this.editing.set(true);
  }

  startEdit(id: number): void {
    this.api.getTraining(id).subscribe((item) => {
      this.currentId.set(item.id);
      this.form.patchValue({
        titleAr: item.titleAr,
        descriptionAr: item.descriptionAr,
        specialtyId: item.specialtyId,
        priceEgp: item.priceEgp ?? null,
        durationAr: item.durationAr ?? '',
        attendanceModeAr: item.attendanceModeAr ?? '',
        supervisionDetailsAr: item.supervisionDetailsAr,
        requirementsAr: item.requirementsAr,
        isAvailable: item.isAvailable,
        isSupervised: item.isSupervised
      });
      this.images.set(item.images);
      this.message.set(null);
      this.editing.set(true);
    });
  }

  /** Re-read the item's pictures so a freshly uploaded one shows without leaving the form. */
  private loadImages(id: number): void {
    this.api.getTraining(id).subscribe({
      next: (item) => this.images.set(item.images),
      error: () => undefined
    });
  }

  removeImage(imageId: number): void {
    this.api.deleteTrainingImage(imageId).subscribe({
      next: () => {
        this.images.update((current) => current.filter((image) => image.id !== imageId));
        this.reload();
      },
      error: () => {
        this.uploadFailed.set(true);
        this.uploadMessage.set('تعذّر حذف الصورة.');
      }
    });
  }

  cancel(): void {
    this.editing.set(false);
    this.currentId.set(null);
    this.uploadMessage.set(null);
  }

  hint(name: string): string {
    return this.rules[name]?.hint ?? '';
  }

  /** The message under one field: what the server said first, then the rule the local form caught. */
  fieldError(name: string): string | null {
    const fromServer = this.serverErrors()[name];
    if (fromServer) {
      return fromServer;
    }
    const control = this.form.get(name);
    if (!control || !control.invalid || !control.touched) {
      return null;
    }
    return this.rules[name]?.error ?? 'راجع هذا الحقل.';
  }

  /** "الوصف، التخصص" — so a failed save says which fields it means. */
  private nameFields(keys: string[]): string {
    return keys.map((key) => this.labels[key] ?? key).join('، ');
  }

  save(): void {
    const value = this.form.getRawValue();
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      this.failed.set(true);
      const invalid = Object.keys(this.form.controls).filter((key) => this.form.get(key)?.invalid);
      this.message.set(`أكمل الحقول المطلوبة: ${this.nameFields(invalid)}.`);
      return;
    }

    const body = {
      titleAr: value.titleAr!,
      titleEn: null,
      descriptionAr: value.descriptionAr!,
      specialtyId: value.specialtyId!,
      learningObjectivesText: null,
      supervisionDetailsAr: value.supervisionDetailsAr ?? '',
      requirementsAr: value.requirementsAr ?? '',
      durationAr: value.durationAr || null,
      scheduleAr: null,
      attendanceModeAr: value.attendanceModeAr || null,
      certificateInfoAr: null,
      isAvailable: value.isAvailable ?? true,
      isSupervised: value.isSupervised ?? true,
      priceEgp: value.priceEgp ?? null
    };

    this.busy.set(true);
    const id = this.currentId();
    const request$: Observable<unknown> = id ? this.api.updateTraining(id, body) : this.api.createTraining(body);
    request$.subscribe({
      next: (response) => {
        this.busy.set(false);
        this.failed.set(false);
        this.serverErrors.set({});
        this.message.set('تم الحفظ.');
        this.reload();
        const createdId = id ?? (response as { id?: number } | null)?.id ?? null;
        const held = this.pendingFile();
        if (!id && createdId && held) {
          // The form stays open so the person sees the picture arrive instead of it vanishing.
          this.currentId.set(createdId);
          this.uploadMessage.set('جارٍ رفع الصورة بعد الحفظ…');
          this.api.uploadTrainingImage(createdId, held, '').subscribe({
            next: () => {
              this.pendingFile.set(null);
              this.pendingPreview.set(null);
              this.uploadMessage.set('تم حفظ الفرصة ورفع الصورة.');
              this.reload();
              this.loadImages(createdId);
            },
            error: (failure) => {
              this.uploadFailed.set(true);
              this.uploadMessage.set(
                failure?.error?.detail ?? 'حُفظت الفرصة لكن تعذّر رفع الصورة. افتحها من القائمة وأضف الصورة.'
              );
            }
          });
          return;
        }
        if (!id) {
          this.editing.set(false);
        }
      },
      error: (response) => {
        this.busy.set(false);
        this.failed.set(true);
        const fromServer = fieldErrors(response);
        const owned = Object.keys(fromServer).filter((key) => this.form.contains(key));
        const orphan = Object.entries(fromServer).filter(([key]) => !this.form.contains(key));

        this.serverErrors.set(fromServer);
        this.form.markAllAsTouched();

        if (owned.length > 0) {
          this.message.set(`تعذّر الحفظ. راجع: ${this.nameFields(owned)}.`);
          return;
        }

        this.message.set(
          orphan[0]?.[1] ?? formFailureMessage(response, 'تعذّر الحفظ. راجع البيانات وحاول مرة أخرى.')
        );
      }
    });
  }

  remove(item: TrainingListItem): void {
    if (!confirm(`حذف الفرصة "${item.titleAr}"؟`)) {
      return;
    }

    this.api.deleteTraining(item.id).subscribe({
      next: () => this.reload(),
      error: () => {
        this.failed.set(true);
        this.message.set('تعذّر الحذف.');
      }
    });
  }

  upload(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      this.uploadFailed.set(true);
      this.uploadMessage.set('الصورة يجب أن تكون بصيغة JPG أو PNG أو WebP.');
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      this.uploadFailed.set(true);
      this.uploadMessage.set('حجم الصورة أكبر من ٥ ميجابايت. اختر صورة أصغر.');
      return;
    }

    this.fileName.set(file.name);
    const id = this.currentId();
    if (!id) {
      // A brand-new item has no id yet, so the picture waits here and goes up right after the save.
      this.pendingFile.set(file);
      this.pendingPreview.set(URL.createObjectURL(file));
      this.uploadFailed.set(false);
      this.uploadMessage.set('ستُرفع الصورة بعد حفظ الفرصة.');
      return;
    }

    this.uploadFailed.set(false);
    this.uploadMessage.set('جارٍ رفع الصورة…');
    this.api.uploadTrainingImage(id, file, '').subscribe({
      next: () => {
        this.uploadMessage.set('تم رفع الصورة.');
        this.reload();
        this.loadImages(id);
      },
      error: (response) => {
        this.uploadFailed.set(true);
        this.uploadMessage.set(response?.error?.detail ?? 'تعذّر رفع الصورة. تأكد من الصيغة والحجم.');
      }
    });
  }

}
