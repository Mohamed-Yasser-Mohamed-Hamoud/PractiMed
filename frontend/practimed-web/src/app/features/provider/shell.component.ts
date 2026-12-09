import { Component, ElementRef, computed, inject, viewChild } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs/operators';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';
import { LangSwitchComponent } from '../../shared/components/lang-switch/lang-switch.component';

/** Chrome around every signed-in portal screen: who is signed in, which facility, and the tabs. */
@Component({
  selector: 'app-provider-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, LangSwitchComponent],
  template: `
    <div class="pm-portal">
      <header class="pm-portal__bar">
        <div class="pm-container pm-portal__bar-inner">
          <a routerLink="/" class="pm-portal__brand" aria-label="PractiMed">
            <img src="/images/logo-mark-white.png?v=2" width="512" height="512" alt="" class="pm-portal__logo" aria-hidden="true" />
            <span>PractiMed</span>
          </a>

          <app-lang-switch [onDark]="true" />

          <div class="pm-portal__who">
            @if (auth.me(); as me) {
              <span class="pm-portal__name">{{ me.fullName }}</span>
              @if (me.facility; as facility) {
                <span class="pm-badge" [class.pm-badge--pending]="facility.approvalStatus !== 'Approved'">
                  {{ facility.approvalStatus === 'Approved' ? 'منشأة معتمدة' : 'قيد المراجعة' }}
                </span>
              }
            }
            <button type="button" class="pm-btn pm-btn--ghost" (click)="signOut()">تسجيل الخروج</button>
          </div>
        </div>

        <nav class="pm-portal__tabs" aria-label="أقسام بوابة المنشأة">
          <div #tabsRow class="pm-container pm-portal__tabs-inner pm-portal__tabs-inner--scroll">
            <a routerLink="/provider" routerLinkActive="is-active" [routerLinkActiveOptions]="{ exact: true }">لوحة المنشأة</a>
            <a routerLink="/provider/facility" routerLinkActive="is-active">الملف التعريفي</a>
            <a routerLink="/provider/equipment" routerLinkActive="is-active">الأجهزة</a>
            <a routerLink="/provider/training" routerLinkActive="is-active">فرص التدريب</a>
            <a routerLink="/provider/plan" routerLinkActive="is-active">الباقة</a>
            <a routerLink="/provider/articles" routerLinkActive="is-active">المقالات</a>
            <a routerLink="/provider/analytics" routerLinkActive="is-active">الإحصائيات</a>
            <a routerLink="/provider/student-reviews" routerLinkActive="is-active">تقييم الطلاب</a>
            <a routerLink="/provider/account" routerLinkActive="is-active">الحساب</a>
          </div>
        </nav>
      </header>

      <main class="pm-container pm-portal__main">
        <router-outlet />
      </main>
    </div>
  `
})
export class ProviderShellComponent {
  readonly auth = inject(ProviderAuthService);
  private readonly router = inject(Router);
  private readonly tabsRow = viewChild<ElementRef<HTMLElement>>('tabsRow');

  readonly facilityName = computed(() => this.auth.me()?.facility?.nameAr ?? '');

  constructor() {
    // Nine destinations do not fit a phone, so the tab row scrolls; keep the open tab in view.
    const reveal = () => this.revealActiveTab();
    this.router.events.pipe(filter((event) => event instanceof NavigationEnd)).subscribe(() => {
      setTimeout(reveal);
    });
    setTimeout(reveal);
  }

  /** Slide the tab row so the open tab is centred, once the row and its active link exist. */
  private revealActiveTab(attempt = 0): void {
    const row = this.tabsRow()?.nativeElement;
    const active = row?.querySelector<HTMLElement>('a.is-active');
    if (row && active) {
      const rowRect = row.getBoundingClientRect();
      const tabRect = active.getBoundingClientRect();
      if (tabRect.left < rowRect.left || tabRect.right > rowRect.right) {
        row.scrollLeft += tabRect.left - rowRect.left - (rowRect.width - tabRect.width) / 2;
      }
      return;
    }
    if (attempt < 8) {
      setTimeout(() => this.revealActiveTab(attempt + 1), 100);
    }
  }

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
