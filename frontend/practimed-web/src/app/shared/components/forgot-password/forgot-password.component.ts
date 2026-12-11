import { Component, HostListener, Input, inject, signal } from '@angular/core';
import { LeaveConfirmService } from '../../../core/leave-confirm/leave-confirm.service';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { StudentAuthService } from '../../../core/student/student-auth.service';
import { ProviderAuthService } from '../../../core/provider/provider-auth.service';
import { fieldErrors, formFailureMessage } from '../../form-errors';

/**
 * Forgotten password, in the same shape as the sign-up code page: type the address, take the code
 * from the email, choose a new password. The server decides everything; this page only asks.
 */
@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="pm-auth">
      <form class="pm-card pm-auth__card" [formGroup]="form" (ngSubmit)="step() === 1 ? sendCode() : reset()">
        <img
          src="/images/logo-mark.png"
          width="512"
          height="512"
          alt=""
          aria-hidden="true"
          class="pm-auth__logo"
        />
        <h1 class="pm-auth__title">نسيت كلمة المرور</h1>

        @if (step() === 1) {
          <p class="pm-auth__hint">
            اكتب بريدك الإلكتروني، وسنرسل كوداً من ٦ أرقام إلى هذا البريد. الكود صالح ١٥ دقيقة.
          </p>

          <label class="pm-field">
            <span>البريد الإلكتروني</span>
            <input type="email" formControlName="email" autocomplete="email" dir="ltr" />
            @if (error('email'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
        } @else {
          <p class="pm-auth__hint">
            أرسلنا كوداً من ٦ أرقام إلى <span dir="ltr">{{ form.controls.email.value }}</span>.
            اكتبه هنا واختر كلمة المرور الجديدة.
          </p>

          <label class="pm-field">
            <span>الكود</span>
            <input
              type="text"
              formControlName="code"
              inputmode="numeric"
              autocomplete="one-time-code"
              maxlength="6"
              dir="ltr"
            />
            @if (error('code'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>

          <label class="pm-field">
            <span>كلمة المرور الجديدة</span>
            <input type="password" formControlName="newPassword" autocomplete="new-password" dir="ltr" />
            <small class="pm-field__hint">٨ أحرف على الأقل</small>
            @if (error('newPassword'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>

          <label class="pm-field">
            <span>تأكيد كلمة المرور</span>
            <input type="password" formControlName="confirmPassword" autocomplete="new-password" dir="ltr" />
            @if (error('confirmPassword'); as msg) {
              <small class="pm-field__error">{{ msg }}</small>
            }
          </label>
        }

        @if (failure()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ failure() }}</p>
        }
        @if (notice()) {
          <p class="pm-alert pm-alert--info">{{ notice() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          @if (busy()) {
            جارٍ التنفيذ…
          } @else if (step() === 1) {
            أرسل الكود
          } @else {
            تعيين كلمة المرور والدخول
          }
        </button>

        @if (step() === 2) {
          <button type="button" class="pm-btn pm-btn--ghost" [disabled]="busy() || cooldown() > 0" (click)="sendCode(true)">
            @if (cooldown() > 0) {
              أعد الإرسال بعد {{ cooldown() }} ثانية
            } @else {
              إرسال كود جديد
            }
          </button>
        }

        <p class="pm-auth__alt">
          <a [routerLink]="loginPath">رجوع إلى تسجيل الدخول</a>
        </p>
      </form>
    </div>
  `
})
export class ForgotPasswordComponent {
  /** Which door this page belongs to; the two services own their own endpoints. */
  @Input({ required: true }) role: 'student' | 'provider' = 'student';

  private readonly fb = inject(FormBuilder);
  private readonly student = inject(StudentAuthService);
  private readonly provider = inject(ProviderAuthService);
  private readonly router = inject(Router);

  readonly step = signal<1 | 2>(1);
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

  readonly failure = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly cooldown = signal(0);
  readonly serverErrors = signal<Record<string, string>>({});

  private timer: ReturnType<typeof setInterval> | null = null;

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    code: [''],
    newPassword: [''],
    confirmPassword: ['']
  });

  get loginPath(): string {
    return this.role === 'provider' ? '/provider/login' : '/student/login';
  }

  error(name: 'email' | 'code' | 'newPassword' | 'confirmPassword'): string | null {
    const fromServer = this.serverErrors()[name];
    if (fromServer) {
      return fromServer;
    }
    const control = this.form.controls[name];
    if (!control.invalid || !control.touched) {
      return null;
    }
    switch (name) {
      case 'email':
        return 'اكتب بريداً إلكترونياً صحيحاً.';
      case 'code':
        return 'اكتب الأرقام الستة كما وصلت في البريد.';
      case 'newPassword':
        return 'كلمة المرور ٨ أحرف على الأقل.';
      default:
        return 'أعد كتابة كلمة المرور كما هي.';
    }
  }

  sendCode(resend = false): void {
    if (this.busy()) {
      return;
    }

    const email = this.form.controls.email.value.trim();
    if (!email || this.form.controls.email.invalid) {
      this.form.controls.email.markAsTouched();
      return;
    }

    this.busy.set(true);
    this.failure.set(null);
    this.notice.set(null);
    this.serverErrors.set({});

    const call: Observable<{ sent: boolean; googleOnly?: boolean; message?: string }> = this.role === 'provider'
      ? this.provider.forgotPassword(email)
      : this.student.forgotPassword(email);

    call.subscribe({
      next: (result) => {
        this.busy.set(false);
        if (result.googleOnly) {
          this.failure.set(
            'هذا الحساب أُنشئ بالدخول بجوجل وليس له كلمة مرور. استخدم زر «الدخول بجوجل» في صفحة الدخول.'
          );
          return;
        }

        if (result.sent) {
          this.step.set(2);
          this.notice.set('أرسلنا الكود. راجع بريدك، ومجلد الرسائل غير المرغوبة إن لم تجده.');
          this.startCooldown(60);
          return;
        }

        this.failure.set(result.message ?? 'تعذّر إرسال الكود الآن. تأكد من البريد وحاول مرة أخرى.');
        if (resend) {
          this.startCooldown(60);
        }
      },
      error: (response: unknown) => {
        this.busy.set(false);
        this.failure.set(formFailureMessage(response, 'تعذّر إرسال الكود الآن. حاول مرة أخرى.'));
      }
    });
  }

  reset(): void {
    if (this.busy()) {
      return;
    }

    const { email, code, newPassword, confirmPassword } = this.form.getRawValue();
    if (!code.trim() || newPassword.length < 8) {
      this.form.controls.code.markAsTouched();
      this.form.controls.newPassword.markAsTouched();
      this.failure.set('اكتب الكود، وكلمة مرور من ٨ أحرف على الأقل.');
      return;
    }

    if (newPassword !== confirmPassword) {
      this.serverErrors.set({ confirmPassword: 'كلمتا المرور غير متطابقتين.' });
      return;
    }

    this.busy.set(true);
    this.failure.set(null);
    this.notice.set(null);
    this.serverErrors.set({});

    const call: Observable<unknown> = this.role === 'provider'
      ? this.provider.resetPassword(email.trim(), code.trim(), newPassword, confirmPassword)
      : this.student.resetPassword(email.trim(), code.trim(), newPassword, confirmPassword);

    call.subscribe({
      next: () => {
        this.busy.set(false);
        this.submitted.set(true);
        this.router.navigateByUrl('/', { replaceUrl: true });
      },
      error: (response: unknown) => {
        this.busy.set(false);
        const fromServer = fieldErrors(response);
        this.serverErrors.set(fromServer);
        this.failure.set(
          Object.values(fromServer)[0] ?? formFailureMessage(response, 'تعذّر تعيين كلمة المرور. حاول مرة أخرى.')
        );
      }
    });
  }

  private startCooldown(seconds: number): void {
    this.cooldown.set(seconds);
    if (this.timer) {
      clearInterval(this.timer);
    }
    this.timer = setInterval(() => {
      const next = this.cooldown() - 1;
      this.cooldown.set(next > 0 ? next : 0);
      if (next <= 0 && this.timer) {
        clearInterval(this.timer);
        this.timer = null;
      }
    }, 1000);
  }
}
