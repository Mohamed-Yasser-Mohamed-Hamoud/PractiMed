import { Component, Input, inject } from '@angular/core';
import { LanguageService } from '../../../core/services/language.service';

/** The AR / EN switch. It sits in the public bar and in every portal bar. */
@Component({
  selector: 'app-lang-switch',
  standalone: true,
  host: { '[class.pm-lang-switch--dark]': 'onDark' },
  template: `
    <button
      type="button"
      class="pm-lang-switch"
      (click)="toggle()"
      [attr.aria-label]="label()"
      [attr.title]="label()"
    >
      <span class="pm-lang-switch__opt" [class.is-on]="lang() === 'ar'">AR</span>
      <span class="pm-lang-switch__sep" aria-hidden="true">/</span>
      <span class="pm-lang-switch__opt" [class.is-on]="lang() === 'en'">EN</span>
    </button>
  `,
  styles: [
    `
      .pm-lang-switch {
        display: inline-flex;
        align-items: center;
        gap: 3px;
        padding: 6px 8px;
        border-radius: var(--pm-radius);
        border: 1px solid var(--pm-outline-variant);
        background-color: transparent;
        font-size: 11px;
        font-weight: 700;
        letter-spacing: 0.04em;
        color: var(--pm-on-surface-variant);
        cursor: pointer;
        white-space: nowrap;
        flex-shrink: 0;
        line-height: 1;
      }

      .pm-lang-switch:hover {
        border-color: var(--pm-primary);
      }

      .pm-lang-switch__opt {
        opacity: 0.5;
      }

      .pm-lang-switch__opt.is-on {
        opacity: 1;
        color: var(--pm-primary);
      }

      .pm-lang-switch__sep {
        opacity: 0.35;
      }

      // The portal bars are dark navy, so the switch needs a light variant there.
      :host(.pm-lang-switch--dark) .pm-lang-switch {
        border-color: rgba(255, 255, 255, 0.45);
        color: rgba(255, 255, 255, 0.85);
      }

      :host(.pm-lang-switch--dark) .pm-lang-switch:hover {
        border-color: #ffffff;
      }

      :host(.pm-lang-switch--dark) .pm-lang-switch__opt.is-on {
        color: #ffffff;
      }
    `,
  ],
})
export class LangSwitchComponent {
  /** Set on the dark portal bars so the switch stays readable there. */
  @Input() onDark = false;

  private readonly i18n = inject(LanguageService);
  readonly lang = this.i18n.lang;

  toggle(): void {
    this.i18n.toggle();
  }

  label(): string {
    return this.lang() === 'ar' ? 'Switch to English' : 'Switch to Arabic';
  }
}
