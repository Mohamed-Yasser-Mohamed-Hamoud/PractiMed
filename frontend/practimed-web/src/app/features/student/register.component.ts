import { Component, HostListener, inject, signal } from '@angular/core';
import { LeaveConfirmService } from '../../core/leave-confirm/leave-confirm.service';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { ACADEMIC_YEARS } from '../../core/student/student.models';
import { AuthTabsComponent } from '../../shared/components/auth-tabs/auth-tabs.component';
import { GoogleButtonComponent } from '../../shared/components/google-button/google-button.component';
import { AccountConflict, accountConflict, conflictAccountType } from '../../shared/account-conflict';
import { fieldErrors, formFailureMessage } from '../../shared/form-errors';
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
          سنرسل كوداً من ٦ أرقام إلى بريدك؛ أدخله ليُفتح الحساب.
          الحقول المعلَّمة بـ <span class="pm-field__req">*</span> مطلوبة، والقواعد مكتوبة تحت كل حقل.
        </p>

        <div class="pm-grid pm-grid--2">
          <label class="pm-field">
            <span>الاسم الكامل <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="fullName" autocomplete="name" />
            <small class="pm-field__hint">{{ hint('fullName') }}</small>
            @if (fieldError('fullName'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>البريد الإلكتروني <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="email" formControlName="email" autocomplete="email" dir="ltr" />
            <small class="pm-field__hint">{{ hint('email') }}</small>
            @if (fieldError('email'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>رقم الموبايل <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="tel" formControlName="phoneNumber" autocomplete="tel" dir="ltr" />
            <small class="pm-field__hint">{{ hint('phoneNumber') }}</small>
            @if (fieldError('phoneNumber'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>الجامعة <span class="pm-field__req" aria-hidden="true">*</span></span>
            <input type="text" formControlName="university" />
            <small class="pm-field__hint">{{ hint('university') }}</small>
            @if (fieldError('university'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
          <label class="pm-field">
            <span>السنة الدراسية <span class="pm-field__req" aria-hidden="true">*</span></span>
            <select formControlName="academicYear">
              @for (year of years; track year.value) {
                <option [ngValue]="year.value">{{ year.label }}</option>
              }
            </select>
            <small class="pm-field__hint">{{ hint('academicYear') }}</small>
          </label>
          <label class="pm-field">
            <span>كلمة المرور <span class="pm-field__req" aria-hidden="true">*</span></span>
            <div class="pm-password">
            <input [type]="showPw() ? 'text' : 'password'" formControlName="password" autocomplete="new-password" dir="ltr" />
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
            <input [type]="showConfirm() ? 'text' : 'password'" formControlName="confirmPassword" autocomplete="new-password" dir="ltr" />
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

        @if (error()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
        }

        @if (accountHint(); as hint) {
          <p class="pm-alert pm-alert--info">
            {{ hint.text }}
            @if (hint.href) {
              <a [routerLink]="hint.href">{{ hint.label }}</a>
            }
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
  readonly accountHint = signal<AccountConflict | null>(null);
  /** What the API said about each field, so the person sees the rule he broke, not a bare 400. */
  readonly serverErrors = signal<Record<string, string>>({});

  /** The rules, written on the form instead of hidden on the server. */
  private readonly rules: Record<string, { hint: string; error: string }> = {
    fullName: { hint: 'مطلوب · ٣ أحرف على الأقل', error: 'اكتب الاسم الكامل، ٣ أحرف على الأقل.' },
    email: { hint: 'مطلوب · مثل name@example.com', error: 'اكتب بريداً إلكترونياً صحيحاً.' },
    phoneNumber: { hint: 'مطلوب · رقم الموبايل بصيغة ٠١xxxxxxxxx', error: 'اكتب رقم موبايل صحيح.' },
    university: { hint: 'مطلوب · اسم الجامعة', error: 'اكتب اسم الجامعة.' },
    academicYear: { hint: 'مطلوب · اختر السنة الدراسية', error: 'اختر السنة الدراسية.' },
    password: { hint: 'مطلوب · ٨ أحرف على الأقل', error: 'كلمة المرور ٨ أحرف على الأقل.' },
    confirmPassword: { hint: 'مطلوب · نفس كلمة المرور', error: 'أعد كتابة كلمة المرور كما هي.' }
  };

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

  constructor() {
    // Google sends the browser back here when it could not sign the person in.
    const google = this.route.snapshot.queryParamMap.get('google');
    if (google === 'account') {
      this.accountHint.set(accountConflict(this.route.snapshot.queryParamMap.get('as'), 'student'));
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
        fullName: value.fullName,
        email: value.email,
        phoneNumber: value.phoneNumber,
        university: value.university,
        academicYear: value.academicYear,
        password: value.password,
        confirmPassword: value.confirmPassword
      })
      .subscribe({
        next: (pending) => {
          this.busy.set(false);
          this.submitted.set(true);
          // The account exists but is closed until the emailed code is entered.
          this.router.navigate(['/student/verify'], {
            queryParams: { email: pending.email, sent: pending.emailSent ? '1' : '0' }
          });
        },
        error: (response) => {
          this.busy.set(false);
          if (response?.status === 409) {
            this.error.set('هذا البريد الإلكتروني مسجّل بالفعل. جرّب تسجيل الدخول.');
            return;
          }

          const fromServer = fieldErrors(response);
          const owned = Object.keys(fromServer).filter((key) => this.form.contains(key));
          const orphan = Object.entries(fromServer).filter(([key]) => !this.form.contains(key));

          this.serverErrors.set(fromServer);
          this.form.markAllAsTouched();

          if (owned.length > 0) {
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
  onGoogle(idToken: string): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.auth.googleSignIn(idToken).subscribe({
      next: () => {
        this.busy.set(false);
        this.router.navigateByUrl('/');
      },
      error: (response) => {
        this.busy.set(false);
        const conflict = conflictAccountType(response);
        if (conflict) {
          this.accountHint.set(accountConflict(conflict, 'student'));
          return;
        }
        this.error.set(response?.error?.detail ?? 'تعذّر الدخول بجوجل. حاول مرة أخرى.');
      }
    });
  }
}
