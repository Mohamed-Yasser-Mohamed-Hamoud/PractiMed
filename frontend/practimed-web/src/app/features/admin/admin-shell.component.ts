import { Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminNotifications } from '../../core/admin/admin.models';
import { adminRoleLabel } from '../../core/admin/admin-capabilities';

/** Chrome around the admin panel: the sections, who is signed in, and their role. */
@Component({
  selector: 'app-admin-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="pm-admin">
      <aside class="pm-admin__side" [class.is-open]="menuOpen">
        <a routerLink="/admin" class="pm-admin__brand" aria-label="لوحة إدارة PractiMed">
          <img src="/images/logo-mark-white.png" width="28" height="28" alt="" aria-hidden="true" />
          <span class="pm-admin__side-title">لوحة الإدارة</span>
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
            @if (counts()?.pendingApprovals) {
              <span class="pm-admin__count" [attr.aria-label]="counts()!.pendingApprovals + ' بانتظار المراجعة'">{{ counts()!.pendingApprovals }}</span>
            }
          </a>          }
          @if (auth.can('statistics.view')) {
          <a routerLink="/admin/students" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">school</span> الطلاب
          </a>          }
          @if (auth.can('providers.manage')) {
          <a routerLink="/admin/confirmations" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">how_to_reg</span> تأكيد الحسابات
          </a>          }
          @if (auth.can('subscriptions.manage')) {
          <a routerLink="/admin/subscriptions" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">workspace_premium</span> الاشتراكات
          </a>          }
          @if (auth.can('subscriptions.manage')) {
          <a routerLink="/admin/payments" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">payments</span> المدفوعات
            @if (counts()?.pendingPayments) {
              <span class="pm-admin__count" [attr.aria-label]="counts()!.pendingPayments + ' طلب دفع بانتظار المراجعة'">{{ counts()!.pendingPayments }}</span>
            }
          </a>          }
          @if (auth.can('articles.review')) {
          <a routerLink="/admin/articles" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">article</span> المقالات والمراجعة
            @if (counts()?.pendingArticles) {
              <span class="pm-admin__count" [attr.aria-label]="counts()!.pendingArticles + ' مقال بانتظار المراجعة'">{{ counts()!.pendingArticles }}</span>
            }
          </a>          }
          @if (auth.isSuperAdmin()) {
            <a routerLink="/admin/team" routerLinkActive="is-active">
              <span class="material-symbols-outlined" aria-hidden="true">group</span> فريق الإدارة
            </a>
          }
          <a routerLink="/admin/account" routerLinkActive="is-active">
            <span class="material-symbols-outlined" aria-hidden="true">lock</span> كلمة المرور
          </a>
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
  private readonly api = inject(AdminApiService);
  private readonly router = inject(Router);
  menuOpen = false;
  readonly roleLabel = computed(() => adminRoleLabel(this.auth.me()));

  /** What is waiting for an admin right now. Zero draws nothing, so a quiet panel stays quiet. */
  readonly counts = signal<AdminNotifications | null>(null);

  constructor() {
    this.refreshCounts();
    // The queue can change while the admin is inside the panel, so every page change re-reads it.
    this.router.events.subscribe((event) => {
      if (event instanceof NavigationEnd) {
        this.refreshCounts();
      }
    });
  }

  private refreshCounts(): void {
    this.api.notifications().subscribe({
      next: (value) => this.counts.set(value),
      error: () => this.counts.set(null)
    });
  }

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
