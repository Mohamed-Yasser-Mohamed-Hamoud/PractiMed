import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { FooterComponent } from './shared/components/footer/footer.component';
import { HeaderComponent } from './shared/components/header/header.component';
import { LanguageService } from './core/services/language.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, HeaderComponent, FooterComponent],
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
    const url = this.url().split('?')[0].split('#')[0];
    if (url.startsWith('/provider') || url.startsWith('/admin')) {
      return true;
    }

    // The signed-in student area brings its own bar, exactly like the provider portal. The student
    // sign-in and register pages are public pages and keep the public header.
    const isStudentArea = url === '/student' || url.startsWith('/student/');
    const isStudentPublic = url.startsWith('/student/login') || url.startsWith('/student/register');
    return isStudentArea && !isStudentPublic;
  });

  constructor() {
    // English is applied per page as it renders, so each navigation gets a fresh pass.
    this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => setTimeout(() => this.i18n.refresh(), 0));
  }
}
