import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { ADMIN_PERMISSIONS, AdminTeamMember } from '../../core/admin/admin.models';
import { describeHttpError } from '../../core/http-error';

/** Admin accounts and their permissions. Only a Super Admin reaches this screen at all. */
@Component({
  selector: 'app-admin-team',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">فريق الإدارة</h1>
      <span class="pm-badge pm-badge--gold">مدير أعلى فقط</span>
    </div>

    @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }
    @if (notice()) { <p class="pm-alert">{{ notice() }}</p> }

    <div class="pm-admin-grid">
      <section class="pm-card pm-card--pad">
        <h2 class="pm-card__title">إضافة مدير</h2>
        <form class="pm-admin-form" [formGroup]="form" (ngSubmit)="create()">
          <label class="pm-field"><span>الاسم</span><input type="text" formControlName="fullName" /></label>
          <label class="pm-field"><span>البريد الإلكتروني</span><input type="email" formControlName="email" dir="ltr" /></label>
          <label class="pm-field pm-field--full">
            <span>كلمة مرور مؤقتة (١٢ حرفاً على الأقل، بحرف كبير وصغير ورقم ورمز)</span>
            <input type="password" formControlName="password" dir="ltr" autocomplete="new-password" />
          </label>
          <fieldset class="pm-field pm-field--full">
            <span>الصلاحيات</span>
            @for (permission of permissions; track permission.key) {
              <label class="pm-check">
                <input type="checkbox" [checked]="selected().includes(permission.key)" (change)="toggle(permission.key)" />
                <span>{{ permission.label }}</span>
              </label>
            }
          </fieldset>
          <button type="submit" class="pm-btn pm-btn--primary" [disabled]="busy() || form.invalid">إنشاء الحساب</button>
        </form>
        <p class="pm-text-muted pm-mt-sm">
          لا يمكن إنشاء حساب مدير أعلى من هنا، ولا يستطيع أي مدير منح نفسه صلاحية أو ترقية نفسه.
        </p>
      </section>

      <section class="pm-card pm-card--pad">
        <h2 class="pm-card__title">حسابات الإدارة</h2>
        <ul class="pm-admin-team">
          @for (member of members(); track member.userId) {
            <li>
              <div>
                <strong>{{ member.fullName }}</strong>
                <span class="pm-text-muted" dir="ltr">{{ member.email }}</span>
                <span class="pm-badge" [class.pm-badge--gold]="member.role === 'SuperAdmin'" [class.pm-badge--danger]="!member.isActive">
                  {{ member.role === 'SuperAdmin' ? 'مدير أعلى' : member.isActive ? 'مدير' : 'معطّل' }}
                </span>
              </div>
              @if (member.role !== 'SuperAdmin') {
                <div class="pm-actions">
                  <button type="button" class="pm-btn pm-btn--ghost" (click)="edit(member)">
                    {{ editingId() === member.userId ? 'إغلاق' : 'تعديل الصلاحيات' }}
                  </button>
                  <button type="button" class="pm-btn pm-btn--danger" (click)="toggleStatus(member)">
                    {{ member.isActive ? 'تعطيل' : 'تفعيل' }}
                  </button>
                </div>
                @if (editingId() === member.userId) {
                  <div class="pm-admin-form pm-mt-sm">
                    @for (permission of permissions; track permission.key) {
                      <label class="pm-check">
                        <input type="checkbox" [checked]="draft().includes(permission.key)" (change)="toggleDraft(permission.key)" />
                        <span>{{ permission.label }}</span>
                      </label>
                    }
                    <button type="button" class="pm-btn pm-btn--primary" (click)="savePermissions(member)">حفظ</button>
                  </div>
                }
                <p class="pm-text-muted pm-mt-xs">
                  الصلاحيات: {{ member.permissions.length === 0 ? 'لا شيء' : permissionLabels(member.permissions) }}
                </p>
              }
            </li>
          }
        </ul>
      </section>
    </div>
  `
})
export class AdminTeamComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AdminAuthService);
  private readonly router = inject(Router);

  readonly permissions = ADMIN_PERMISSIONS;
  readonly members = signal<AdminTeamMember[]>([]);
  readonly selected = signal<string[]>([]);
  readonly draft = signal<string[]>([]);
  readonly editingId = signal<number | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal(false);

  readonly form = this.fb.group({
    fullName: ['', [Validators.required, Validators.minLength(3)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(12)]]
  });

  ngOnInit(): void {
    // The API refuses this screen for anyone who is not a Super Admin; without this the page
    // still rendered a form that could never submit and answered with a generic error instead.
    if (!this.auth.isSuperAdmin()) {
      this.router.navigate(['/admin']);
      return;
    }

    this.load();
  }

  load(): void {
    this.api.team().subscribe({
      next: (value) => this.members.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  toggle(key: string): void {
    this.selected.update((list) => (list.includes(key) ? list.filter((p) => p !== key) : [...list, key]));
  }

  toggleDraft(key: string): void {
    this.draft.update((list) => (list.includes(key) ? list.filter((p) => p !== key) : [...list, key]));
  }

  create(): void {
    if (this.form.invalid) {
      return;
    }

    this.busy.set(true);
    const { fullName, email, password } = this.form.getRawValue();
    this.api.createTeamMember({
      fullName: fullName!,
      email: email!,
      password: password!,
      permissions: this.selected()
    }).subscribe({
      next: () => {
        this.busy.set(false);
        this.notice.set('تم إنشاء حساب المدير.');
        this.form.reset();
        this.selected.set([]);
        this.load();
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(describeHttpError(err).message);
      }
    });
  }

  edit(member: AdminTeamMember): void {
    if (this.editingId() === member.userId) {
      this.editingId.set(null);
      return;
    }

    this.editingId.set(member.userId);
    this.draft.set([...member.permissions]);
  }

  savePermissions(member: AdminTeamMember): void {
    this.api.setPermissions(member.userId, this.draft()).subscribe({
      next: () => {
        this.notice.set('تم تحديث الصلاحيات.');
        this.editingId.set(null);
        this.load();
      },
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  toggleStatus(member: AdminTeamMember): void {
    this.api.setAccountStatus(member.userId, !member.isActive).subscribe({
      next: () => {
        this.notice.set(member.isActive ? 'تم تعطيل الحساب.' : 'تم تفعيل الحساب.');
        this.load();
      },
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  permissionLabels(keys: string[]): string {
    return keys.map((key) => ADMIN_PERMISSIONS.find((p) => p.key === key)?.label ?? key).join('، ');
  }
}
