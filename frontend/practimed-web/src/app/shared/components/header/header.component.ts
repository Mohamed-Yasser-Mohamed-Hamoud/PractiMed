import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { catchError, of } from 'rxjs';
import { StudentAuthService } from '../../../core/student/student-auth.service';
import { ProviderAuthService } from '../../../core/provider/provider-auth.service';
import { AdminAuthService } from '../../../core/admin/admin-auth.service';
import { LanguageService } from '../../../core/services/language.service';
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

  readonly mobileMenuOpen = signal(false);
  readonly lang = this.i18n.lang;

  /**
   * The bar has to tell a signed-in person where their account is. The auth services only hold a
   * session after someone asks the API, so the header asks once on load and quietly falls back to
   * the two entry links when nobody is signed in.
   */
  readonly account = computed<{ label: string; link: string } | null>(() => {
    if (this.student.signedIn()) {
      return { label: 'حسابي', link: '/student' };
    }
    if (this.provider.signedIn()) {
      return { label: 'لوحة منشأتي', link: '/provider' };
    }
    if (this.admin.signedIn()) {
      return { label: 'لوحة الإدارة', link: '/admin' };
    }
    return null;
  });

  constructor() {
    this.student.loadMe().pipe(catchError(() => of(null))).subscribe();
    this.provider.loadMe().pipe(catchError(() => of(null))).subscribe();
    this.admin.loadMe().pipe(catchError(() => of(null))).subscribe();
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
