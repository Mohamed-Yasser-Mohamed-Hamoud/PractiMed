import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { describeHttpError } from '../../core/http-error';
import { LangSwitchComponent } from '../../shared/components/lang-switch/lang-switch.component';

/**
 * Password recovery for the admin panel. The platform sends no email, so there is no reset link:
 * the page states the two routes that really exist, and offers the recovery-key form only when the
 * operator has configured a key on the server.
 */
@Component({
  selector: 'app-admin-forgot-password',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, LangSwitchComponent],
  template: `
    <section class="pm-admin-auth">
      <div class="pm-admin-auth__top"><app-lang-switch /></div>
      <form class="pm-card pm-admin-auth__card" [formGroup]="form" (ngSubmit)="submit()">
        <div class="pm-admin-auth__head">
          <h1 class="pm-page-title">استعادة كلمة مرور الإدارة</h1>
          <p class="pm-text-muted">المنصة لا ترسل رسائل بريد إلكتروني بعد، لذلك لا يوجد رابط يُرسل إلى بريدك.</p>
        </div>

        <p class="pm-text-muted">الطريقان المتاحان:</p>
        <ul class="pm-admin-auth__routes">
          <li>اطلب من مسؤول الاستضافة أن يعيد تعيين كلمة مرورك.</li>
          <li>أو استخدم مفتاح الاستعادة الذي يضبطه مسؤول الاستضافة مع كلمة مرور جديدة في النموذج أدناه.</li>
        </ul>

        @if (configured() === false) {
          <p class="pm-alert pm-alert--info">الاستعادة بمفتاح الاستعادة غير مُهيّأة الآن. استخدم الطريق الأول.</p>
        }

        @if (configured() !== false) {
          <label class="pm-field">
            <span>البريد الإلكتروني</span>
            <input type="email" formControlName="email" autocomplete="username" dir="ltr" />
          </label>

          <label class="pm-field">
            <span>مفتاح الاستعادة</span>
            <input type="password" formControlName="recoveryKey" autocomplete="off" dir="ltr" />
          </label>

          <label class="pm-field">
            <span>كلمة المرور الجديدة</span>
            <input type="password" formControlName="newPassword" autocomplete="new-password" dir="ltr" />
          </label>

          <label class="pm-field">
            <span>تأكيد كلمة المرور</span>
            <input type="password" formControlName="confirmPassword" autocomplete="new-password" dir="ltr" />
          </label>

          @if (error()) {
            <p class="pm-alert pm-alert--error">{{ error() }}</p>
          }

          @if (done()) {
            <p class="pm-alert pm-alert--success">تم تعيين كلمة المرور. ادخل بكلمة المرور الجديدة.</p>
          }

          <button type="submit" class="pm-btn pm-btn--primary pm-btn--full" [disabled]="busy() || form.invalid">
            تعيين كلمة المرور
          </button>
        }

        <a routerLink="/admin/login" class="pm-link-btn">العودة إلى شاشة الدخول</a>
      </form>
    </section>
  `
})
export class AdminForgotPasswordComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AdminAuthService);

  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly done = signal(false);
  readonly configured = signal<boolean | null>(null);

  readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    recoveryKey: ['', [Validators.required]],
    newPassword: ['', [Validators.required]],
    confirmPassword: ['', [Validators.required]]
  });

  ngOnInit(): void {
    // The server no longer says whether a recovery key is configured, so the form is always offered
    // and the answer comes from the submit itself.
    this.configured.set(true);
  }

  /** The API states the real reason (wrong key, unknown email, weak password); show that before the generic copy. */
  private messageOf(err: unknown): string {
    if (err instanceof HttpErrorResponse) {
      const body = err.error as { detail?: string; errors?: Record<string, string[]> } | null;
      const detail = body?.detail;
      if (typeof detail === 'string' && detail.trim()) {
        return detail;
      }
      const firstError = body?.errors ? Object.values(body.errors).flat()[0] : undefined;
      if (firstError) {
        return firstError;
      }
    }

    return describeHttpError(err).message;
  }

  submit(): void {
    if (this.form.invalid || this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    const { email, recoveryKey, newPassword, confirmPassword } = this.form.getRawValue();

    this.auth.recover(email!, recoveryKey!, newPassword!, confirmPassword!).subscribe({
      next: () => {
        this.busy.set(false);
        this.done.set(true);
        this.form.reset();
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(this.messageOf(err));
      }
    });
  }
}
