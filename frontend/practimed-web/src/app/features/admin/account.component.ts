import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AdminAuthService } from '../../core/admin/admin-auth.service';

/** The signed-in admin changes his own password here. The session ends when it succeeds. */
@Component({
  selector: 'app-admin-account',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="pm-card pm-card--pad">
      <h1 class="pm-card__title">كلمة المرور</h1>
      <p class="pm-text-muted">
        غيّر كلمة مرور حسابك. بعد الحفظ تنتهي كل الجلسات المفتوحة بكلمة المرور القديمة، ومنها هذه الجلسة،
        وتدخل من جديد بكلمة المرور الجديدة.
      </p>

      <form [formGroup]="form" (ngSubmit)="submit()" class="pm-form">
        <label class="pm-field">
          <span>كلمة المرور الحالية</span>
          <input type="password" formControlName="currentPassword" autocomplete="current-password" dir="ltr" />
        </label>
        <label class="pm-field">
          <span>كلمة المرور الجديدة</span>
          <input type="password" formControlName="newPassword" autocomplete="new-password" dir="ltr" />
          <small class="pm-text-muted">١٢ حرفاً على الأقل، بحرف كبير وحرف صغير ورقم ورمز.</small>
        </label>
        <label class="pm-field">
          <span>تأكيد كلمة المرور الجديدة</span>
          <input type="password" formControlName="confirmPassword" autocomplete="new-password" dir="ltr" />
        </label>

        @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
        @if (done()) { <p class="pm-alert pm-alert--success">تم تغيير كلمة المرور. ادخل بكلمة المرور الجديدة.</p> }

        <div class="pm-form__actions">
          <button type="submit" class="pm-btn pm-btn--primary" [disabled]="saving() || form.invalid">
            {{ saving() ? 'جارٍ الحفظ…' : 'حفظ كلمة المرور' }}
          </button>
        </div>
      </form>
    </section>
  `
})
export class AdminAccountComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AdminAuthService);
  private readonly router = inject(Router);

  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly done = signal(false);

  readonly form = this.fb.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [Validators.required]],
    confirmPassword: ['', [Validators.required]]
  });

  submit(): void {
    if (this.saving()) {
      return;
    }

    const { currentPassword, newPassword, confirmPassword } = this.form.getRawValue();

    if (newPassword !== confirmPassword) {
      this.error.set('كلمتا المرور غير متطابقتين.');
      return;
    }

    this.saving.set(true);
    this.error.set(null);

    this.auth.changePassword(currentPassword, newPassword, confirmPassword).subscribe({
      next: () => {
        this.saving.set(false);
        this.done.set(true);
        setTimeout(() => this.router.navigateByUrl('/admin/login'), 2200);
      },
      error: (response) => {
        this.saving.set(false);
        this.error.set(this.readError(response));
      }
    });
  }

  /** The API states the real reason (wrong current password, weak password); show that before a generic line. */
  private readError(response: { error?: { detail?: string; errors?: Record<string, string[]> } }): string {
    const errors = response?.error?.errors;
    if (errors) {
      const first = Object.values(errors)[0];
      if (first && first.length > 0) {
        return first[0];
      }
    }

    return response?.error?.detail ?? 'تعذّر تغيير كلمة المرور. حاول مرة أخرى.';
  }
}
