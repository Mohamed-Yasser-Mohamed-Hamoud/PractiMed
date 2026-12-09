import { AfterViewInit, Component, ElementRef, EventEmitter, Input, NgZone, Output, ViewChild, inject, signal } from '@angular/core';
import { uiLang } from '../../../core/services/language.service';

type GoogleIdentityServices = {
  accounts: {
    id: {
      initialize: (config: {
        client_id: string;
        locale?: string;
        ux_mode?: 'popup' | 'redirect';
        login_uri?: string;
        callback: (response: { credential?: string }) => void;
      }) => void;
      renderButton: (parent: HTMLElement, options: Record<string, unknown>) => void;
    };
  };
};

/**
 * The real Google button, drawn by Google's own script. If that script cannot load, the component
 * says so instead of showing a button that does nothing.
 */
@Component({
  selector: 'app-google-button',
  standalone: true,
  template: `
    <div class="pm-google">
      <div class="pm-google__rule"><span>أو</span></div>
      <div #host class="pm-google__host"></div>
      @if (failed()) {
        <p class="pm-alert pm-alert--error" role="alert">
          تعذّر تحميل زر جوجل. أعد تحميل الصفحة أو استخدم البريد وكلمة المرور.
        </p>
      }
    </div>
  `,
  styles: [
    `
      .pm-google {
        display: grid;
        gap: 0.75rem;
        margin: 0.25rem 0 0.5rem;
      }
      .pm-google__rule {
        display: flex;
        align-items: center;
        gap: 0.75rem;
        color: #6b7280;
        font-size: 0.875rem;
      }
      .pm-google__rule::before,
      .pm-google__rule::after {
        content: '';
        flex: 1;
        height: 1px;
        background: #e5e7eb;
      }
      .pm-google__host {
        display: flex;
        justify-content: center;
        min-height: 44px;
      }
      .pm-google__host iframe {
        max-width: 100%;
      }
    `
  ]
})
export class GoogleButtonComponent implements AfterViewInit {
  @Input({ required: true }) clientId = '';
  /** Which sign-in page the button sits on; Google posts the credential to that side's endpoint. */
  @Input({ required: true }) role: 'student' | 'provider' = 'student';
  @Output() readonly credential = new EventEmitter<string>();
  @ViewChild('host', { static: true }) private host!: ElementRef<HTMLDivElement>;

  readonly failed = signal(false);
  private readonly zone = inject(NgZone);

  ngAfterViewInit(): void {
    void this.mount();
  }

  private async mount(): Promise<void> {
    try {
      const gis = await this.loadScript();
      gis.accounts.id.initialize({
        client_id: this.clientId,
        locale: uiLang(),
        // Redirect, not a popup: a popup is blocked in some browsers and lost in in-app webviews,
        // and it leaves the page behind when Google answers in the same tab.
        ux_mode: 'redirect',
        login_uri: `${window.location.origin}/api/${this.role}/auth/google/redirect`,
        callback: (response) => {
          if (response.credential) {
            this.zone.run(() => this.credential.emit(response.credential));
          }
        }
      });
      gis.accounts.id.renderButton(this.host.nativeElement, {
        type: 'standard',
        theme: 'outline',
        size: 'large',
        shape: 'pill',
        text: 'continue_with',
        locale: uiLang(),
        width: 320
      });
    } catch {
      this.failed.set(true);
    }
  }

  private loadScript(): Promise<GoogleIdentityServices> {
    const loaded = (window as unknown as { google?: GoogleIdentityServices }).google;
    if (loaded?.accounts?.id) {
      return Promise.resolve(loaded);
    }

    return new Promise<GoogleIdentityServices>((resolve, reject) => {
      const existing = document.querySelector<HTMLScriptElement>('script[data-pm-google]');
      const finish = (): void => {
        const gis = (window as unknown as { google?: GoogleIdentityServices }).google;
        if (gis?.accounts?.id) {
          resolve(gis);
        } else {
          reject(new Error('Google Identity Services did not load.'));
        }
      };

      if (existing) {
        existing.addEventListener('load', finish, { once: true });
        existing.addEventListener('error', () => reject(new Error('Google Identity Services failed.')), { once: true });
        return;
      }

      const script = document.createElement('script');
      script.src = 'https://accounts.google.com/gsi/client?hl=ar';
      script.async = true;
      script.defer = true;
      script.dataset['pmGoogle'] = 'true';
      script.addEventListener('load', finish, { once: true });
      script.addEventListener('error', () => reject(new Error('Google Identity Services failed.')), { once: true });
      document.head.appendChild(script);
    });
  }
}
