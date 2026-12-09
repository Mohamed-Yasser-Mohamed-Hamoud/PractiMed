import { Component, Input } from '@angular/core';
import { RouterLink } from '@angular/router';

/**
 * The switch at the top of the sign-in and sign-up pages: one page, three account types, so a
 * visitor never has to guess which door to use. The admin tab is part of the same switch rather
 * than a separate advertised link: it opens the admin sign-in, which keeps its own route.
 */
@Component({
  selector: 'app-auth-tabs',
  standalone: true,
  imports: [RouterLink],
  template: `
    <nav class="pm-auth-tabs" aria-label="نوع الحساب">
      <a
        routerLink="/student/{{ mode === 'login' ? 'login' : 'register' }}"
        class="pm-auth-tabs__tab"
        [class.is-active]="active === 'student'"
      >
        طالب
      </a>
      <a
        routerLink="/provider/{{ mode === 'login' ? 'login' : 'register' }}"
        class="pm-auth-tabs__tab"
        [class.is-active]="active === 'provider'"
      >
        مقدم خدمة
      </a>
      <a
        routerLink="/admin/login"
        class="pm-auth-tabs__tab"
        [class.is-active]="active === 'admin'"
      >
        مسؤول
      </a>
    </nav>
  `
})
export class AuthTabsComponent {
  @Input() mode: 'login' | 'register' = 'login';
  @Input() active: 'student' | 'provider' | 'admin' = 'student';
}
