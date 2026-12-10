import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { Governorate, Specialty } from '../../core/models/practimed.models';
import { ProviderFacilityDetail } from '../../core/provider/provider.models';
import { fieldErrors, formFailureMessage } from '../../shared/form-errors';

@Component({
  selector: 'app-provider-facility',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <h1 class="pm-page-title">الملف التعريفي للمنشأة</h1>

    @if (facility(); as f) {
      <form class="pm-card" [formGroup]="form" (ngSubmit)="save()">
        <p class="pm-muted">
          الحقول المعلَّمة بـ <span class="pm-field__req" aria-hidden="true">*</span> مطلوبة، والقواعد مكتوبة تحت كل حقل.
        </p>
        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>اسم المنشأة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="nameAr" />
            <small class="pm-field__hint">{{ hint('nameAr') }}</small>
            @if (fieldError('nameAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>المحافظة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <select formControlName="governorateId">
              @for (governorate of governorates(); track governorate.id) {
                <option [ngValue]="governorate.id">{{ governorate.nameAr }}</option>
              }
            </select>
            <small class="pm-field__hint">{{ hint('governorateId') }}</small>
            @if (fieldError('governorateId'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>المدينة / المنطقة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="cityArea" />
            <small class="pm-field__hint">{{ hint('cityArea') }}</small>
            @if (fieldError('cityArea'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>العنوان <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="address" />
            <small class="pm-field__hint">{{ hint('address') }}</small>
            @if (fieldError('address'); as msg) {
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
          @if (f.isGold) {
            <label class="pm-field pm-field--full">
              <span>القسم الإضافي (Gold)</span>
              <textarea rows="4" formControlName="highlightsAr"></textarea>
              <small class="pm-field__hint">{{ hint('highlightsAr') }}</small>
              @if (fieldError('highlightsAr'); as msg) {
                <small class="pm-field__error">{{ msg }}</small>
              }
            </label>
          } @else {
            <p class="pm-field pm-field--full pm-muted">
              القسم الإضافي في الملف التعريفي («ما يميز هذه المنشأة») متاح في باقة Gold، ويظهر للطلاب في صفحة ملفك.
            </p>
          }
          <label class="pm-field">
            <span>ساعات العمل</span>
            <input type="text" formControlName="workingHours" />
            <small class="pm-field__hint">{{ hint('workingHours') }}</small>
            @if (fieldError('workingHours'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>سياسة الإشراف</span>
            <input type="text" formControlName="supervisionPolicyAr" />
            <small class="pm-field__hint">{{ hint('supervisionPolicyAr') }}</small>
            @if (fieldError('supervisionPolicyAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>هاتف التواصل</span>
            <input type="tel" formControlName="phoneNumber" dir="ltr" />
            <small class="pm-field__hint">{{ hint('phoneNumber') }}</small>
            @if (fieldError('phoneNumber'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>واتساب</span>
            <input type="tel" formControlName="whatsAppNumber" dir="ltr" />
            <small class="pm-field__hint">{{ hint('whatsAppNumber') }}</small>
            @if (fieldError('whatsAppNumber'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>البريد الإلكتروني</span>
            <input type="email" formControlName="email" dir="ltr" />
            <small class="pm-field__hint">{{ hint('email') }}</small>
            @if (fieldError('email'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>الموقع الإلكتروني</span>
            <input type="url" formControlName="website" dir="ltr" />
            <small class="pm-field__hint">{{ hint('website') }}</small>
            @if (fieldError('website'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
        </div>

        <h2 class="pm-card__title pm-mt">التخصصات</h2>
        <div class="pm-chips">
          @for (specialty of specialties(); track specialty.id) {
            <label class="pm-chip">
              <input
                type="checkbox"
                [checked]="selected().includes(specialty.id)"
                (change)="toggle(specialty.id)" />
              <span>{{ specialty.nameAr }}</span>
            </label>
          }
        </div>

        @if (message()) {
          <p class="pm-alert" [class.pm-alert--error]="failed()" role="status">{{ message() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary pm-mt" [disabled]="busy()">
          {{ busy() ? 'جارٍ الحفظ…' : 'حفظ التعديلات' }}
        </button>
      </form>

      <section class="pm-card pm-mt">
        <h2 class="pm-card__title">صور المنشأة</h2>
        <p class="pm-muted">JPG أو PNG أو WebP، بحد أقصى ٥ ميجابايت للصورة، و١٠ صور للمنشأة.</p>
        <label class="pm-file">
          <input type="file" accept="image/jpeg,image/png,image/webp" (change)="upload($event)" />
          <span class="pm-file__button">اختر صورة</span>
          <span class="pm-file__name">{{ fileName() || 'لم يتم اختيار ملف' }}</span>
        </label>
        @if (f.images.length > 0) {
          <ul class="pm-thumbs">
            @for (image of f.images; track image.id) {
              <li class="pm-thumb">
                <img [src]="image.imageUrl" [alt]="image.altText || 'صورة المنشأة'" loading="lazy" />
                <button type="button" class="pm-btn pm-btn--danger" (click)="removeImage(image.id)">حذف</button>
              </li>
            }
          </ul>
        } @else {
          <p class="pm-muted">لا توجد صور مرفوعة بعد.</p>
        }
        @if (uploadMessage()) {
          <p class="pm-alert" [class.pm-alert--error]="uploadFailed()" role="status">{{ uploadMessage() }}</p>
        }
      </section>
    } @else {
      <p class="pm-muted">جارٍ تحميل بيانات المنشأة…</p>
    }
  `
})
export class ProviderFacilityComponent {
  private readonly api = inject(ProviderApiService);
  private readonly publicApi = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);

  readonly facility = signal<ProviderFacilityDetail | null>(null);
  readonly governorates = signal<Governorate[]>([]);
  readonly specialties = signal<Specialty[]>([]);
  readonly selected = signal<number[]>([]);
  readonly busy = signal(false);
  readonly message = signal<string | null>(null);
  readonly failed = signal(false);
  readonly serverErrors = signal<Record<string, string>>({});
  readonly fileName = signal<string | null>(null);
  readonly uploadMessage = signal<string | null>(null);
  readonly uploadFailed = signal(false);

  /** The rules, written on the form instead of hidden on the server. */
  private readonly rules: Record<string, { hint: string; error: string }> = {
    nameAr: { hint: 'مطلوب · من ٣ إلى ٢٠٠ حرف', error: 'اسم المنشأة من ٣ إلى ٢٠٠ حرف.' },
    governorateId: { hint: 'مطلوب · اختر المحافظة', error: 'اختر المحافظة.' },
    cityArea: { hint: 'مطلوب · حتى ١٢٠ حرفاً', error: 'اكتب المدينة أو المنطقة، حتى ١٢٠ حرفاً.' },
    address: { hint: 'مطلوب · الشارع والتفاصيل، حتى ٣٠٠ حرف', error: 'اكتب العنوان، حتى ٣٠٠ حرف.' },
    descriptionAr: {
      hint: 'مطلوب · ٢٠ حرفاً على الأقل، و٢٠٠٠ كحد أقصى',
      error: 'الوصف ٢٠ حرفاً على الأقل، و٢٠٠٠ كحد أقصى.'
    },
    workingHours: { hint: 'اختياري · حتى ٢٠٠ حرف', error: 'ساعات العمل حتى ٢٠٠ حرف.' },
    supervisionPolicyAr: { hint: 'اختياري · حتى ١٠٠٠ حرف', error: 'سياسة الإشراف حتى ١٠٠٠ حرف.' },
    phoneNumber: { hint: 'اختياري · حتى ٣٠ رقماً', error: 'رقم الهاتف حتى ٣٠ رقماً.' },
    whatsAppNumber: { hint: 'اختياري · حتى ٣٠ رقماً', error: 'رقم واتساب حتى ٣٠ رقماً.' },
    email: { hint: 'اختياري · مثل name@example.com', error: 'صيغة البريد الإلكتروني غير صحيحة.' },
    website: { hint: 'اختياري · رابط الموقع إن وُجد', error: 'الموقع الإلكتروني حتى ٢٠٠ حرف.' },
    highlightsAr: {
      hint: 'اختياري · حتى ٢٠٠٠ حرف · يظهر في قسم «ما يميز هذه المنشأة»',
      error: 'نص القسم الإضافي حتى ٢٠٠٠ حرف.'
    }
  };

  /** What the field is called when the banner has to name it. */
  private readonly labels: Record<string, string> = {
    nameAr: 'اسم المنشأة',
    governorateId: 'المحافظة',
    cityArea: 'المدينة / المنطقة',
    address: 'العنوان',
    descriptionAr: 'الوصف',
    workingHours: 'ساعات العمل',
    supervisionPolicyAr: 'سياسة الإشراف',
    phoneNumber: 'هاتف التواصل',
    whatsAppNumber: 'واتساب',
    email: 'البريد الإلكتروني',
    website: 'الموقع الإلكتروني',
    highlightsAr: 'القسم الإضافي (Gold)',
    specialtyIds: 'التخصصات'
  };

  readonly form = this.fb.group({
    nameAr: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(200)]],
    descriptionAr: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(2000)]],
    governorateId: [null as number | null, Validators.required],
    cityArea: ['', [Validators.required, Validators.maxLength(120)]],
    address: ['', [Validators.required, Validators.maxLength(300)]],
    workingHours: ['', Validators.maxLength(200)],
    supervisionPolicyAr: ['', Validators.maxLength(1000)],
    phoneNumber: ['', Validators.maxLength(30)],
    whatsAppNumber: ['', Validators.maxLength(30)],
    email: ['', [Validators.email, Validators.maxLength(200)]],
    website: ['', Validators.maxLength(200)],
    highlightsAr: ['', Validators.maxLength(2000)]
  });

  constructor() {
    this.publicApi.getGovernorates().subscribe((items) => this.governorates.set(items));
    this.publicApi.getSpecialties().subscribe((items) => this.specialties.set(items));
    this.api.getFacility().subscribe({
      next: (facility) => {
        this.facility.set(facility);
        this.selected.set(facility.specialties.map((s) => s.id));
        this.form.patchValue({
          nameAr: facility.nameAr,
          descriptionAr: facility.descriptionAr,
          governorateId: facility.governorateId,
          cityArea: facility.cityArea,
          address: facility.address,
          workingHours: facility.workingHours ?? '',
          supervisionPolicyAr: facility.supervisionPolicyAr ?? '',
          phoneNumber: facility.contact?.phoneNumber ?? '',
          whatsAppNumber: facility.contact?.whatsAppNumber ?? '',
          email: facility.contact?.email ?? '',
          website: facility.contact?.website ?? '',
          highlightsAr: facility.highlightsAr ?? ''
        });
      },
      error: () => this.facility.set(null)
    });
  }

  toggle(id: number): void {
    this.selected.update((current) =>
      current.includes(id) ? current.filter((item) => item !== id) : [...current, id]
    );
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

  /** "الوصف، العنوان" — so a failed save says which fields it means. */
  private nameFields(keys: string[]): string {
    return keys.map((key) => this.labels[key] ?? key).join('، ');
  }

  save(): void {
    const value = this.form.getRawValue();
    if (this.form.invalid || this.selected().length === 0 || this.busy()) {
      this.form.markAllAsTouched();
      this.failed.set(true);
      const invalid = Object.keys(this.form.controls).filter((key) => this.form.get(key)?.invalid);
      if (this.selected().length === 0) {
        invalid.push('specialtyIds');
      }
      this.message.set(`أكمل الحقول المطلوبة: ${this.nameFields(invalid)}.`);
      return;
    }

    this.busy.set(true);
    this.message.set(null);
    // The server only accepts this field from a Gold facility, so a Free account never sends it.
    const gold = this.facility()?.isGold === true;
    this.api
      .updateFacility({
        ...(gold ? { highlightsAr: value.highlightsAr || null } : {}),
        nameAr: value.nameAr!,
        descriptionAr: value.descriptionAr!,
        governorateId: value.governorateId!,
        cityArea: value.cityArea!,
        address: value.address!,
        workingHours: value.workingHours || null,
        supervisionPolicyAr: value.supervisionPolicyAr || null,
        phoneNumber: value.phoneNumber || null,
        whatsAppNumber: value.whatsAppNumber || null,
        email: value.email || null,
        website: value.website || null,
        specialtyIds: this.selected()
      })
      .subscribe({
        next: (facility) => {
          this.busy.set(false);
          this.failed.set(false);
          this.serverErrors.set({});
          this.facility.set(facility);
          this.message.set('تم حفظ التعديلات.');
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

  removeImage(imageId: number): void {
    this.api.deleteFacilityImage(imageId).subscribe({
      next: () => this.reload(),
      error: () => {
        this.uploadFailed.set(true);
        this.uploadMessage.set('تعذّر حذف الصورة.');
      }
    });
  }

  private reload(): void {
    this.api.getFacility().subscribe({
      next: (facility) => {
        this.facility.set(facility);
        this.selected.set(facility.specialties.map((s) => s.id));
      },
      error: () => this.facility.set(null)
    });
  }

  upload(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) {
      return;
    }

    this.fileName.set(file.name);
    this.uploadFailed.set(false);
    this.uploadMessage.set('جارٍ رفع الصورة…');
    this.api.uploadFacilityImage(file, this.facility()?.nameAr ?? '').subscribe({
      next: () => {
        this.uploadMessage.set('تم رفع الصورة.');
        this.reload();
      },
      error: (response) => {
        this.uploadFailed.set(true);
        this.uploadMessage.set(
          response?.error?.detail ?? response?.error?.title ?? 'تعذّر رفع الصورة. تأكد من الصيغة والحجم.'
        );
      }
    });
    input.value = '';
  }
}
