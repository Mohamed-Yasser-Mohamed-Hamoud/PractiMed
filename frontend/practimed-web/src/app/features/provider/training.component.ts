import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { Specialty } from '../../core/models/practimed.models';
import { ProviderImage, TrainingListItem } from '../../core/provider/provider.models';

@Component({
  selector: 'app-provider-training',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">فرص التدريب</h1>
      <button type="button" class="pm-btn pm-btn--primary" (click)="startCreate()">إضافة فرصة</button>
    </div>

    @if (items().length === 0 && !loading()) {
      <p class="pm-muted">لا توجد فرص تدريب مسجّلة بعد.</p>
    }

    <div class="pm-table-wrap">
      <table class="pm-table">
        <thead>
          <tr>
            <th>الفرصة</th>
            <th>التخصص</th>
            <th>المدة</th>
            <th>الحالة</th>
            <th>صور</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          @for (item of items(); track item.id) {
            <tr>
              <td data-label="الفرصة">{{ item.titleAr }}</td>
              <td data-label="التخصص">{{ item.specialtyNameAr }}</td>
              <td data-label="المدة">{{ item.durationAr || '—' }}</td>
              <td data-label="الحالة">{{ item.isAvailable ? 'متاحة' : 'غير متاحة' }}</td>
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
        <h2 class="pm-card__title">{{ currentId() ? 'تعديل فرصة' : 'فرصة جديدة' }}</h2>
        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>عنوان الفرصة</span>
            <input type="text" formControlName="titleAr" />
          </label>
          <label class="pm-field">
            <span>التخصص</span>
            <select formControlName="specialtyId">
              @for (specialty of specialties(); track specialty.id) {
                <option [ngValue]="specialty.id">{{ specialty.nameAr }}</option>
              }
            </select>
          </label>
          <label class="pm-field">
            <span>المدة</span>
            <input type="text" formControlName="durationAr" />
          </label>
          <label class="pm-field">
            <span>طريقة الحضور</span>
            <input type="text" formControlName="attendanceModeAr" />
          </label>
          <label class="pm-field pm-field--full">
            <span>الوصف</span>
            <textarea rows="3" formControlName="descriptionAr"></textarea>
          </label>
          <label class="pm-field">
            <span>تفاصيل الإشراف</span>
            <input type="text" formControlName="supervisionDetailsAr" />
          </label>
          <label class="pm-field">
            <span>المتطلبات</span>
            <input type="text" formControlName="requirementsAr" />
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

        @if (currentId()) {
          <div class="pm-mt">
            <h3 class="pm-card__title">صور الفرصة</h3>
            <p class="pm-muted">حد أقصى ٥ صور، ٥ ميجابايت للصورة.</p>
            <label class="pm-file">
              <input type="file" accept="image/jpeg,image/png,image/webp" (change)="upload($event)" />
              <span class="pm-file__button">اختر صورة</span>
              <span class="pm-file__name">{{ fileName() || 'لم يتم اختيار ملف' }}</span>
            </label>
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
            @if (uploadMessage()) {
              <p class="pm-alert" [class.pm-alert--error]="uploadFailed()" role="status">{{ uploadMessage() }}</p>
            }
          </div>
        }
      </form>
    }
  `
})
export class ProviderTrainingComponent {
  private readonly api = inject(ProviderApiService);
  private readonly publicApi = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);

  readonly items = signal<TrainingListItem[]>([]);
  readonly specialties = signal<Specialty[]>([]);
  readonly loading = signal(true);
  readonly editing = signal(false);
  readonly currentId = signal<number | null>(null);
  readonly busy = signal(false);
  readonly message = signal<string | null>(null);
  readonly failed = signal(false);
  readonly images = signal<ProviderImage[]>([]);
  readonly fileName = signal<string | null>(null);
  readonly uploadMessage = signal<string | null>(null);
  readonly uploadFailed = signal(false);

  readonly form = this.fb.group({
    titleAr: ['', Validators.required],
    descriptionAr: ['', Validators.required],
    specialtyId: [null as number | null, Validators.required],
    durationAr: [''],
    attendanceModeAr: [''],
    supervisionDetailsAr: [''],
    requirementsAr: [''],
    isAvailable: [true],
    isSupervised: [true]
  });

  constructor() {
    this.publicApi.getSpecialties().subscribe((items) => this.specialties.set(items));
    this.reload();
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
    this.form.reset({ isAvailable: true, isSupervised: true, specialtyId: null });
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

  save(): void {
    const value = this.form.getRawValue();
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      this.failed.set(true);
      this.message.set('أكمل الحقول المطلوبة.');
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
      isSupervised: value.isSupervised ?? true
    };

    this.busy.set(true);
    const id = this.currentId();
    const request$: Observable<unknown> = id ? this.api.updateTraining(id, body) : this.api.createTraining(body);
    request$.subscribe({
      next: () => {
        this.busy.set(false);
        this.failed.set(false);
        this.message.set('تم الحفظ.');
        this.reload();
        if (!id) {
          this.editing.set(false);
        }
      },
      error: () => {
        this.busy.set(false);
        this.failed.set(true);
        this.message.set('تعذّر الحفظ. راجع البيانات وحاول مرة أخرى.');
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
    const id = this.currentId();
    if (!file || !id) {
      return;
    }

    this.fileName.set(file.name);
    this.uploadFailed.set(false);
    this.uploadMessage.set('جارٍ رفع الصورة…');
    this.api.uploadTrainingImage(id, file, '').subscribe({
      next: () => {
        this.uploadMessage.set('تم رفع الصورة.');
        this.reload();
      },
      error: (response) => {
        this.uploadFailed.set(true);
        this.uploadMessage.set(response?.error?.detail ?? 'تعذّر رفع الصورة. تأكد من الصيغة والحجم.');
      }
    });
    input.value = '';
  }
}
