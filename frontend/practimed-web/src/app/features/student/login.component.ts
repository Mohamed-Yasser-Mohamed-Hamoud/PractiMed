import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { AuthTabsComponent } from '../../shared/components/auth-tabs/auth-tabs.component';

@Component({
  selector: 'app-student-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AuthTabsComponent],
  template: `
    <div class="pm-auth">
      <form class="pm-card pm-auth__card" [formGroup]="form" (ngSubmit)="submit()">
      <app-auth-tabs mode="login" active="student" />
                <img
          src="/images/logo-mark.png"
          width="512"
          height="512"
          alt=""
          aria-hidden="true"
          class="pm-auth__logo"
        />
<h1 class="pm-auth__title">دخول الطلاب</h1>
        <p class="pm-auth__hint">
          سجّل الدخول بحسابك لمتابعة تعليقات المنشآت على ملفك.
        </p>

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

        @if (error()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ error() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          {{ busy() ? 'جارٍ الدخول…' : 'دخول' }}
        </button>

        <p class="pm-auth__alt">
          ليس لديك حساب؟
          <a routerLink="/student/register">أنشئ حساب طالب</a>
        </p>
        <p class="pm-auth__alt">
          تابع منشأة؟
          <a routerLink="/provider/login">دخول مقدمي الخدمة</a>
        </p>
      </form>
    </div>
  `
})
export class StudentLoginComponent {
  readonly showPw = signal(false);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(StudentAuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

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
        this.router.navigateByUrl(this.returnUrl());
      },
      error: (response) => {
        this.busy.set(false);
        this.error.set(
          response?.status === 401
            ? 'البريد الإلكتروني أو كلمة المرور غير صحيحة.'
            : 'تعذّر تسجيل الدخول. حاول مرة أخرى.'
        );
      }
    });
  }

  private returnUrl(): string {
    const requested = this.route.snapshot.queryParamMap.get('returnUrl');
    return requested && requested.startsWith('/student') ? requested : '/student';
  }
}
