import { Component, HostListener, inject, signal } from '@angular/core';
import { LeaveConfirmService } from '../../core/leave-confirm/leave-confirm.service';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { FacilityType, Governorate, Specialty } from '../../core/models/practimed.models';
import { AuthTabsComponent } from '../../shared/components/auth-tabs/auth-tabs.component';
import { fieldErrors, formFailureMessage } from '../../shared/form-errors';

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
          الحقول المعلَّمة بـ <span class="pm-field__req">*</span> مطلوبة، والقواعد مكتوبة تحت كل حقل.
        </p>

        <h2 class="pm-auth__section">بيانات المسؤول</h2>
        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>الاسم الكامل <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="fullName" />
            <small class="pm-field__hint">{{ hint('fullName') }}</small>
            @if (fieldError('fullName'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>البريد الإلكتروني <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="email" formControlName="email" dir="ltr" />
            <small class="pm-field__hint">{{ hint('email') }}</small>
            @if (fieldError('email'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>كلمة المرور <span class="pm-field__req" aria-hidden="true">*</span></span>
            <div class="pm-password">
            <input [type]="showPw() ? 'text' : 'password'" formControlName="password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showPw.set(!showPw())"
              [attr.aria-label]="showPw() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showPw() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
            <small class="pm-field__hint">{{ hint('password') }}</small>
            @if (fieldError('password'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>تأكيد كلمة المرور <span class="pm-field__req" aria-hidden="true">*</span></span>
            <div class="pm-password">
            <input [type]="showConfirm() ? 'text' : 'password'" formControlName="confirmPassword" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showConfirm.set(!showConfirm())"
              [attr.aria-label]="showConfirm() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showConfirm() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
            <small class="pm-field__hint">{{ hint('confirmPassword') }}</small>
            @if (fieldError('confirmPassword'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
        </div>

        <h2 class="pm-auth__section">بيانات المنشأة</h2>
        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>اسم المنشأة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="facilityNameAr" />
            <small class="pm-field__hint">{{ hint('facilityNameAr') }}</small>
            @if (fieldError('facilityNameAr'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>نوع المنشأة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <select formControlName="facilityTypeId">
              <option [ngValue]="null" disabled>اختر النوع</option>
              @for (type of facilityTypes(); track type.id) {
                <option [ngValue]="type.id">{{ type.nameAr }}</option>
              }
            </select>
            <small class="pm-field__hint">{{ hint('facilityTypeId') }}</small>
            @if (fieldError('facilityTypeId'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>المحافظة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <select formControlName="governorateId">
              <option [ngValue]="null" disabled>اختر المحافظة</option>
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
          <label class="pm-field pm-field--full">
            <span>العنوان <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="address" />
            <small class="pm-field__hint">{{ hint('address') }}</small>
            @if (fieldError('address'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field pm-field--full">
            <span>وصف المنشأة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <textarea rows="3" formControlName="descriptionAr"></textarea>
            <small class="pm-field__hint">{{ hint('descriptionAr') }}</small>
            @if (fieldError('descriptionAr'); as msg) {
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
            <span>الموقع الإلكتروني (اختياري)</span>
            <input type="url" formControlName="website" dir="ltr" />
            <small class="pm-field__hint">{{ hint('website') }}</small>
            @if (fieldError('website'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
        </div>

        <h2 class="pm-auth__section" id="pm-specialties">التخصصات</h2>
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
        @if (fieldError('specialtyIds'); as msg) {
          <small class="pm-field__error">{{ msg }}</small>
        }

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
  /** Set once the form has been accepted, so leaving right after that never asks. */
  readonly submitted = signal(false);
  private readonly leaveConfirm = inject(LeaveConfirmService);

  /** Only text the person typed counts; a dropdown sitting on its default is not unsaved work. */
  hasInput(): boolean {
    return Object.values(this.form.getRawValue() as unknown as Record<string, unknown>).some(
      (value) => typeof value === 'string' && value.trim().length > 0
    );
  }

  /**
   * Called by the router guard for every way out of this page: a link, the browser's back, or the
   * phone's back button. The page waits on the answer instead of losing what was typed.
   */
  canLeave(): boolean | Promise<boolean> {
    if (this.submitted() || !this.hasInput()) {
      return true;
    }

    return this.leaveConfirm.ask('لو خرجت من الصفحة دلوقتي، اللي كتبته فيها هيضيع. تحب تخرج؟');
  }

  /** Closing the tab or reloading cannot wait for an answer, so the browser asks in its own way. */
  @HostListener('window:beforeunload', ['$event'])
  warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (!this.submitted() && this.hasInput()) {
      event.preventDefault();
      event.returnValue = '';
    }
  }

  readonly error = signal<string | null>(null);
  readonly governorates = signal<Governorate[]>([]);
  readonly specialties = signal<Specialty[]>([]);
  readonly facilityTypes = signal<FacilityType[]>([]);
  readonly selectedSpecialties = signal<number[]>([]);
  /** What the API said about each field, so the person sees the rule he broke, not a bare 400. */
  readonly serverErrors = signal<Record<string, string>>({});

  /**
   * The rules, written on the form instead of hidden on the server. Every line here mirrors a rule
   * in RegisterProviderRequest, so a person can meet them before pressing the button.
   */
  private readonly rules: Record<string, { hint: string; error: string }> = {
    fullName: { hint: 'مطلوب · ٣ أحرف على الأقل', error: 'اكتب الاسم الكامل، ٣ أحرف على الأقل.' },
    email: { hint: 'مطلوب · مثل name@example.com', error: 'اكتب بريداً إلكترونياً صحيحاً.' },
    password: { hint: 'مطلوب · ٨ أحرف على الأقل', error: 'كلمة المرور ٨ أحرف على الأقل.' },
    confirmPassword: { hint: 'مطلوب · نفس كلمة المرور', error: 'أعد كتابة كلمة المرور كما هي.' },
    facilityNameAr: { hint: 'مطلوب · ٣ أحرف على الأقل', error: 'اسم المنشأة ٣ أحرف على الأقل.' },
    facilityTypeId: { hint: 'مطلوب · اختر من القائمة', error: 'اختر نوع المنشأة.' },
    governorateId: { hint: 'مطلوب · اختر من القائمة', error: 'اختر المحافظة.' },
    cityArea: { hint: 'مطلوب · مثل: مدينة نصر', error: 'اكتب المدينة أو المنطقة.' },
    address: { hint: 'مطلوب · الشارع والتفاصيل', error: 'اكتب العنوان.' },
    descriptionAr: {
      hint: 'مطلوب · ٢٠ حرفاً على الأقل، ويمكنك الكتابة بالتفصيل',
      error: 'الوصف ٢٠ حرفاً على الأقل. اكتب سطراً أو سطرين عن المنشأة.'
    },
    phoneNumber: { hint: 'اختياري · حتى ٣٠ رقماً', error: 'رقم الهاتف أطول من المسموح.' },
    website: { hint: 'اختياري · رابط الموقع إن وُجد', error: 'الرابط أطول من المسموح.' }
  };

  readonly form = this.fb.group({
    fullName: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(200)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(100)]],
    confirmPassword: ['', Validators.required],
    facilityNameAr: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(200)]],
    facilityTypeId: [null as number | null, Validators.required],
    governorateId: [null as number | null, Validators.required],
    cityArea: ['', [Validators.required, Validators.maxLength(120)]],
    address: ['', [Validators.required, Validators.maxLength(300)]],
    descriptionAr: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(2000)]],
    phoneNumber: ['', Validators.maxLength(30)],
    website: ['', Validators.maxLength(200)]
  });

  constructor() {
    this.api.getGovernorates().subscribe((items) => this.governorates.set(items));
    this.api.getSpecialties().subscribe((items) => this.specialties.set(items));
    this.api.getFacilityTypes().subscribe((items) => this.facilityTypes.set(items));

    // A field the person is fixing stops showing its old message.
    this.form.valueChanges.subscribe(() => {
      const stale = this.serverErrors();
      if (Object.keys(stale).length === 0) {
        return;
      }
      const remaining: Record<string, string> = {};
      for (const [key, message] of Object.entries(stale)) {
        const control = this.form.get(key);
        if (control?.dirty && control.valid) {
          continue;
        }
        remaining[key] = message;
      }
      this.serverErrors.set(remaining);
    });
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
    if (name === 'specialtyIds') {
      return null;
    }
    const control = this.form.get(name);
    if (!control || !control.invalid || !control.touched) {
      return null;
    }
    return this.rules[name]?.error ?? 'راجع هذا الحقل.';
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
      const missingSpecialty = this.selectedSpecialties().length === 0;
      if (missingSpecialty) {
        this.serverErrors.update((current) => ({
          ...current,
          specialtyIds: 'اختر تخصصاً واحداً على الأقل.'
        }));
      }
      // Say it next to the button and go to the field, so the button never looks dead.
      this.error.set(
        missingSpecialty && this.form.valid
          ? 'اختر تخصصاً واحداً على الأقل للمنشأة قبل إنشاء الحساب.'
          : 'راجع الحقول المعلَّمة بالأحمر قبل إنشاء الحساب.'
      );
      this.scrollToProblem(missingSpecialty);
      return;
    }

    if (value.password !== value.confirmPassword) {
      this.serverErrors.update((current) => ({
        ...current,
        confirmPassword: 'كلمتا المرور غير متطابقتين.'
      }));
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.serverErrors.set({});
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
        next: (pending) => {
          this.busy.set(false);
          this.submitted.set(true);
          // The account exists but is closed until the emailed code is entered.
          this.router.navigate(['/provider/verify'], {
            queryParams: { email: pending.email, sent: pending.emailSent ? '1' : '0' }
          });
        },
        error: (response) => {
          this.busy.set(false);
          if (response?.status === 409) {
            this.error.set('هذا البريد الإلكتروني مسجّل بالفعل. جرّب تسجيل الدخول أو استخدم بريداً آخر.');
            return;
          }

          const fromServer = fieldErrors(response);
          const owned = Object.keys(fromServer).filter((key) => this.form.contains(key));
          const orphan = Object.entries(fromServer).filter(([key]) => !this.form.contains(key));

          this.serverErrors.set(fromServer);
          this.form.markAllAsTouched();

          if (owned.length > 0) {
            // The message sits next to the field it belongs to; no generic banner needed.
            this.error.set(null);
            return;
          }

          this.error.set(
            orphan[0]?.[1] ??
              formFailureMessage(response, 'تعذّر إنشاء الحساب الآن. راجع البيانات وحاول مرة أخرى.')
          );
        }
      });
  }

  /** Bring the field that is holding the form back into view. */
  private scrollToProblem(missingSpecialty: boolean): void {
    const target = missingSpecialty
      ? document.getElementById('pm-specialties')
      : (document.querySelector('form .ng-invalid') as HTMLElement | null);
    target?.scrollIntoView({ behavior: 'smooth', block: 'center' });
  }
}
