import { Component, HostListener, inject, signal } from '@angular/core';
import { LeaveConfirmService } from '../../core/leave-confirm/leave-confirm.service';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { AuthTabsComponent } from '../../shared/components/auth-tabs/auth-tabs.component';
import { GoogleButtonComponent } from '../../shared/components/google-button/google-button.component';
import { AccountConflict, accountConflict, conflictAccountType } from '../../shared/account-conflict';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-student-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AuthTabsComponent, GoogleButtonComponent],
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

        @if (accountHint(); as hint) {
          <p class="pm-alert pm-alert--info">
            {{ hint.text }}
            @if (hint.href) {
              <a [routerLink]="hint.href">{{ hint.label }}</a>
            }
          </p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          {{ busy() ? 'جارٍ الدخول…' : 'دخول' }}
        </button>

        <app-google-button [clientId]="googleClientId" role="student" (credential)="onGoogle($event)" />

        <p class="pm-auth__alt">
          <a routerLink="/student/forgot-password">نسيت كلمة المرور؟</a>
        </p>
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
  readonly googleClientId = environment.googleClientId;
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(StudentAuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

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

  constructor() {
    // Google sends the browser back here when it could not sign the person in.
    const google = this.route.snapshot.queryParamMap.get('google');
    if (google === 'account') {
      this.accountHint.set(accountConflict(this.route.snapshot.queryParamMap.get('as'), 'student'));
    } else if (google === 'incomplete') {
      this.accountHint.set(accountConflict('student', 'student'));
    } else if (google === 'failed') {
      this.error.set('تعذّر إكمال الدخول بجوجل. حاول مرة أخرى.');
    }
  }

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
        this.submitted.set(true);
        this.router.navigateByUrl('/', { replaceUrl: true });
      },
      error: (response) => {
        this.busy.set(false);
        // A 403 with the verification flag means the account exists but its email is not proved yet:
        // send the person to the code page instead of leaving them at a dead end.
        if (response?.status === 403 && response?.error?.errors?.emailVerification) {
          this.router.navigate(['/student/verify'], { queryParams: { email } });
          return;
        }

        // A 403 carries the server's own reason, such as an account still waiting for confirmation.
        const detail = response?.error?.detail;
        this.error.set(
          response?.status === 401
            ? 'البريد الإلكتروني أو كلمة المرور غير صحيحة.'
            : (response?.status === 403 || response?.status === 429) && detail
              ? detail
              : 'تعذّر تسجيل الدخول. حاول مرة أخرى.'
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
        this.router.navigateByUrl('/', { replaceUrl: true });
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
