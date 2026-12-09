import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { adminRoleLabel } from '../../core/admin/admin-capabilities';
import { LangSwitchComponent } from '../../shared/components/lang-switch/lang-switch.component';

/** Chrome around the admin panel: the sections, who is signed in, and their role. */
@Component({
  selector: 'app-admin-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, LangSwitchComponent],
  template: `
    <div class="pm-admin">
      <aside class="pm-admin__side" [class.is-open]="menuOpen">
        <a routerLink="/admin" class="pm-admin__brand">
          <img
            src="/images/logo-mark-white.png?v=2"
            width="512"
            height="512"
            alt=""
            aria-hidden="true"
            class="pm-admin__logo"
          />
          <span>PractiMed</span>
        </a>

        <nav class="pm-admin__nav" aria-label="أقسام لوحة الإدارة">
          @if (auth.can('statistics.view')) {
            <a routerLink="/admin" routerLinkActive="is-active" [routerLinkActiveOptions]="{ exact: true }">
              <span class="material-symbols-outlined" aria-hidden="true">dashboard</span> لوحة المعلومات
            </a>
          }
          @if (auth.can('providers.manage') || auth.can('providers.approve')) {
          <a routerLink="/admin/providers" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">storefront</span> المنشآت
          </a>          }
          @if (auth.can('providers.approve')) {
          <a routerLink="/admin/approvals" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">verified</span> طلبات الاعتماد
          </a>          }
          @if (auth.can('statistics.view')) {
          <a routerLink="/admin/students" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">school</span> الطلاب
          </a>          }
          @if (auth.can('subscriptions.manage')) {
          <a routerLink="/admin/subscriptions" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">workspace_premium</span> الاشتراكات
          </a>          }
          @if (auth.can('subscriptions.manage')) {
          <a routerLink="/admin/payments" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">payments</span> المدفوعات
          </a>          }
          @if (auth.can('articles.review')) {
          <a routerLink="/admin/articles" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">article</span> المقالات والمراجعة
          </a>          }
          @if (auth.isSuperAdmin()) {
            <a routerLink="/admin/team" routerLinkActive="is-active">
              <span class="material-symbols-outlined" aria-hidden="true">group</span> فريق الإدارة
            </a>
          }
          @if (auth.can('statistics.view')) {
          <a routerLink="/admin/audit" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">history</span> سجل العمليات
          </a>          }
        </nav>

        <div class="pm-admin__side-foot">
          <a routerLink="/" class="pm-link-btn">الموقع العام</a>
        </div>
      </aside>

      <div class="pm-admin__body">
        <header class="pm-admin__bar">
          <button type="button" class="pm-admin__burger" (click)="menuOpen = !menuOpen" aria-label="القائمة">
            <span class="material-symbols-outlined" aria-hidden="true">menu</span>
          </button>
          <div class="pm-admin__who">
            @if (auth.me(); as me) {
              <span class="pm-admin__name">{{ me.fullName }}</span>
              <span class="pm-badge" [class.pm-badge--gold]="me.isSuperAdmin">{{ roleLabel() }}</span>
            }
            <app-lang-switch [onDark]="true" />
            <button type="button" class="pm-btn pm-btn--ghost" (click)="signOut()">خروج</button>
          </div>
        </header>

        <main class="pm-admin__main">
          <router-outlet />
        </main>
      </div>
    </div>
  `
})
export class AdminShellComponent {
  readonly auth = inject(AdminAuthService);
  private readonly router = inject(Router);
  menuOpen = false;
  readonly roleLabel = computed(() => adminRoleLabel(this.auth.me()));

  signOut(): void {
    this.auth.logout().subscribe({
      next: () => this.router.navigateByUrl('/admin/login'),
      error: () => {
        this.auth.clear();
        this.router.navigateByUrl('/admin/login');
      }
    });
  }
}
