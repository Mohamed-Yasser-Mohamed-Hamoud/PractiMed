import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';

/**
 * Direction/language helper. Phase 1 ships an Arabic-only interface, so nothing calls this yet:
 * the header used to expose an EN button that only flipped dir without translating anything.
 * A real English interface needs a translation pass over every template (see docs/development-phases.md).
 */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly document = inject(DOCUMENT);
  readonly currentLang = signal<'ar' | 'en'>('ar');

  toggleDirection(): void {
    const next = this.currentLang() === 'ar' ? 'en' : 'ar';
    this.currentLang.set(next);
    const html = this.document.documentElement;
    html.setAttribute('lang', next);
    html.setAttribute('dir', next === 'ar' ? 'rtl' : 'ltr');
  }
}
