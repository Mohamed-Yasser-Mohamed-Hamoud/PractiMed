import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { EquipmentCategory, Specialty } from '../../core/models/practimed.models';
import { EquipmentListItem, ProviderImage } from '../../core/provider/provider.models';
import { fieldErrors, formFailureMessage } from '../../shared/form-errors';

@Component({
  selector: 'app-provider-equipment',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">الأجهزة</h1>
      <button type="button" class="pm-btn pm-btn--primary" (click)="startCreate()">إضافة جهاز</button>
    </div>

    @if (items().length === 0 && !loading()) {
      <p class="pm-muted">لا توجد أجهزة مسجّلة بعد.</p>
    }

    <div class="pm-table-wrap">
      <table class="pm-table">
        <thead>
          <tr>
            <th>الجهاز</th>
            <th>الفئة</th>
            <th>التخصص</th>
            <th>الحالة</th>
            <th>صور</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          @for (item of items(); track item.id) {
            <tr>
              <td data-label="الجهاز">{{ item.nameAr }}</td>
              <td data-label="الفئة">{{ item.categoryNameAr }}</td>
              <td data-label="التخصص">{{ item.specialtyNameAr }}</td>
              <td data-label="الحالة">{{ item.isAvailable ? 'متاح' : 'غير متاح' }}</td>
              <td data-label="الصور" class="tabular-nums">{{ item.imageCount }}</td>
              <td class="pm-table__actions" data-label="">
                <button type="button" class="pm-btn pm-btn--ghost" (click)="startEdit(item.id)">تعديل</button>
                <button type="button" class="pm-btn pm-btn--danger" (click)="remove(item)">حذف</button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>

    @if (editing()) {
      <form class="pm-card pm-mt" [formGroup]="form" (ngSubmit)="save()">
        <h2 class="pm-card__title">{{ currentId() ? 'تعديل جهاز' : 'جهاز جديد' }}</h2>
        <p class="pm-muted">
          الحقول المعلَّمة بـ <span class="pm-field__req" aria-hidden="true">*</span> مطلوبة، والقواعد مكتوبة تحت كل حقل.
        </p>

        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>اسم الجهاز <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="nameAr" />
            <small class="pm-field__hint">{{ hint('nameAr') }}</small>
            @if (fieldError('nameAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>الفئة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <select formControlName="categoryId">
              @for (category of categories(); track category.id) {
                <option [ngValue]="category.id">{{ category.nameAr }}</option>
              }
            </select>
            <small class="pm-field__hint">{{ hint('categoryId') }}</small>
            @if (fieldError('categoryId'); as msg) {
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
            <span>متاح للاستخدام</span>
            <select formControlName="isAvailable">
              <option [ngValue]="true">متاح</option>
              <option [ngValue]="false">غير متاح</option>
            </select>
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
            <span>معلومات الإشراف</span>
            <input type="text" formControlName="supervisionInfoAr" />
            <small class="pm-field__hint">{{ hint('supervisionInfoAr') }}</small>
            @if (fieldError('supervisionInfoAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>متطلبات الاستخدام</span>
            <input type="text" formControlName="usageRequirementsAr" />
            <small class="pm-field__hint">{{ hint('usageRequirementsAr') }}</small>
            @if (fieldError('usageRequirementsAr'); as msg) {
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
          <h3 class="pm-card__title">صور الجهاز</h3>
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
                <span class="pm-muted">ستُرفع الصورة بعد حفظ الجهاز.</span>
              </li>
            </ul>
          }
          @if (images().length > 0) {
            <ul class="pm-thumbs">
              @for (image of images(); track image.id) {
                <li class="pm-thumb">
                  <img [src]="image.imageUrl" alt="صورة الجهاز" loading="lazy" />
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
export class ProviderEquipmentComponent {
  private readonly api = inject(ProviderApiService);
  private readonly publicApi = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly items = signal<EquipmentListItem[]>([]);
  readonly categories = signal<EquipmentCategory[]>([]);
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

  /** The rules, written on the form instead of hidden on the server. */
  private readonly rules: Record<string, { hint: string; error: string }> = {
    nameAr: { hint: 'مطلوب · من ٣ إلى ٢٠٠ حرف', error: 'اكتب اسم الجهاز، ٣ أحرف على الأقل.' },
    categoryId: { hint: 'مطلوب · اختر فئة الجهاز', error: 'اختر فئة الجهاز.' },
    specialtyId: { hint: 'مطلوب · اختر التخصص', error: 'اختر التخصص.' },
    descriptionAr: {
      hint: 'مطلوب · ٢٠ حرفاً على الأقل، و٢٠٠٠ كحد أقصى',
      error: 'الوصف ٢٠ حرفاً على الأقل، و٢٠٠٠ كحد أقصى.'
    },
    supervisionInfoAr: { hint: 'اختياري · حتى ٥٠٠ حرف', error: 'معلومات الإشراف حتى ٥٠٠ حرف.' },
    usageRequirementsAr: { hint: 'اختياري · حتى ٥٠٠ حرف', error: 'متطلبات الاستخدام حتى ٥٠٠ حرف.' }
  };

  /** What the field is called when the banner has to name it. */
  private readonly labels: Record<string, string> = {
    nameAr: 'اسم الجهاز',
    categoryId: 'الفئة',
    specialtyId: 'التخصص',
    descriptionAr: 'الوصف',
    supervisionInfoAr: 'معلومات الإشراف',
    usageRequirementsAr: 'متطلبات الاستخدام',
    nameEn: 'الاسم الإنجليزي',
    capabilitiesText: 'الإمكانيات',
    applicationsText: 'التطبيقات'
  };

  readonly form = this.fb.group({
    nameAr: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(200)]],
    descriptionAr: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(2000)]],
    categoryId: [null as number | null, Validators.required],
    specialtyId: [null as number | null, Validators.required],
    isAvailable: [true],
    isSupervised: [true],
    supervisionInfoAr: ['', Validators.maxLength(500)],
    usageRequirementsAr: ['', Validators.maxLength(500)]
  });

  constructor() {
    this.publicApi.getEquipmentCategories().subscribe((items) => this.categories.set(items));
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
    this.publicApi.getSpecialties().subscribe((items) => this.specialties.set(items));
    this.reload();
  }

  reload(): void {
    this.loading.set(true);
    this.api.listEquipment().subscribe({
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
    this.form.reset({ isAvailable: true, isSupervised: true, categoryId: null, specialtyId: null });
    this.serverErrors.set({});
    this.message.set(null);
    this.editing.set(true);
  }

  startEdit(id: number): void {
    this.api.getEquipment(id).subscribe((item) => {
      this.currentId.set(item.id);
      this.form.patchValue({
        nameAr: item.nameAr,
        descriptionAr: item.descriptionAr,
        categoryId: item.categoryId,
        specialtyId: item.specialtyId,
        isAvailable: item.isAvailable,
        isSupervised: item.isSupervised,
        supervisionInfoAr: item.supervisionInfoAr,
        usageRequirementsAr: item.usageRequirementsAr
      });
      this.images.set(item.images);
      this.message.set(null);
      this.editing.set(true);
    });
  }

  /** Re-read the item's pictures so a freshly uploaded one shows without leaving the form. */
  private loadImages(id: number): void {
    this.api.getEquipment(id).subscribe({
      next: (item) => this.images.set(item.images),
      error: () => undefined
    });
  }

  removeImage(imageId: number): void {
    this.api.deleteEquipmentImage(imageId).subscribe({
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

  /** "الوصف، الفئة" — so a failed save says which fields it means. */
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
      nameAr: value.nameAr!,
      nameEn: null,
      descriptionAr: value.descriptionAr!,
      categoryId: value.categoryId!,
      specialtyId: value.specialtyId!,
      isAvailable: value.isAvailable ?? true,
      isSupervised: value.isSupervised ?? true,
      supervisionInfoAr: value.supervisionInfoAr ?? '',
      usageRequirementsAr: value.usageRequirementsAr ?? '',
      capabilitiesText: null,
      applicationsText: null
    };

    this.busy.set(true);
    const id = this.currentId();
    const request$: Observable<unknown> = id ? this.api.updateEquipment(id, body) : this.api.createEquipment(body);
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
          this.api.uploadEquipmentImage(createdId, held, '').subscribe({
            next: () => {
              this.pendingFile.set(null);
              this.pendingPreview.set(null);
              this.uploadMessage.set('تم حفظ الجهاز ورفع الصورة.');
              this.reload();
              this.loadImages(createdId);
            },
            error: (failure) => {
              this.uploadFailed.set(true);
              this.uploadMessage.set(
                failure?.error?.detail ?? 'حُفظت الجهاز لكن تعذّر رفع الصورة. افتحه من القائمة وأضف الصورة.'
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

  remove(item: EquipmentListItem): void {
    if (!confirm(`حذف الجهاز "${item.nameAr}"؟`)) {
      return;
    }

    this.api.deleteEquipment(item.id).subscribe({
      next: () => this.reload(),
      error: () => {
        this.failed.set(true);
        this.message.set('تعذّر حذف الجهاز.');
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
      this.uploadMessage.set('ستُرفع الصورة بعد حفظ الجهاز.');
      return;
    }

    this.uploadFailed.set(false);
    this.uploadMessage.set('جارٍ رفع الصورة…');
    this.api.uploadEquipmentImage(id, file, '').subscribe({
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
