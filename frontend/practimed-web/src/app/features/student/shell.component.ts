import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { academicYearLabel } from '../../core/student/student.models';
import { LangSwitchComponent } from '../../shared/components/lang-switch/lang-switch.component';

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

          <div class="pm-portal__who">
            @if (auth.me(); as me) {
              <span class="pm-portal__name">{{ me.fullName }}</span>
              <span class="pm-badge pm-badge--blue">طالب</span>
            }
            <app-lang-switch [onDark]="true" />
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
        @if (auth.me(); as me) {
          <p class="pm-muted pm-mb">{{ me.university }} · {{ yearLabel(me.academicYear) }}</p>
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
  private readonly router = inject(Router);

  yearLabel(year: number): string {
    return academicYearLabel(year);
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
