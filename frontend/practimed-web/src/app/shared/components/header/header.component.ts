import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss'
})
export class HeaderComponent {
  private readonly router = inject(Router);

  readonly mobileMenuOpen = signal(false);
  readonly accountModalOpen = signal(false);
  readonly loginModalOpen = signal(false);

  toggleMobileMenu(): void {
    this.mobileMenuOpen.update((v) => !v);
  }

  closeMobileMenu(): void {
    this.mobileMenuOpen.set(false);
  }

  openAccountModal(): void {
    this.mobileMenuOpen.set(false);
    this.accountModalOpen.set(true);
  }

  closeAccountModal(): void {
    this.accountModalOpen.set(false);
  }

  openLoginModal(): void {
    this.mobileMenuOpen.set(false);
    this.loginModalOpen.set(true);
  }

  closeLoginModal(): void {
    this.loginModalOpen.set(false);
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
