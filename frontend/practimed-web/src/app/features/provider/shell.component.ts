import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/**
 * The provider tools are ordinary site pages too: same header, same container, same type as the
 * public pages. Every tool is reached from the account menu in the site header.
 */
@Component({
  selector: 'app-provider-shell',
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <div class="pm-container pm-portal__main">
      <router-outlet />
    </div>
  `
})
export class ProviderShellComponent {}
