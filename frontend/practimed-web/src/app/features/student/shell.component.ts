import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/**
 * The signed-in student pages are ordinary site pages: they render inside the normal site header
 * and container, with no bar or tab strip of their own. Navigation lives in the account menu.
 */
@Component({
  selector: 'app-student-shell',
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <div class="pm-container pm-portal__main">
      <router-outlet />
    </div>
  `
})
export class StudentShellComponent {}
