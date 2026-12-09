import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';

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
