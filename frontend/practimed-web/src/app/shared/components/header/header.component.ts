import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss'
})
export class HeaderComponent {
  readonly mobileMenuOpen = signal(false);
  readonly providerModalOpen = signal(false);

  toggleMobileMenu(): void {
    this.mobileMenuOpen.update((v) => !v);
  }

  closeMobileMenu(): void {
    this.mobileMenuOpen.set(false);
  }

  openProviderModal(): void {
    this.mobileMenuOpen.set(false);
    this.providerModalOpen.set(true);
  }

  closeProviderModal(): void {
    this.providerModalOpen.set(false);
  }
}
