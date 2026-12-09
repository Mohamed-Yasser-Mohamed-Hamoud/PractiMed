import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { FacilityType, Governorate, Specialty } from '../../core/models/practimed.models';
import { AuthTabsComponent } from '../../shared/components/auth-tabs/auth-tabs.component';

@Component({
  selector: 'app-provider-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AuthTabsComponent],
  template: `
    <div class="pm-auth">
      <form class="pm-card pm-auth__card pm-auth__card--wide" [formGroup]="form" (ngSubmit)="submit()">
                <img
          src="/images/logo-mark.png"
          width="512"
          height="512"
          alt=""
          aria-hidden="true"
          class="pm-auth__logo"
        />
<h1 class="pm-auth__title">تسجيل منشأة جديدة</h1>
        <p class="pm-auth__hint">
          تُنشأ المنشأة بحالة "قيد المراجعة" ولا تظهر في نتائج البحث حتى تُعتمد.
        </p>

        <h2 class="pm-auth__section">بيانات المسؤول</h2>
        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>الاسم الكامل</span>
            <input type="text" formControlName="fullName" />
          </label>
          <label class="pm-field">
            <span>البريد الإلكتروني</span>
            <input type="email" formControlName="email" dir="ltr" />
          </label>
          <label class="pm-field">
            <span>كلمة المرور</span>
            <div class="pm-password">
            <input [type]="showPw() ? 'text' : 'password'" formControlName="password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showPw.set(!showPw())"
              [attr.aria-label]="showPw() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showPw() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
          </label>
          <label class="pm-field">
            <span>تأكيد كلمة المرور</span>
            <div class="pm-password">
            <input [type]="showConfirm() ? 'text' : 'password'" formControlName="confirmPassword" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showConfirm.set(!showConfirm())"
              [attr.aria-label]="showConfirm() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showConfirm() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
          </label>
        </div>

        <h2 class="pm-auth__section">بيانات المنشأة</h2>
        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>اسم المنشأة</span>
            <input type="text" formControlName="facilityNameAr" />
          </label>
          <label class="pm-field">
            <span>نوع المنشأة</span>
            <select formControlName="facilityTypeId">
              <option [ngValue]="null" disabled>اختر النوع</option>
              @for (type of facilityTypes(); track type.id) {
                <option [ngValue]="type.id">{{ type.nameAr }}</option>
              }
            </select>
          </label>
          <label class="pm-field">
            <span>المحافظة</span>
            <select formControlName="governorateId">
              <option [ngValue]="null" disabled>اختر المحافظة</option>
              @for (governorate of governorates(); track governorate.id) {
                <option [ngValue]="governorate.id">{{ governorate.nameAr }}</option>
              }
            </select>
          </label>
          <label class="pm-field">
            <span>المدينة / المنطقة</span>
            <input type="text" formControlName="cityArea" />
          </label>
          <label class="pm-field pm-field--full">
            <span>العنوان</span>
            <input type="text" formControlName="address" />
          </label>
          <label class="pm-field pm-field--full">
            <span>وصف المنشأة</span>
            <textarea rows="3" formControlName="descriptionAr"></textarea>
          </label>
          <label class="pm-field">
            <span>هاتف التواصل</span>
            <input type="tel" formControlName="phoneNumber" dir="ltr" />
          </label>
          <label class="pm-field">
            <span>الموقع الإلكتروني (اختياري)</span>
            <input type="url" formControlName="website" dir="ltr" />
          </label>
        </div>

        <h2 class="pm-auth__section">التخصصات</h2>
        <p class="pm-auth__hint">اختر تخصصاً واحداً على الأقل. يمكن تعديلها لاحقاً من الملف التعريفي.</p>
        <div class="pm-chips">
          @for (specialty of specialties(); track specialty.id) {
            <label class="pm-chip">
              <input
                type="checkbox"
                [checked]="selectedSpecialties().includes(specialty.id)"
                (change)="toggleSpecialty(specialty.id)" />
              <span>{{ specialty.nameAr }}</span>
            </label>
          }
        </div>

        @if (error()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          {{ busy() ? 'جارٍ إنشاء الحساب…' : 'إنشاء الحساب' }}
        </button>

        <p class="pm-auth__alt">
          لديك حساب بالفعل؟
          <a routerLink="/provider/login">سجّل الدخول</a>
        </p>
      </form>
    </div>
  `
})
export class ProviderRegisterComponent {
  readonly showPw = signal(false);
  readonly showConfirm = signal(false);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(ProviderAuthService);
  private readonly api = inject(PractiMedApiService);
  private readonly router = inject(Router);

  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly governorates = signal<Governorate[]>([]);
  readonly specialties = signal<Specialty[]>([]);
  readonly facilityTypes = signal<FacilityType[]>([]);
  readonly selectedSpecialties = signal<number[]>([]);

  readonly form = this.fb.group({
    fullName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', Validators.required],
    facilityNameAr: ['', Validators.required],
    facilityTypeId: [null as number | null, Validators.required],
    governorateId: [null as number | null, Validators.required],
    cityArea: ['', Validators.required],
    address: ['', Validators.required],
    descriptionAr: ['', Validators.required],
    phoneNumber: [''],
    website: ['']
  });

  constructor() {
    this.api.getGovernorates().subscribe((items) => this.governorates.set(items));
    this.api.getSpecialties().subscribe((items) => this.specialties.set(items));
    this.api.getFacilityTypes().subscribe((items) => this.facilityTypes.set(items));
  }

  toggleSpecialty(id: number): void {
    this.selectedSpecialties.update((current) =>
      current.includes(id) ? current.filter((item) => item !== id) : [...current, id]
    );
  }

  submit(): void {
    if (this.busy()) {
      return;
    }

    const value = this.form.getRawValue();
    if (this.form.invalid || this.selectedSpecialties().length === 0) {
      this.form.markAllAsTouched();
      this.error.set(this.selectedSpecialties().length === 0 ? 'اختر تخصصاً واحداً على الأقل.' : 'أكمل الحقول المطلوبة.');
      return;
    }

    if (value.password !== value.confirmPassword) {
      this.error.set('كلمتا المرور غير متطابقتين.');
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.auth
      .register({
        fullName: value.fullName!,
        email: value.email!,
        password: value.password!,
        confirmPassword: value.confirmPassword!,
        facilityNameAr: value.facilityNameAr!,
        facilityTypeId: value.facilityTypeId!,
        governorateId: value.governorateId!,
        cityArea: value.cityArea!,
        address: value.address!,
        descriptionAr: value.descriptionAr!,
        phoneNumber: value.phoneNumber || null,
        contactEmail: value.email!,
        website: value.website || null,
        specialtyIds: this.selectedSpecialties()
      })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.router.navigateByUrl('/provider');
        },
        error: (response) => {
          this.busy.set(false);
          this.error.set(response?.status === 409
            ? 'هذا البريد الإلكتروني مسجّل بالفعل.'
            : 'تعذّر إنشاء الحساب. راجع البيانات وحاول مرة أخرى.');
        }
      });
  }
}
