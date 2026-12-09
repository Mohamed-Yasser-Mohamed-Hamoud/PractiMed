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

const SCRIPT_SRC = 'https://accounts.google.com/gsi/client?hl=ar';
/** One attempt is not enough on a phone: a single failed request used to leave the page broken. */
const ATTEMPT_TIMEOUT_MS = 7000;
const RETRY_DELAYS_MS = [0, 1200, 3000];
/** After the last attempt, keep watching this long in case the script lands late. */
const LATE_WATCH_TRIES = 30;
const LATE_WATCH_EVERY_MS = 1000;

function gisApi(): GoogleIdentityServices | undefined {
  return (window as unknown as { google?: GoogleIdentityServices }).google;
}

function apiReady(): GoogleIdentityServices | undefined {
  const api = gisApi();
  return api?.accounts?.id ? api : undefined;
}

/** One request, with its own timeout so a stalled connection cannot hang the page forever. */
function loadOnce(): Promise<GoogleIdentityServices> {
  return new Promise<GoogleIdentityServices>((resolve, reject) => {
    const script = document.createElement('script');
    script.src = SCRIPT_SRC;
    script.async = true;
    script.defer = true;
    script.dataset['pmGoogle'] = 'true';

    let done = false;
    const settle = (error?: Error): void => {
      if (done) {
        return;
      }
      done = true;
      window.clearTimeout(timer);
      script.removeEventListener('load', onLoad);
      script.removeEventListener('error', onError);
      if (error) {
        reject(error);
      } else {
        const api = apiReady();
        if (api) {
          resolve(api);
        } else {
          reject(new Error('Google Identity Services loaded without its button API.'));
        }
      }
    };
    const onLoad = (): void => settle();
    const onError = (): void => settle(new Error('Google Identity Services request failed.'));
    const timer = window.setTimeout(() => settle(new Error('Google Identity Services timed out.')), ATTEMPT_TIMEOUT_MS);

    script.addEventListener('load', onLoad, { once: true });
    script.addEventListener('error', onError, { once: true });
    document.head.appendChild(script);
  });
}

/**
 * Shared across every button on the page, so two sign-in forms do not race each other and a retry
 * is not multiplied by the number of instances. Cleared after a total failure so a later page can
 * try again from scratch.
 */
let gisLoad: Promise<GoogleIdentityServices> | null = null;

function loadGis(): Promise<GoogleIdentityServices> {
  const ready = apiReady();
  if (ready) {
    return Promise.resolve(ready);
  }
  if (!gisLoad) {
    gisLoad = (async () => {
      let lastError: unknown = null;
      for (const delay of RETRY_DELAYS_MS) {
        if (delay) {
          await new Promise((resolve) => setTimeout(resolve, delay));
        }
        const arrived = apiReady();
        if (arrived) {
          return arrived;
        }
        try {
          return await loadOnce();
        } catch (error) {
          lastError = error;
        }
      }
      gisLoad = null;
      throw lastError instanceof Error ? lastError : new Error('Google Identity Services unavailable.');
    })();
  }
  return gisLoad;
}

/**
 * The real Google button, drawn by Google's own script.
 *
 * The button is an optional convenience: email and password always work without it. So when the
 * script cannot be fetched, on a phone with a flaky connection for example, the component retries
 * and then simply shows nothing. A visitor never sees an error about a button they did not ask for.
 */
@Component({
  selector: 'app-google-button',
  standalone: true,
  template: `
    <div class="pm-google" [class.pm-google--ready]="ready()">
      @if (ready()) {
        <div class="pm-google__rule"><span>أو</span></div>
      }
      <div #host class="pm-google__host"></div>
    </div>
  `,
  styles: [
    `
      .pm-google {
        display: grid;
        gap: 0.75rem;
      }
      .pm-google--ready {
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
      }
      .pm-google__host:empty {
        display: none;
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

  /** True only once Google has actually drawn the button. Until then the block takes no space. */
  readonly ready = signal(false);
  private readonly zone = inject(NgZone);
  private initialized = false;

  ngAfterViewInit(): void {
    void this.mount();
  }

  private async mount(): Promise<void> {
    try {
      const api = await loadGis();
      this.draw(api);
    } catch {
      this.watchForLateLoad();
    }
  }

  private draw(api: GoogleIdentityServices): void {
    try {
      if (!this.initialized) {
        api.accounts.id.initialize({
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
        this.initialized = true;
      }
      api.accounts.id.renderButton(this.host.nativeElement, {
        type: 'standard',
        theme: 'outline',
        size: 'large',
        shape: 'pill',
        text: 'continue_with',
        locale: uiLang(),
        width: 320
      });
      this.zone.run(() => this.ready.set(true));
    } catch {
      this.ready.set(false);
    }
  }

  /**
   * The request can finish long after the last attempt gave up, on a slow phone connection. Keep
   * looking for a while so the button still appears when the script finally arrives.
   */
  private watchForLateLoad(): void {
    let tries = 0;
    const timer = window.setInterval(() => {
      tries += 1;
      const api = apiReady();
      if (api) {
        window.clearInterval(timer);
        this.draw(api);
        return;
      }
      if (tries >= LATE_WATCH_TRIES) {
        window.clearInterval(timer);
      }
    }, LATE_WATCH_EVERY_MS);
  }
}
