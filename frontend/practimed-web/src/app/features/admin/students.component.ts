import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminStudentRow, Paged } from '../../core/admin/admin.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** The student directory: read-only, searchable. */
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

    @if (result(); as page) {
      @if (page.totalCount === 0) {
        <div class="pm-card pm-card--pad pm-mt-sm">
          <p class="pm-text-muted">لا يوجد طلاب مسجلون بعد. حسابات الطلاب تُنشأ من الموقع العام.</p>
        </div>
      } @else {
        <div class="pm-table-wrap">
          <table class="pm-table">
            <thead><tr><th>الاسم</th><th>البريد</th><th>الهاتف</th><th>تاريخ التسجيل</th></tr></thead>
            <tbody>
              @for (row of page.items; track row.userId) {
                <tr>
                  <td data-label="الاسم">{{ row.fullName }}</td>
                  <td data-label="البريد" dir="ltr">{{ row.email }}</td>
                  <td data-label="الهاتف" dir="ltr">{{ row.phoneNumber || '—' }}</td>
                  <td data-label="تاريخ التسجيل" class="tabular-nums">{{ fmt(row.createdAt) }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    } @else if (!error()) {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class AdminStudentsComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);

  readonly result = signal<Paged<AdminStudentRow> | null>(null);
  readonly error = signal<string | null>(null);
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

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
