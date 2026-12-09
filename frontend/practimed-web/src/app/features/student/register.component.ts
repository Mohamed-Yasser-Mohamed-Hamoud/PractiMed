import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { ACADEMIC_YEARS } from '../../core/student/student.models';
import { AuthTabsComponent } from '../../shared/components/auth-tabs/auth-tabs.component';
import { GoogleButtonComponent } from '../../shared/components/google-button/google-button.component';
import { accountConflict, conflictAccountType } from '../../shared/account-conflict';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-student-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AuthTabsComponent, GoogleButtonComponent],
  template: `
    <div class="pm-auth">
      <form class="pm-card pm-auth__card" [formGroup]="form" (ngSubmit)="submit()">
      <app-auth-tabs mode="register" active="student" />
                <img
          src="/images/logo-mark.png"
          width="512"
          height="512"
          alt=""
          aria-hidden="true"
          class="pm-auth__logo"
        />
<h1 class="pm-auth__title">إنشاء حساب طالب</h1>
        <p class="pm-auth__hint">
          حساب واحد يكفي: المنشآت التي تتعامل معها تسجّل تقييمها على ملفك، وتظهر لك هنا.
          لا يوجد كود تحقق، فقط بريد إلكتروني وكلمة مرور.
        </p>

        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>الاسم الكامل</span>
            <input type="text" formControlName="fullName" autocomplete="name" />
          </label>
          <label class="pm-field">
            <span>البريد الإلكتروني</span>
            <input type="email" formControlName="email" autocomplete="email" dir="ltr" />
          </label>
          <label class="pm-field">
            <span>رقم الموبايل</span>
            <input type="tel" formControlName="phoneNumber" autocomplete="tel" dir="ltr" />
          </label>
          <label class="pm-field">
            <span>الجامعة</span>
            <input type="text" formControlName="university" />
          </label>
          <label class="pm-field">
            <span>السنة الدراسية</span>
            <select formControlName="academicYear">
              @for (year of years; track year.value) {
                <option [ngValue]="year.value">{{ year.label }}</option>
              }
            </select>
          </label>
          <label class="pm-field">
            <span>كلمة المرور</span>
            <div class="pm-password">
            <input [type]="showPw() ? 'text' : 'password'" formControlName="password" autocomplete="new-password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showPw.set(!showPw())"
              [attr.aria-label]="showPw() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showPw() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
          </label>
          <label class="pm-field">
            <span>تأكيد كلمة المرور</span>
            <div class="pm-password">
            <input [type]="showConfirm() ? 'text' : 'password'" formControlName="confirmPassword" autocomplete="new-password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showConfirm.set(!showConfirm())"
              [attr.aria-label]="showConfirm() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showConfirm() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
          </label>
        </div>

        @if (error()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
        }

        @if (accountHint(); as hint) {
          <p class="pm-alert pm-alert--info">
            {{ hint.text }}
            <a [routerLink]="hint.href">{{ hint.label }}</a>
          </p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          {{ busy() ? 'جارٍ إنشاء الحساب…' : 'إنشاء الحساب' }}
        </button>

        <app-google-button [clientId]="googleClientId" role="student" (credential)="onGoogle($event)" />

        <p class="pm-auth__alt">
          لديك حساب بالفعل؟
          <a routerLink="/student/login">سجّل الدخول</a>
        </p>
      </form>
    </div>
  `
})
export class StudentRegisterComponent {
  readonly showPw = signal(false);
  readonly googleClientId = environment.googleClientId;
  readonly showConfirm = signal(false);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(StudentAuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly years = ACADEMIC_YEARS;
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly accountHint = signal<{ text: string; href: string; label: string } | null>(null);

  constructor() {
    // Google sends the browser back here when it could not sign the person in.
    const google = this.route.snapshot.queryParamMap.get('google');
    if (google === 'account') {
      this.accountHint.set(accountConflict(this.route.snapshot.queryParamMap.get('as')));
    } else if (google === 'failed') {
      this.error.set('تعذّر إكمال الدخول بجوجل. حاول مرة أخرى.');
    }
  }


  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(3)]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: ['', [Validators.required, Validators.minLength(6)]],
    university: ['', [Validators.required, Validators.minLength(2)]],
    academicYear: [1, [Validators.required]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required]]
  });

  submit(): void {
    if (this.busy()) {
      return;
    }

    const value = this.form.getRawValue();
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('أكمل الحقول المطلوبة. كلمة المرور ٨ أحرف على الأقل.');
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
        fullName: value.fullName,
        email: value.email,
        phoneNumber: value.phoneNumber,
        university: value.university,
        academicYear: value.academicYear,
        password: value.password,
        confirmPassword: value.confirmPassword
      })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.router.navigateByUrl('/student');
        },
        error: (response) => {
          this.busy.set(false);
          this.error.set(
            response?.status === 409
              ? 'هذا البريد الإلكتروني مسجّل بالفعل. جرّب تسجيل الدخول.'
              : 'تعذّر إنشاء الحساب. راجع البيانات وحاول مرة أخرى.'
          );
        }
      });
  }
  onGoogle(idToken: string): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.auth.googleSignIn(idToken).subscribe({
      next: () => {
        this.busy.set(false);
        this.router.navigateByUrl('/student');
      },
      error: (response) => {
        this.busy.set(false);
        const conflict = conflictAccountType(response);
        if (conflict) {
          this.accountHint.set(accountConflict(conflict));
          return;
        }
        this.error.set(response?.error?.detail ?? 'تعذّر الدخول بجوجل. حاول مرة أخرى.');
      }
    });
  }
}
