import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';

@Component({
  selector: 'app-provider-login',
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
<h1 class="pm-auth__title">دخول مقدمي الخدمة</h1>
        <p class="pm-auth__hint">سجّل الدخول لإدارة ملف منشأتك وأجهزتها وفرص التدريب.</p>

        <label class="pm-field">
          <span>البريد الإلكتروني</span>
          <input type="email" formControlName="email" autocomplete="username" dir="ltr" />
        </label>

        <label class="pm-field">
          <span>كلمة المرور</span>
          <input type="password" formControlName="password" autocomplete="current-password" dir="ltr" />
        </label>

        @if (error()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          {{ busy() ? 'جارٍ الدخول…' : 'دخول' }}
        </button>

        <p class="pm-auth__alt">
          ليس لديك حساب؟
          <a routerLink="/provider/register">سجّل منشأتك</a>
        </p>
      </form>
    </div>
  `
})
export class ProviderLoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(ProviderAuthService);
  private readonly router = inject(Router);

  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    const { email, password } = this.form.getRawValue();
    this.auth.login(email, password).subscribe({
      next: () => {
        this.busy.set(false);
        this.router.navigateByUrl('/provider');
      },
      error: (response) => {
        this.busy.set(false);
        this.error.set(response?.status === 401
          ? 'البريد الإلكتروني أو كلمة المرور غير صحيحة.'
          : 'تعذّر تسجيل الدخول. حاول مرة أخرى.');
      }
    });
  }
}
