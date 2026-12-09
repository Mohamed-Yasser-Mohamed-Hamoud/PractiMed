import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { describeHttpError } from '../../core/http-error';
import { AuthTabsComponent } from '../../shared/components/auth-tabs/auth-tabs.component';
import { LangSwitchComponent } from '../../shared/components/lang-switch/lang-switch.component';

/** Sign-in for the admin panel. There is no registration link on purpose: accounts are created by a Super Admin. */
@Component({
  selector: 'app-admin-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, LangSwitchComponent, AuthTabsComponent],
  template: `
    <section class="pm-admin-auth">
      <form class="pm-card pm-admin-auth__card" [formGroup]="form" (ngSubmit)="submit()">
        <div class="pm-admin-auth__cardtop"><app-lang-switch /></div>
        <app-auth-tabs mode="login" active="admin" />
        <div class="pm-admin-auth__head">
          <img
            src="/images/logo-mark.png"
            width="512"
            height="512"
            alt=""
            aria-hidden="true"
            class="pm-auth__logo"
          />
          <h1 class="pm-page-title">لوحة إدارة PractiMed</h1>
          <p class="pm-text-muted">الدخول مخصص لمديري المنصة فقط.</p>
        </div>

        <label class="pm-field">
          <span>البريد الإلكتروني</span>
          <input type="email" formControlName="email" autocomplete="username" dir="ltr" />
        </label>

        <label class="pm-field">
          <span>كلمة المرور</span>
          <div class="pm-password">
            <input [type]="showPw() ? 'text' : 'password'" formControlName="password" autocomplete="current-password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showPw.set(!showPw())"
              [attr.aria-label]="showPw() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showPw() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
        </label>

        <a routerLink="/admin/forgot-password" class="pm-admin-auth__forgot">نسيت كلمة المرور؟</a>

        @if (error()) {
          <p class="pm-alert pm-alert--error">{{ error() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary pm-btn--full" [disabled]="busy() || form.invalid">
          {{ busy() ? 'جارٍ الدخول…' : 'دخول' }}
        </button>

        <p class="pm-admin-auth__note">
          لا يوجد تسجيل عام لحسابات الإدارة. حساب المدير الأعلى يُنشأ مرة واحدة عبر شاشة التهيئة المحمية،
          وبقية الحسابات ينشئها المدير الأعلى من قسم «فريق الإدارة».
        </p>
        <a routerLink="/" class="pm-link-btn">العودة إلى الموقع</a>
      </form>
    </section>
  `
})
export class AdminLoginComponent {
  readonly showPw = signal(false);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AdminAuthService);
  private readonly router = inject(Router);

  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid || this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    const { email, password } = this.form.getRawValue();

    this.auth.login(email!, password!).subscribe({
      next: () => {
        this.busy.set(false);
        this.router.navigateByUrl('/admin', { replaceUrl: true });
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }
}
