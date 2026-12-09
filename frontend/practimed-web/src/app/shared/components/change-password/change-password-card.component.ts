import { Component, Input, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { describeHttpError } from '../../../core/http-error';

/**
 * Change the signed-in account's password. One component so the student page and the provider
 * page behave exactly the same, including the show/hide control on all three fields.
 */
@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="pm-card">
      <h2 class="text-title-md">تغيير كلمة المرور</h2>

      <form [formGroup]="form" (ngSubmit)="submit()" class="pm-mt">
        <label class="pm-field">
          <span>كلمة المرور الحالية</span>
          <div class="pm-password">
            <input [type]="showCurrent() ? 'text' : 'password'" formControlName="currentPassword" autocomplete="current-password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showCurrent.set(!showCurrent())"
              [attr.aria-label]="showCurrent() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showCurrent() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
        </label>

        <label class="pm-field">
          <span>كلمة المرور الجديدة</span>
          <div class="pm-password">
            <input [type]="showNew() ? 'text' : 'password'" formControlName="newPassword" autocomplete="new-password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showNew.set(!showNew())"
              [attr.aria-label]="showNew() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showNew() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
        </label>

        <label class="pm-field">
          <span>تأكيد كلمة المرور الجديدة</span>
          <div class="pm-password">
            <input [type]="showConfirm() ? 'text' : 'password'" formControlName="confirmPassword" autocomplete="new-password" dir="ltr" />
            <button type="button" class="pm-password__eye" (click)="showConfirm.set(!showConfirm())"
              [attr.aria-label]="showConfirm() ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'">
              <span class="material-symbols-outlined" aria-hidden="true">{{ showConfirm() ? 'visibility_off' : 'visibility' }}</span>
            </button>
          </div>
        </label>

        @if (message(); as text) {
          <p class="pm-alert pm-alert--success" role="status">{{ text }}</p>
        }
        @if (error(); as text) {
          <p class="pm-alert pm-alert--error" role="alert">{{ text }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy()">
          {{ busy() ? 'جارٍ الحفظ…' : 'حفظ كلمة المرور الجديدة' }}
        </button>
      </form>
    </section>
  `
})
export class ChangePasswordCardComponent {
  @Input({ required: true }) change!: (current: string, next: string) => Observable<void>;

  private readonly fb = inject(FormBuilder);

  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly showCurrent = signal(false);
  readonly showNew = signal(false);
  readonly showConfirm = signal(false);

  readonly form = this.fb.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required]]
  });

  submit(): void {
    this.message.set(null);
    this.error.set(null);

    const { currentPassword, newPassword, confirmPassword } = this.form.getRawValue();

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('اكتب كلمة المرور الحالية، وكلمة مرور جديدة من 8 أحرف على الأقل.');
      return;
    }

    if (newPassword !== confirmPassword) {
      this.error.set('كلمتا المرور الجديدتان غير متطابقتين.');
      return;
    }

    this.busy.set(true);
    this.change(currentPassword, newPassword).subscribe({
      next: () => {
        this.busy.set(false);
        this.form.reset();
        this.message.set('تم تغيير كلمة المرور. استخدم كلمة المرور الجديدة في الدخول القادم.');
      },
      error: (failure) => {
        this.busy.set(false);
        this.error.set(describeHttpError(failure).message);
      }
    });
  }
}
