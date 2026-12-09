import { Component, Input } from '@angular/core';
import { RouterLink } from '@angular/router';

/**
 * The switch at the top of the sign-in and sign-up pages: one page, two account types, so a
 * visitor never has to guess which door to use.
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
    </nav>
  `
})
export class AuthTabsComponent {
  @Input() mode: 'login' | 'register' = 'login';
  @Input() active: 'student' | 'provider' = 'student';
}
