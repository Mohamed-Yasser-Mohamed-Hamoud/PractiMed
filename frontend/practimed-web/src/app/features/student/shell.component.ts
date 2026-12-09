import { Component, computed, effect, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { academicYearLabel, academicYearLabelEn } from '../../core/student/student.models';
import { LangSwitchComponent } from '../../shared/components/lang-switch/lang-switch.component';
import { LanguageService } from '../../core/services/language.service';

/** Chrome around the student pages: who is signed in, which university, and the two tabs. */
@Component({
  selector: 'app-student-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, LangSwitchComponent],
  template: `
    <div class="pm-portal">
      <header class="pm-portal__bar">
        <div class="pm-container pm-portal__bar-inner">
          <a routerLink="/" class="pm-portal__brand" aria-label="PractiMed">
            <span class="material-symbols-outlined" aria-hidden="true">school</span>
            <span>PractiMed</span>
          </a>

          <app-lang-switch [onDark]="true" />

          <div class="pm-portal__who">
            @if (auth.me(); as me) {
              <span class="pm-portal__name">{{ me.fullName }}</span>
              <span class="pm-badge pm-badge--blue">طالب</span>
            }
            <button type="button" class="pm-btn pm-btn--ghost" (click)="signOut()">تسجيل الخروج</button>
          </div>
        </div>

        <nav class="pm-portal__tabs" aria-label="أقسام حساب الطالب">
          <div class="pm-container pm-portal__tabs-inner">
            <a routerLink="/student" routerLinkActive="is-active" [routerLinkActiveOptions]="{ exact: true }">
              ملفي والتقييمات
            </a>
            <a routerLink="/student/comments" routerLinkActive="is-active">تعليقاتي</a>
          </div>
        </nav>
      </header>

      <main class="pm-container pm-portal__main">
        @if (subtitle(); as line) {
          <p class="pm-muted pm-mb">{{ line }}</p>
        }
        <router-outlet />
      </main>
    </div>
  `,
  styles: [
    `
      .pm-mb {
        margin: 0 0 var(--pm-gutter-md);
      }
    `
  ]
})
export class StudentShellComponent {
  readonly auth = inject(StudentAuthService);

  constructor() {
    // The line under the bar is rendered from the session, which arrives after the page's first
    // language pass, so it is translated once the session lands instead of showing Arabic in English.
    effect(() => {
      if (this.auth.me()) {
        setTimeout(() => this.i18n.refresh(), 0);
      }
    });
  }

  /** University and year, with the parts the student has not filled in left out instead of a stray dot. */
  readonly subtitle = computed(() => {
    this.i18n.lang();
    const me = this.auth.me();
    if (!me) {
      return '';
    }

    return [me.university?.trim(), this.yearLabel(me.academicYear)]
      .filter((part) => !!part)
      .join(' · ');
  });
  private readonly router = inject(Router);
  private readonly i18n = inject(LanguageService);

  /** The year in the language on screen, so the line never mixes English chrome with an Arabic label. */
  yearLabel(year: number): string {
    if (year < 1) {
      return '';
    }

    return this.i18n.lang() === 'en' ? academicYearLabelEn(year) : academicYearLabel(year);
  }

  signOut(): void {
    this.auth.logout().subscribe({
      next: () => this.router.navigateByUrl('/student/login'),
      error: () => {
        this.auth.clear();
        this.router.navigateByUrl('/student/login');
      }
    });
  }
}
