import { Component, computed, effect, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { catchError, of } from 'rxjs';
import { StudentAuthService } from '../../../core/student/student-auth.service';
import { ProviderAuthService } from '../../../core/provider/provider-auth.service';
import { ProviderApiService } from '../../../core/provider/provider-api.service';
import { ProviderPlan } from '../../../core/provider/provider.models';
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
  private readonly providerApi = inject(ProviderApiService);
  private readonly admin = inject(AdminAuthService);
  private readonly i18n = inject(LanguageService);
  private readonly session = inject(SessionService);

  readonly mobileMenuOpen = signal(false);
  readonly plan = signal<ProviderPlan | null>(null);
  private planRequested = false;

  /**
   * The package a facility is on, so it never has to open the package page to find out. It shows
   * nothing until the plan is known, and nothing at all for a student or an admin.
   */
  /** Articles are part of Gold, so the bar offers the articles page to a Gold facility only. */
  readonly isGold = computed(() => this.plan()?.isGold === true);

  readonly planChip = computed<{ label: string; tone: 'free' | 'gold' | 'expired' } | null>(() => {
    if (this.account()?.role !== 'Provider') {
      return null;
    }
    const plan = this.plan();
    if (!plan) {
      return null;
    }
    if (plan.isGold) {
      return { label: 'Gold نشطة', tone: 'gold' };
    }
    return plan.plan === 'Gold' ? { label: 'Gold منتهية', tone: 'expired' } : { label: 'Free', tone: 'free' };
  });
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
    role: string;
  } | null>(() => {
    // The three doors share one session cookie, so the identity comes from the session the server
    // confirmed last. Reading the per-portal signals directly showed the previous student to a
    // provider who had just signed in on the same browser.
    const who = this.session.user();
    // The bar shows the person's own name in place of the account button, so a signed-in visit reads
    // as changed. A facility shows its name first, since that is the account it is working in. When
    // the name is missing the button's own wording stands in, never a blank space.
    const named = (value: string | null | undefined) => (value ?? '').trim();
    if (who?.role === 'Provider') {
      return {
        label: 'حسابي',
        name: named(who.facilityName) || named(who.fullName),
        home: '/provider',
        role: 'Provider',
      };
    }
    if (who?.role === 'Student') {
      return {
        label: 'حسابي',
        name: named(who.fullName),
        home: '/student',
        role: 'Student',
      };
    }
    if (who?.role === 'Admin') {
      return {
        label: 'حسابي',
        name: named(who.fullName),
        home: '/admin',
        role: 'Admin',
      };
    }
    return null;
  });

  constructor() {
    this.student.loadMe().pipe(catchError(() => of(null))).subscribe();
    this.provider.loadMe().pipe(catchError(() => of(null))).subscribe();

    // The plan is asked for once the session has actually settled on a facility, not in parallel
    // with the first sign-in, so the pill is there on the very first page after signing in.
    effect(() => {
      if (this.account()?.role !== 'Provider' || this.planRequested) {
        return;
      }
      this.planRequested = true;
      this.providerApi
        .getPlan()
        .pipe(catchError(() => of(null)))
        .subscribe((plan) => {
          if (plan) {
            this.plan.set(plan);
          } else {
            this.planRequested = false;
          }
        });
    });
    this.admin.loadMe().pipe(catchError(() => of(null))).subscribe();
  }

  /**
   * Signing out happens from the account menu, the one place every role shares. The session lives in
   * one cookie, so the server has to close it. When the browser does not know which role it is (a
   * cold page, or a signal that never loaded), ask the server first instead of only clearing the
   * screen: a cookie left open would sign the person straight back in on the next sign-in page.
   */
  signOut(): void {
    const done = () => {
      this.student.clear();
      this.provider.clear();
      this.admin.clear();
      this.session.clear();
      this.router.navigateByUrl('/');
    };
    const close = (role: string | undefined) => {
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
      done();
    };

    const known = this.session.user()?.role;
    if (known) {
      close(known);
      return;
    }
    this.session.load().subscribe({
      next: (who) => close(who?.role),
      error: () => done()
    });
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
