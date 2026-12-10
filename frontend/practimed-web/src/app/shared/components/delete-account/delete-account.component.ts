import { Component, Input, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { StudentAuthService } from '../../../core/student/student-auth.service';
import { ProviderAuthService } from '../../../core/provider/provider-auth.service';
import { fieldErrors } from '../../form-errors';

/**
 * Closing an account, on purpose. Two locks: the current password, and the word حذف typed by hand.
 * The list above the fields says exactly what goes, so nobody deletes a facility to find out.
 */
@Component({
  selector: 'app-delete-account',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="pm-card pm-card--pad pm-danger-zone">
      <h2 class="pm-card__title">حذف الحساب</h2>
      <p class="pm-text-muted">
        هذا الإجراء نهائي ولا يمكن التراجع عنه. لن نستطيع استرجاع الحساب بعد الحذف.
      </p>

      <ul class="pm-danger-zone__list">
        @for (line of lines(); track line) {
          <li>{{ line }}</li>
        }
      </ul>

      <form [formGroup]="form" (ngSubmit)="submit()" class="pm-danger-zone__form">
        <label class="pm-field">
          <span>كلمة المرور الحالية <span class="pm-field__req" aria-hidden="true">*</span></span>
          <input type="password" formControlName="password" dir="ltr" autocomplete="current-password" />
          <small class="pm-field__hint">مطلوب · للتأكد من أنك صاحب الحساب</small>
          @if (error('password'); as msg) {
            <small class="pm-field__error">{{ msg }}</small>
          }
        </label>

        <label class="pm-field">
          <span>اكتب كلمة «حذف» للتأكيد <span class="pm-field__req" aria-hidden="true">*</span></span>
          <input type="text" formControlName="confirmText" />
          <small class="pm-field__hint">مطلوب · اكتب حذف بالعربية</small>
          @if (error('confirmText'); as msg) {
            <small class="pm-field__error">{{ msg }}</small>
          }
        </label>

        @if (failure()) {
          <p class="pm-alert pm-alert--error" role="alert">{{ failure() }}</p>
        }

        <button type="submit" class="pm-btn pm-btn--danger" [disabled]="busy()">
          {{ busy() ? 'جارٍ الحذف…' : 'احذف حسابي نهائياً' }}
        </button>
      </form>
    </section>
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
  readonly failure = signal<string | null>(null);
  readonly serverErrors = signal<Record<string, string>>({});

  readonly form = this.fb.nonNullable.group({
    password: ['', Validators.required],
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

  error(name: 'password' | 'confirmText'): string | null {
    const fromServer = this.serverErrors()[name];
    if (fromServer) {
      return fromServer;
    }
    const control = this.form.controls[name];
    if (!control.invalid || !control.touched) {
      return null;
    }
    return name === 'password' ? 'اكتب كلمة المرور.' : 'اكتب كلمة «حذف».';
  }

  submit(): void {
    if (this.busy()) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.failure.set(null);
    this.serverErrors.set({});

    const { password, confirmText } = this.form.getRawValue();
    const call = this.role === 'provider'
      ? this.provider.deleteAccount(password, confirmText)
      : this.student.deleteAccount(password, confirmText);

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
            'تعذّر حذف الحساب الآن. تأكد من كلمة المرور وكلمة التأكيد وحاول مرة أخرى.'
        );
      }
    });
  }
}
