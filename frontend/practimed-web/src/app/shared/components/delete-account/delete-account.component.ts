import { Component, Input, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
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

  readonly form = this.fb.nonNullable.group({
    confirmText: ['', Validators.required]
  });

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
    this.form.reset({ confirmText: '' });
    this.confirming.set(true);
  }

  cancel(): void {
    if (this.busy()) {
      return;
    }
    this.confirming.set(false);
    this.failure.set(null);
    this.serverErrors.set({});
    this.form.reset({ confirmText: '' });
  }

  error(name: 'confirmText'): string | null {
    const fromServer = this.serverErrors()[name];
    if (fromServer) {
      return fromServer;
    }
    const control = this.form.controls[name];
    if (!control.invalid || !control.touched) {
      return null;
    }
    return 'اكتب كلمة «حذف».';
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

    const { confirmText } = this.form.getRawValue();
    const call = this.role === 'provider'
      ? this.provider.deleteAccount(confirmText)
      : this.student.deleteAccount(confirmText);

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
