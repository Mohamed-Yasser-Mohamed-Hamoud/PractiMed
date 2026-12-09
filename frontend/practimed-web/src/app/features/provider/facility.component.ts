import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { Governorate, Specialty } from '../../core/models/practimed.models';
import { ProviderFacilityDetail } from '../../core/provider/provider.models';

@Component({
  selector: 'app-provider-facility',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <h1 class="pm-page-title">الملف التعريفي للمنشأة</h1>

    @if (facility(); as f) {
      <form class="pm-card" [formGroup]="form" (ngSubmit)="save()">
        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>اسم المنشأة</span>
            <input type="text" formControlName="nameAr" />
          </label>
          <label class="pm-field">
            <span>المحافظة</span>
            <select formControlName="governorateId">
              @for (governorate of governorates(); track governorate.id) {
                <option [ngValue]="governorate.id">{{ governorate.nameAr }}</option>
              }
            </select>
          </label>
          <label class="pm-field">
            <span>المدينة / المنطقة</span>
            <input type="text" formControlName="cityArea" />
          </label>
          <label class="pm-field">
            <span>العنوان</span>
            <input type="text" formControlName="address" />
          </label>
          <label class="pm-field pm-field--full">
            <span>الوصف</span>
            <textarea rows="3" formControlName="descriptionAr"></textarea>
          </label>
          <label class="pm-field">
            <span>ساعات العمل</span>
            <input type="text" formControlName="workingHours" />
          </label>
          <label class="pm-field">
            <span>سياسة الإشراف</span>
            <input type="text" formControlName="supervisionPolicyAr" />
          </label>
          <label class="pm-field">
            <span>هاتف التواصل</span>
            <input type="tel" formControlName="phoneNumber" dir="ltr" />
          </label>
          <label class="pm-field">
            <span>واتساب</span>
            <input type="tel" formControlName="whatsAppNumber" dir="ltr" />
          </label>
          <label class="pm-field">
            <span>البريد الإلكتروني</span>
            <input type="email" formControlName="email" dir="ltr" />
          </label>
          <label class="pm-field">
            <span>الموقع الإلكتروني</span>
            <input type="url" formControlName="website" dir="ltr" />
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
  readonly fileName = signal<string | null>(null);
  readonly uploadMessage = signal<string | null>(null);
  readonly uploadFailed = signal(false);

  readonly form = this.fb.group({
    nameAr: ['', Validators.required],
    descriptionAr: ['', Validators.required],
    governorateId: [null as number | null, Validators.required],
    cityArea: ['', Validators.required],
    address: ['', Validators.required],
    workingHours: [''],
    supervisionPolicyAr: [''],
    phoneNumber: [''],
    whatsAppNumber: [''],
    email: [''],
    website: ['']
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
          website: facility.contact?.website ?? ''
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

  save(): void {
    const value = this.form.getRawValue();
    if (this.form.invalid || this.selected().length === 0 || this.busy()) {
      this.form.markAllAsTouched();
      this.failed.set(true);
      this.message.set(this.selected().length === 0 ? 'اختر تخصصاً واحداً على الأقل.' : 'أكمل الحقول المطلوبة.');
      return;
    }

    this.busy.set(true);
    this.message.set(null);
    this.api
      .updateFacility({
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
          this.facility.set(facility);
          this.message.set('تم حفظ التعديلات.');
        },
        error: () => {
          this.busy.set(false);
          this.failed.set(true);
          this.message.set('تعذّر الحفظ. راجع البيانات وحاول مرة أخرى.');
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
