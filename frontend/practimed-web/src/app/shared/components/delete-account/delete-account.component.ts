import { Component, Input, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { StudentAuthService } from '../../../core/student/student-auth.service';
import { ProviderAuthService } from '../../../core/provider/provider-auth.service';
import { fieldErrors } from '../../form-errors';

/**
 * Closing an account, on purpose, from a button that sits next to sign-out. One click opens the
 * confirmation; the account goes only when the word حذف is typed in the box. No password is asked for,
 * because an account that signed in with Google has none.
 */
@Component({
  selector: 'app-delete-account',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <button type="button" class="pm-btn pm-btn--ghost" [disabled]="busy()" (click)="openConfirm()">
      حذف الحساب
    </button>

    @if (confirming()) {
      <div class="pm-confirm" role="dialog" aria-modal="true" aria-labelledby="pm-confirm-title">
        <div class="pm-confirm__panel pm-card pm-card--pad">
          <h2 class="pm-card__title" id="pm-confirm-title">حذف الحساب</h2>
          <p class="pm-text-muted">
            هذا الإجراء نهائي ولا يمكن التراجع عنه. لن نستطيع استرجاع الحساب بعد الحذف.
          </p>

          <ul class="pm-danger-zone__list">
            @for (line of lines(); track line) {
              <li>{{ line }}</li>
            }
          </ul>

          <form [formGroup]="form" (ngSubmit)="submit()">
            <label class="pm-field">
              <span>اكتب كلمة «حذف» لتأكيد الحذف <span class="pm-field__req" aria-hidden="true">*</span></span>
              <input type="text" formControlName="confirmText" autocomplete="off" />
              <small class="pm-field__hint">مطلوب · اكتب حذف بالعربية</small>
              @if (error('confirmText'); as msg) {
                <small class="pm-field__error">{{ msg }}</small>
              }
            </label>

            @if (hasPassword()) {
              <label class="pm-field">
                <span>كلمة المرور الحالية <span class="pm-field__req" aria-hidden="true">*</span></span>
                <input type="password" formControlName="currentPassword" autocomplete="current-password" dir="ltr" />
                <small class="pm-field__hint">مطلوب · كلمة المرور التي تدخل بها الآن</small>
                @if (error('currentPassword'); as msg) {
                  <small class="pm-field__error">{{ msg }}</small>
                }
              </label>
            } @else {
              <label class="pm-field">
                <span>كود التأكيد من بريدك <span class="pm-field__req" aria-hidden="true">*</span></span>
                <input type="text" formControlName="code" inputmode="numeric" maxlength="6" dir="ltr" />
                <small class="pm-field__hint">مطلوب · أرسل الكود أولاً ثم اكتبه هنا</small>
                @if (error('code'); as msg) {
                  <small class="pm-field__error">{{ msg }}</small>
                }
              </label>
              <button type="button" class="pm-btn pm-btn--ghost" [disabled]="sending() || cooldown() > 0" (click)="sendCode()">
                @if (sending()) {
                  جارٍ الإرسال…
                } @else if (cooldown() > 0) {
                  أعد الإرسال بعد {{ cooldown() }} ثانية
                } @else {
                  أرسل كوداً إلى بريدي
                }
              </button>
            }

            @if (failure()) {
              <p class="pm-alert pm-alert--error" role="alert">{{ failure() }}</p>
            }

            <div class="pm-actions">
              <button type="submit" class="pm-btn pm-btn--danger" [disabled]="busy()">
                {{ busy() ? 'جارٍ الحذف…' : 'تأكيد الحذف' }}
              </button>
              <button type="button" class="pm-btn pm-btn--ghost" [disabled]="busy()" (click)="cancel()">إلغاء</button>
            </div>
          </form>
        </div>
      </div>
    }
  `
})
export class DeleteAccountComponent {
  /** Which door the account came through. The two services own their own endpoints. */
  @Input({ required: true }) role: 'student' | 'provider' = 'student';

  private readonly fb = inject(FormBuilder);
  private readonly student = inject(StudentAuthService);
  private readonly provider = inject(ProviderAuthService);
  private readonly router = inject(Router);

  readonly busy = signal(false);
  readonly confirming = signal(false);
  readonly failure = signal<string | null>(null);
  readonly serverErrors = signal<Record<string, string>>({});

  readonly sending = signal(false);
  readonly cooldown = signal(0);
  private timer: ReturnType<typeof setInterval> | null = null;

  readonly form = this.fb.nonNullable.group({
    confirmText: ['', Validators.required],
    currentPassword: [''],
    code: ['']
  });

  /** Whether this account signs in with a password, or only through Google. */
  hasPassword(): boolean {
    const me = this.role === 'provider' ? this.provider.me() : this.student.me();
    return me?.hasPassword !== false;
  }

  lines(): string[] {
    if (this.role === 'provider') {
      return [
        'يُحذف حسابك وبيانات الدخول الخاصة بك نهائياً.',
        'تُحذف منشأتك مع ملفها التعريفي وتخصصاتها وصورها.',
        'تُحذف أجهزتك وفرص التدريب التي نشرتها، ومقالاتك.',
        'تُحذف تعليقاتك وتقييماتك، وكذلك التعليقات والتقييمات التي كتبها الطلاب عن منشأتك.',
        'يُحفظ سجلّ المدفوعات وإيصالاتها لدى الإدارة كسجلّ مالي، من دون ربطه باسمك أو بمنشأتك.',
        'إذا كان لديك طلب دفع قيد المراجعة، يتوقف الحذف حتى يُحسم الطلب.',
        'يبقى سجل عمليات الإدارة، لأنه يسجّل ما فعله فريق الإدارة وليس بياناتك الشخصية.',
        'يصبح بريدك الإلكتروني متاحاً للتسجيل من جديد بأي نوع حساب.'
      ];
    }
    return [
      'يُحذف حسابك وبيانات الدخول الخاصة بك نهائياً.',
      'يُحذف ملفك الشخصي وبياناتك الدراسية.',
      'تُحذف تعليقاتك وتقييماتك، وكذلك التعليقات التي كتبها آخرون على ملفك.',
      'يبقى سجل عمليات الإدارة، لأنه يسجّل ما فعله فريق الإدارة وليس بياناتك الشخصية.',
      'يصبح بريدك الإلكتروني متاحاً للتسجيل من جديد بأي نوع حساب.'
    ];
  }

  openConfirm(): void {
    this.failure.set(null);
    this.serverErrors.set({});
    this.form.reset({ confirmText: '', currentPassword: '', code: '' });
    this.confirming.set(true);
  }

  cancel(): void {
    if (this.busy()) {
      return;
    }
    this.confirming.set(false);
    this.failure.set(null);
    this.serverErrors.set({});
    this.form.reset({ confirmText: '', currentPassword: '', code: '' });
  }

  error(name: 'confirmText' | 'currentPassword' | 'code'): string | null {
    const fromServer = this.serverErrors()[name];
    if (fromServer) {
      return fromServer;
    }
    const control = this.form.controls[name];
    if (!control.invalid || !control.touched) {
      return null;
    }
    if (name === 'currentPassword') {
      return 'اكتب كلمة المرور الحالية.';
    }
    if (name === 'code') {
      return 'اكتب الكود الذي وصلك في البريد.';
    }
    return 'اكتب كلمة «حذف».';
  }

  /** Sends the deletion code, for an account with no password to type. */
  sendCode(): void {
    if (this.sending() || this.cooldown() > 0) {
      return;
    }

    this.sending.set(true);
    this.failure.set(null);
    const call: Observable<{ sent: boolean; message?: string }> =
      this.role === 'provider' ? this.provider.deleteCode() : this.student.deleteCode();
    call.subscribe({
      next: (result) => {
        this.sending.set(false);
        if (result.sent) {
          this.failure.set(null);
          this.startCooldown(60);
          return;
        }
        this.failure.set(result.message ?? 'تعذّر إرسال الكود الآن. حاول بعد قليل.');
      },
      error: () => {
        this.sending.set(false);
        this.failure.set('تعذّر إرسال الكود الآن. حاول بعد قليل.');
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

  submit(): void {
    if (this.busy()) {
      return;
    }
    if (this.form.invalid) {
      // Never let the button look dead: say what is missing.
      this.form.markAllAsTouched();
      this.failure.set('اكتب كلمة «حذف» في الخانة قبل الضغط على تأكيد الحذف.');
      return;
    }

    this.busy.set(true);
    this.failure.set(null);
    this.serverErrors.set({});

    const { confirmText, currentPassword, code } = this.form.getRawValue();
    if (this.hasPassword() && !currentPassword) {
      this.busy.set(false);
      this.form.controls.currentPassword.markAsTouched();
      this.failure.set('اكتب كلمة المرور الحالية لتأكيد الحذف.');
      return;
    }
    if (!this.hasPassword() && !code.trim()) {
      this.busy.set(false);
      this.form.controls.code.markAsTouched();
      this.failure.set('أرسل الكود إلى بريدك واكتبه هنا لتأكيد الحذف.');
      return;
    }

    const payload = this.hasPassword()
      ? { confirmText, currentPassword }
      : { confirmText, code: code.trim() };
    const call: Observable<void> = this.role === 'provider'
      ? this.provider.deleteAccount(payload)
      : this.student.deleteAccount(payload);

    call.subscribe({
      next: () => {
        this.busy.set(false);
        this.router.navigateByUrl('/');
      },
      error: (response) => {
        this.busy.set(false);
        const fromServer = fieldErrors(response);
        if (Object.keys(fromServer).length > 0) {
          this.serverErrors.set(fromServer);
          return;
        }
        this.failure.set(
          response?.error?.detail ??
            'تعذّر حذف الحساب الآن. تأكد من كلمة «حذف» في الخانة وحاول مرة أخرى.'
        );
      }
    });
  }
}
