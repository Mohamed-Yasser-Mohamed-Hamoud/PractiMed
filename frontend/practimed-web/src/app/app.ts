import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { FooterComponent } from './shared/components/footer/footer.component';
import { HeaderComponent } from './shared/components/header/header.component';
import { LanguageService } from './core/services/language.service';
import { LeaveConfirmComponent } from './shared/components/leave-confirm/leave-confirm.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, HeaderComponent, FooterComponent, LeaveConfirmComponent],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  private readonly router = inject(Router);
  private readonly i18n = inject(LanguageService);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects)
    ),
    { initialValue: this.router.url }
  );

  /**
   * The provider portal and the admin panel bring their own bar and navigation, so the public
   * header and footer stay out of both. Without this the admin screens render under the public
   * site header, which also puts a public sign-in and search in front of a staff-only area.
   */
  readonly isPortal = computed(() => {
    // One design across the whole site: the public header stays on every page, including the
    // student and provider areas. Only the admin panel is a bare layout (sidebar under the same
    // header), so it drops the footer to keep the sidebar full height.
    const url = this.url().split('?')[0].split('#')[0];
    return url.startsWith('/admin');
  });

  constructor() {
    // English is applied per page as it renders, so each navigation gets a fresh pass.
    this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => setTimeout(() => this.i18n.refresh(), 0));
  }
}
