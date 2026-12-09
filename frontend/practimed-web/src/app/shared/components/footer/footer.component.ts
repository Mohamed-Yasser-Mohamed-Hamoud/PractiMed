import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-footer',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './footer.component.html',
  styleUrl: './footer.component.scss'
})
export class FooterComponent {
  /** No #fragment, for the same reason as the header: a refresh must open at the top. */
  scrollToAbout(): void {
    const path = window.location.pathname;
    if (path === '/' || path === '') {
      document.getElementById('how-it-works')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
  }
}
