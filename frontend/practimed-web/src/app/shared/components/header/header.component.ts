import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { catchError, of } from 'rxjs';
import { StudentAuthService } from '../../../core/student/student-auth.service';
import { ProviderAuthService } from '../../../core/provider/provider-auth.service';
import { AdminAuthService } from '../../../core/admin/admin-auth.service';
import { LanguageService } from '../../../core/services/language.service';
import { SessionService } from '../../../core/session/session.service';
import { LangSwitchComponent } from '../lang-switch/lang-switch.component';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, LangSwitchComponent],
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss'
})
export class HeaderComponent {
  private readonly router = inject(Router);
  private readonly student = inject(StudentAuthService);
  private readonly provider = inject(ProviderAuthService);
  private readonly admin = inject(AdminAuthService);
  private readonly i18n = inject(LanguageService);
  private readonly session = inject(SessionService);

  readonly mobileMenuOpen = signal(false);
  readonly accountOpen = signal(false);
  readonly lang = this.i18n.lang;

  /**
   * The bar has to tell a signed-in person where their account is. The auth services only hold a
   * session after someone asks the API, so the header asks once on load and quietly falls back to
   * the two entry links when nobody is signed in.
   */
  readonly account = computed<{
    label: string;
    name: string;
    home: string;
    items: { label: string; link: string }[];
  } | null>(() => {
    // The three doors share one session cookie, so the identity comes from the session the server
    // confirmed last. Reading the per-portal signals directly showed the previous student to a
    // provider who had just signed in on the same browser.
    const who = this.session.user();
    if (who?.role === 'Provider') {
      return {
        label: 'حسابي',
        name: who.fullName,
        home: '/provider',
        items: [
          { label: 'لوحة المنشأة', link: '/provider' },
          { label: 'الملف التعريفي', link: '/provider/facility' },
          { label: 'الأجهزة', link: '/provider/equipment' },
          { label: 'فرص التدريب', link: '/provider/training' },
          { label: 'الباقة', link: '/provider/plan' },
          { label: 'المقالات', link: '/provider/articles' },
          { label: 'الإحصائيات', link: '/provider/analytics' },
          { label: 'تقييم الطلاب', link: '/provider/student-reviews' },
          { label: 'الحساب', link: '/provider/account' }
        ]
      };
    }
    if (who?.role === 'Student') {
      return {
        label: 'حسابي',
        name: who.fullName,
        home: '/student',
        items: [
          { label: 'ملفي وتقييماتي', link: '/student' },
          { label: 'تعليقاتي', link: '/student/comments' }
        ]
      };
    }
    if (who?.role === 'Admin') {
      return {
        label: 'حسابي',
        name: who.fullName,
        home: '/admin',
        items: [{ label: 'لوحة الإدارة', link: '/admin' }]
      };
    }
    return null;
  });

  constructor() {
    this.student.loadMe().pipe(catchError(() => of(null))).subscribe();
    this.provider.loadMe().pipe(catchError(() => of(null))).subscribe();
    this.admin.loadMe().pipe(catchError(() => of(null))).subscribe();
  }

  toggleAccount(): void {
    this.accountOpen.update((v) => !v);
  }

  closeAccount(): void {
    this.accountOpen.set(false);
  }

  /** Signing out happens from the account menu, the one place every role shares. */
  signOut(): void {
    this.accountOpen.set(false);
    const done = () => this.router.navigateByUrl('/');
    const role = this.session.user()?.role;
    if (role === 'Provider') {
      this.provider.logout().subscribe({ next: done, error: done });
      return;
    }
    if (role === 'Admin') {
      this.admin.logout().subscribe({ next: done, error: done });
      return;
    }
    if (role === 'Student') {
      this.student.logout().subscribe({ next: done, error: done });
      return;
    }
    this.student.clear();
    this.provider.clear();
    this.admin.clear();
    done();
  }

  toggleMobileMenu(): void {
    this.mobileMenuOpen.update((v) => !v);
  }

  toggleLanguage(): void {
    this.i18n.toggle();
  }

  langToggleLabel(): string {
    return this.lang() === 'ar' ? 'Switch to English' : 'Switch to Arabic';
  }

  closeMobileMenu(): void {
    this.mobileMenuOpen.set(false);
  }

  /**
   * Scrolls to the "how it works" section without a #fragment in the address bar: a fragment
   * survives a refresh, and then the browser re-opens the page at that section, not the top.
   */
  scrollToAbout(): void {
    this.closeMobileMenu();
    const go = () =>
      document.getElementById('how-it-works')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    if (this.router.url.split('#')[0].split('?')[0] === '/') {
      go();
      return;
    }
    void this.router.navigateByUrl('/').then(() => setTimeout(go, 350));
  }
}
