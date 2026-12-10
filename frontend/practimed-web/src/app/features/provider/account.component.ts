import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';
import { ChangePasswordCardComponent } from '../../shared/components/change-password/change-password-card.component';
import { DeleteAccountComponent } from '../../shared/components/delete-account/delete-account.component';

@Component({
  selector: 'app-provider-account',
  standalone: true,
  imports: [ChangePasswordCardComponent, DeleteAccountComponent],
  template: `
    <h1 class="pm-page-title">الحساب</h1>

    @if (auth.me(); as me) {
      <section class="pm-card">
        <dl class="pm-facts">
          <div>
            <dt>الاسم</dt>
            <dd>{{ me.fullName }}</dd>
          </div>
          <div>
            <dt>البريد الإلكتروني</dt>
            <dd dir="ltr">{{ me.email }}</dd>
          </div>
          @if (me.facility; as facility) {
            <div>
              <dt>المنشأة</dt>
              <dd>{{ facility.nameAr }}</dd>
            </div>
            <div>
              <dt>حالة الاعتماد</dt>
              <dd>{{ facility.approvalStatus === 'Approved' ? 'معتمدة' : 'قيد المراجعة' }}</dd>
            </div>
          }
        </dl>
        <app-change-password [change]="changePassword" />
        <div class="pm-actions pm-mt">
          <button type="button" class="pm-btn pm-btn--ghost" (click)="signOut()">تسجيل الخروج</button>
          <app-delete-account role="provider" />
        </div>
      </section>
    } @else {
      <p class="pm-muted">جارٍ التحميل…</p>
    }
  `
})
export class ProviderAccountComponent {
  readonly changePassword = (current: string, next: string) => this.auth.changePassword(current, next);

  readonly auth = inject(ProviderAuthService);
  private readonly router = inject(Router);

  signOut(): void {
    this.auth.logout().subscribe({
      next: () => this.router.navigateByUrl('/provider/login'),
      error: () => {
        this.auth.clear();
        this.router.navigateByUrl('/provider/login');
      }
    });
  }
}
