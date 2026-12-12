import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminStudentRow, Paged } from '../../core/admin/admin.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/**
 * The student directory. Read, search, and two admin actions per account: deactivate (data stays,
 * sign-in stops) and permanent delete (the account and everything pointing at it goes). The delete
 * always passes through a confirmation that names the account.
 */
@Component({
  selector: 'app-admin-students',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">الطلاب</h1>
    </div>

    <form class="pm-card pm-card--pad pm-admin-filters" [formGroup]="form" (ngSubmit)="load(1)">
      <label class="pm-field">
        <span>بحث</span>
        <input type="search" formControlName="q" placeholder="الاسم أو البريد الإلكتروني" />
      </label>
      <button type="submit" class="pm-btn pm-btn--primary">بحث</button>
    </form>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert pm-alert--info">{{ notice() }}</p> }

    @if (result(); as page) {
      @if (page.totalCount === 0) {
        <div class="pm-card pm-card--pad pm-mt-sm">
          <p class="pm-text-muted">لا يوجد طلاب مسجلون بعد. حسابات الطلاب تُنشأ من الموقع العام.</p>
        </div>
      } @else {
        <div class="pm-table-wrap">
          <table class="pm-table">
            <thead>
              <tr>
                <th>الاسم</th>
                <th>البريد</th>
                <th>الهاتف</th>
                <th>تاريخ التسجيل</th>
                <th>الحالة</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (row of page.items; track row.userId) {
                <tr>
                  <td data-label="الاسم">{{ row.fullName }}</td>
                  <td data-label="البريد" dir="ltr">{{ row.email }}</td>
                  <td data-label="الهاتف" dir="ltr">{{ row.phoneNumber || '—' }}</td>
                  <td data-label="تاريخ التسجيل" class="tabular-nums">{{ fmt(row.createdAt) }}</td>
                  <td data-label="الحالة">
                    @if (row.isActive) {
                      <span class="pm-badge pm-badge--teal">نشط</span>
                    } @else {
                      <span class="pm-badge pm-badge--neutral">معطّل</span>
                    }
                  </td>
                  <td class="pm-table__actions" data-label="">
                    <button
                      type="button"
                      class="pm-btn pm-btn--ghost"
                      [disabled]="busy() === row.userId"
                      (click)="toggle(row)"
                    >
                      {{ row.isActive ? 'تعطيل' : 'تفعيل' }}
                    </button>
                    <button
                      type="button"
                      class="pm-btn pm-btn--ghost pm-btn--danger"
                      [disabled]="busy() === row.userId"
                      (click)="askDelete(row)"
                    >
                      حذف نهائي
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        @if (page.totalPages > 1) {
          <div class="pm-admin-pager">
            <button type="button" class="pm-btn pm-btn--outline" [disabled]="page.page <= 1" (click)="load(page.page - 1)">السابق</button>
            <span class="tabular-nums">{{ page.page }} / {{ page.totalPages }}</span>
            <button type="button" class="pm-btn pm-btn--outline" [disabled]="page.page >= page.totalPages" (click)="load(page.page + 1)">التالي</button>
          </div>
        }
      }
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }

    @if (deleteRow(); as target) {
      <div class="pm-confirm" role="dialog" aria-modal="true" aria-labelledby="pm-student-delete-title">
        <div class="pm-confirm__panel pm-card pm-card--pad">
          <h2 class="pm-card__title" id="pm-student-delete-title">حذف حساب طالب نهائياً</h2>

          <p class="pm-text-muted">
            <strong>{{ target.fullName }}</strong>
            <span class="pm-table__sub" dir="ltr">{{ target.email }}</span>
          </p>

          <p class="pm-text-muted">
            سيُحذف الحساب وكل ما يتبعه: ملفه الدراسي، تعليقاته، التعليقات المكتوبة على ملفه، البلاغات عنه،
            أكواد التحقق وسجلات الدخول. لا يمكن التراجع عن هذا الإجراء.
          </p>

          <div class="pm-actions">
            <button type="button" class="pm-btn pm-btn--outline" (click)="deleteRow.set(null)" [disabled]="busy() === target.userId">
              إلغاء
            </button>
            <button type="button" class="pm-btn pm-btn--danger" (click)="confirmDelete(target)" [disabled]="busy() === target.userId">
              {{ busy() === target.userId ? 'جارٍ الحذف…' : 'حذف نهائي' }}
            </button>
          </div>
        </div>
      </div>
    }
  `
})
export class AdminStudentsComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);

  readonly result = signal<Paged<AdminStudentRow> | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal<number | null>(null);
  readonly deleteRow = signal<AdminStudentRow | null>(null);
  readonly form = this.fb.group({ q: [''] });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.api.students({ q: this.form.value.q ?? '', page }).subscribe({
      next: (value) => this.result.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  /** One click flips the account; the row is replaced in place so the badge and button follow. */
  toggle(row: AdminStudentRow): void {
    this.error.set(null);
    this.notice.set(null);
    this.busy.set(row.userId);
    this.api.setStudentStatus(row.userId, !row.isActive).subscribe({
      next: (updated) => {
        this.busy.set(null);
        this.notice.set(updated.isActive ? 'تم تفعيل الحساب.' : 'تم تعطيل الحساب، ولن يستطيع تسجيل الدخول.');
        const page = this.result();
        if (page) {
          this.result.set({ ...page, items: page.items.map((r) => (r.userId === updated.userId ? updated : r)) });
        }
      },
      error: (err: unknown) => {
        this.busy.set(null);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  askDelete(row: AdminStudentRow): void {
    this.error.set(null);
    this.notice.set(null);
    this.deleteRow.set(row);
  }

  confirmDelete(row: AdminStudentRow): void {
    this.busy.set(row.userId);
    this.api.deleteStudent(row.userId).subscribe({
      next: () => {
        this.busy.set(null);
        this.deleteRow.set(null);
        this.notice.set('تم حذف الحساب نهائياً.');
        const page = this.result();
        if (page) {
          this.result.set({
            ...page,
            items: page.items.filter((r) => r.userId !== row.userId),
            totalCount: Math.max(0, page.totalCount - 1)
          });
        }
      },
      error: (err: unknown) => {
        this.busy.set(null);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
