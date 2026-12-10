import { Component, computed, effect, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { ACADEMIC_YEARS, academicYearLabel } from '../../core/student/student.models';
import { describeHttpError } from '../../core/http-error';
import { ChangePasswordCardComponent } from '../../shared/components/change-password/change-password-card.component';
import { DeleteAccountComponent } from '../../shared/components/delete-account/delete-account.component';
import { ReviewsSectionComponent } from '../../shared/components/reviews/reviews-section.component';

/**
 * The student's own page: the fields they own, editable; the email they sign in with, shown locked;
 * their average score; and every comment they received.
 */
@Component({
  selector: 'app-student-profile',
  standalone: true,
  imports: [ReactiveFormsModule, ReviewsSectionComponent, ChangePasswordCardComponent, DeleteAccountComponent],
  template: `
    <h1 class="pm-page-title">ملفي</h1>

    @if (auth.me(); as me) {
      <section class="pm-card">
        <h2 class="pm-section-title">بياناتي</h2>

        <form [formGroup]="form" (ngSubmit)="save()" class="pm-profile-form">
          <label class="pm-field">
            <span>الاسم</span>
            <input type="text" formControlName="fullName" autocomplete="name" />
          </label>

          <label class="pm-field">
            <span>رقم الموبايل</span>
            <input type="tel" formControlName="phoneNumber" autocomplete="tel" dir="ltr" placeholder="01xxxxxxxxx" />
          </label>

          <label class="pm-field">
            <span>الجامعة</span>
            <input type="text" formControlName="university" autocomplete="organization" />
          </label>

          <label class="pm-field">
            <span>السنة الدراسية</span>
            <select formControlName="academicYear">
              <option [ngValue]="0" disabled>اختر السنة الدراسية</option>
              @for (year of years; track year.value) {
                <option [ngValue]="year.value">{{ year.label }}</option>
              }
            </select>
          </label>

          <div class="pm-field">
            <span>البريد الإلكتروني</span>
            <p class="pm-profile-locked" dir="ltr">{{ me.email }}</p>
            @if (isDemoAccount()) {
              <p><span class="pm-badge pm-badge--demo">طالب تجريبي</span></p>
            }
            <p class="pm-muted pm-profile-hint">البريد الإلكتروني هو هوية الدخول ولا يمكن تغييره من هنا.</p>
          </div>

          @if (error()) {
            <p class="pm-alert pm-alert--error">{{ error() }}</p>
          }
          @if (saved()) {
            <p class="pm-alert pm-alert--success">تم حفظ بياناتك.</p>
          }

          <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy() || form.invalid">
            {{ busy() ? 'جارٍ الحفظ…' : 'حفظ البيانات' }}
          </button>
        </form>

        <dl class="pm-facts pm-mt">
          <div>
            <dt>متوسط التقييم</dt>
            <dd>
              @if (me.averageRating !== null) {
                <strong>{{ me.averageRating }} من ٥</strong>
                <span class="pm-muted"> · {{ me.reviewCount }} تعليق</span>
              } @else {
                <span class="pm-muted">لا يوجد تقييم بعد</span>
              }
            </dd>
          </div>
        </dl>

        <p class="pm-muted pm-mt">
          بياناتك هذه لا تظهر لأي حساب آخر: المنشآت ترى اسمك وجامعتك وسنتك الدراسية فقط.
        </p>
      </section>

      <div class="pm-mt">
        <app-change-password [change]="changePassword" />
        <div class="pm-actions pm-mt">
          <button type="button" class="pm-btn pm-btn--ghost" (click)="signOut()">تسجيل الخروج</button>
          <app-delete-account role="student" />
        </div>
      </div>

      <div class="pm-mt">
        <app-reviews-section
          title="التقييمات والتعليقات التي وصلتك"
          targetType="Student"
          [targetId]="me.userId"
          [readOnly]="true" />
      </div>
    } @else {
      <p class="pm-muted">جارٍ التحميل…</p>
    }

  `,
  styles: [
    `
      .pm-profile-form {
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-md);
        max-width: 460px;
      }

      .pm-profile-locked {
        margin: 0;
        padding: 10px 12px;
        border: 1px solid var(--pm-outline-variant);
        border-radius: var(--pm-radius);
        background-color: var(--pm-surface-container-low);
        font-weight: 600;
      }

      .pm-profile-hint {
        margin: 4px 0 0;
        font-size: 12px;
      }
    `
  ]
})
export class StudentProfileComponent {
  private readonly router = inject(Router);
  readonly changePassword = (current: string, next: string) => this.auth.changePassword(current, next);

  readonly auth = inject(StudentAuthService);
  private readonly fb = inject(FormBuilder);

  readonly years = ACADEMIC_YEARS;
  /** Seeded student accounts are recognised by their address and say so on their own page. */
  readonly isDemoAccount = computed(() => (this.auth.me()?.email ?? '').toLowerCase().endsWith('@practimed-demo.com'));
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly saved = signal(false);

  readonly form = this.fb.group({
    fullName: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(150)]],
    phoneNumber: ['', [Validators.required, Validators.minLength(6), Validators.maxLength(30)]],
    university: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
    academicYear: [0, [Validators.required, Validators.min(1), Validators.max(7)]]
  });

  signOut(): void {
    this.auth.logout().subscribe({
      next: () => this.router.navigateByUrl('/'),
      error: () => {
        this.auth.clear();
        this.router.navigateByUrl('/');
      }
    });
  }

  constructor() {
    // Fill the form from the session whenever it loads or changes, so a Google sign-up starts empty
    // rather than showing a zero year, and a save shows what the server now holds.
    effect(() => {
      const me = this.auth.me();
      if (!me) {
        return;
      }

      this.form.patchValue(
        {
          fullName: me.fullName ?? '',
          phoneNumber: me.phoneNumber ?? '',
          university: me.university ?? '',
          academicYear: me.academicYear >= 1 ? me.academicYear : 0
        },
        { emitEvent: false }
      );
    });
  }

  yearLabel(year: number): string {
    return academicYearLabel(year);
  }

  save(): void {
    if (this.form.invalid || this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.saved.set(false);
    const { fullName, phoneNumber, university, academicYear } = this.form.getRawValue();

    this.auth
      .updateProfile({
        fullName: fullName!.trim(),
        phoneNumber: phoneNumber!.trim(),
        university: university!.trim(),
        academicYear: Number(academicYear)
      })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.saved.set(true);
        },
        error: (err: unknown) => {
          this.busy.set(false);
          this.error.set(this.messageOf(err));
        }
      });
  }

  private messageOf(err: unknown): string {
    const body = (err as { error?: { detail?: string; errors?: Record<string, string[]> } })?.error;
    const detail = body?.detail;
    if (typeof detail === 'string' && detail.trim()) {
      return detail;
    }

    const first = body?.errors ? Object.values(body.errors).flat()[0] : undefined;
    return first ?? describeHttpError(err).message;
  }
}
