import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';

@Component({
  selector: 'app-provider-account',
  standalone: true,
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
        <p class="pm-muted pm-mt">
          تغيير كلمة المرور غير متاح في هذه المرحلة. تواصل مع الدعم إذا احتجت إعادة تعيينها.
        </p>
        <button type="button" class="pm-btn pm-btn--ghost pm-mt" (click)="signOut()">تسجيل الخروج</button>
      </section>
    } @else {
      <p class="pm-muted">جارٍ التحميل…</p>
    }
  `
})
export class ProviderAccountComponent {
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
