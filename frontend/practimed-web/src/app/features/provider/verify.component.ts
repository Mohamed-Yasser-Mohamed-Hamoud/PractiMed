import { Component, inject, signal, OnDestroy } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';
import { fieldErrors, formFailureMessage } from '../../shared/form-errors';

/**
 * The page the code lands on: the person types the six digits from the email and the account opens.
 * Nothing here decides who they are; the API checks the code against the one it stored.
 */
@Component({
  selector: 'app-provider-verify',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="pm-auth">
      <form class="pm-card pm-auth__card" [formGroup]="form" (ngSubmit)="submit()">
        <img
          src="/images/logo-mark.png"
          width="512"
          height="512"
          alt=""
          aria-hidden="true"
          class="pm-auth__logo"
        />
        <h1 class="pm-auth__title">تأكيد البريد الإلكتروني</h1>
        <p class="pm-auth__hint">
          أرسلنا كوداً من ٦ أرقام إلى بريدك. أدخله هنا ليُفتح حساب المنشأة.
          الكود صالح ١٥ دقيقة، ولمرة واحدة.
        </p>

        <label class="pm-field">
          <span>البريد الإلكتروني</span>
          <input type="email" formControlName="email" autocomplete="email" dir="ltr" />
        </label>

        <label class="pm-field">
          <span>الكود</span>
          <input
            type="text"
            formControlName="code"
            inputmode="numeric"
            autocomplete="one-time-code"
            maxlength="6"
            dir="ltr"
            class="pm-code-input"
          />
          @if (fieldError('code'); as msg) {
            <small class="pm-field__error">{{ msg }}</small>
          }
        </label>

        @if (error()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
        }
        @if (notice()) {
          <p class="pm-alert pm-alert--info">{{ notice() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          {{ busy() ? 'جارٍ التأكيد…' : 'تأكيد وفتح الحساب' }}
        </button>

        <button
          type="button"
          class="pm-btn pm-btn--ghost"
          [disabled]="resending() || cooldown() > 0"
          (click)="resend()"
        >
          @if (resending()) {
            جارٍ الإرسال…
          } @else if (cooldown() > 0) {
            أعد الإرسال بعد {{ cooldown() }} ثانية
          } @else {
            إرسال كود جديد
          }
        </button>

        <p class="pm-auth__alt">
          لديك حساب مؤكد؟
          <a routerLink="/provider/login">سجّل الدخول</a>
        </p>
      </form>
    </div>
  `
})
export class ProviderVerifyComponent implements OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(ProviderAuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly busy = signal(false);
  readonly resending = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly cooldown = signal(0);
  readonly serverErrors = signal<Record<string, string>>({});

  private timer: ReturnType<typeof setInterval> | null = null;

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    code: ['', [Validators.required, Validators.pattern(/^[0-9]{6}$/)]]
  });

  constructor() {
    const email = this.route.snapshot.queryParamMap.get('email') ?? '';
    if (email) {
      this.form.controls.email.setValue(email);
    }
    if (this.route.snapshot.queryParamMap.get('sent') === '0') {
      this.error.set('أنشأنا الحساب لكن إرسال الكود تعذّر. اضغط «إرسال كود جديد».');
    }
  }

  fieldError(name: string): string | null {
    const fromServer = this.serverErrors()[name];
    if (fromServer) {
      return fromServer;
    }
    const control = this.form.get(name);
    if (!control || !control.invalid || !control.touched) {
      return null;
    }
    return name === 'code' ? 'اكتب الأرقام الستة كما وصلت في البريد.' : 'اكتب بريداً إلكترونياً صحيحاً.';
  }

  submit(): void {
    if (this.busy()) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { email, code } = this.form.getRawValue();
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    this.serverErrors.set({});

    this.auth.verifyCode(email.trim(), code.trim()).subscribe({
      next: () => {
        this.busy.set(false);
        this.router.navigateByUrl('/', { replaceUrl: true });
      },
      error: (response) => {
        this.busy.set(false);
        const fromServer = fieldErrors(response);
        this.serverErrors.set(fromServer);
        const first = Object.values(fromServer)[0];
        this.error.set(first ?? formFailureMessage(response, 'تعذّر تأكيد الكود. حاول مرة أخرى.'));
      }
    });
  }

  resend(): void {
    if (this.resending() || this.cooldown() > 0) {
      return;
    }

    const email = this.form.controls.email.value.trim();
    if (!email) {
      this.form.controls.email.markAsTouched();
      return;
    }

    this.resending.set(true);
    this.error.set(null);
    this.notice.set(null);

    this.auth.resendCode(email).subscribe({
      next: (result) => {
        this.resending.set(false);
        if (result.sent) {
          this.notice.set('أرسلنا كوداً جديداً. راجع بريدك (ومجلد الرسائل غير المرغوبة).');
          this.startCooldown(60);
        } else {
          this.error.set('تعذّر إرسال الكود الآن. حاول بعد قليل.');
        }
      },
      error: (response) => {
        this.resending.set(false);
        this.error.set(formFailureMessage(response, 'تعذّر إرسال الكود الآن. حاول بعد قليل.'));
      }
    });
  }

  ngOnDestroy(): void {
    if (this.timer) {
      clearInterval(this.timer);
    }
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
