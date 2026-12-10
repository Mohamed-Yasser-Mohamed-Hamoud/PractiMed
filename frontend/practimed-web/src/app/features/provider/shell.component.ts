import { Component, computed, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ProviderApiService } from '../../core/provider/provider-api.service';

/**
 * The provider tools are ordinary site pages too: same header, same container, same type as the
 * public pages. Every tool is reached from the account menu in the site header.
 *
 * The shell also carries the one thing a facility must not have to guess: whether it is approved.
 * Nothing a facility publishes is visible to students until an admin approves it, so while the
 * status is anything but Approved the banner says so on every page of the portal, and it clears
 * itself the moment the status changes.
 */
@Component({
  selector: 'app-provider-shell',
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <div class="pm-container pm-portal__main" [class.pm-gold-portal]="isGold()">
      @if (isDemo()) {
        <p class="pm-portal__demo">
          <span class="pm-badge pm-badge--demo">منشأة تجريبية</span>
          <span class="pm-muted">هذه المنشأة وحسابها من بيانات العرض التجريبية للمنصة.</span>
        </p>
      }
      @if (banner(); as b) {
        <div class="pm-approval" [class.pm-approval--bad]="b.tone === 'bad'" role="status">
          <span class="material-symbols-outlined" aria-hidden="true">{{ b.icon }}</span>
          <div class="pm-approval__body">
            <p class="pm-approval__title">{{ b.title }}</p>
            <p class="pm-approval__text">{{ b.text }}</p>
          </div>
        </div>
      }
      <router-outlet />
    </div>
  `
})
export class ProviderShellComponent {
  private readonly api = inject(ProviderApiService);
  private readonly status = signal<string | null>(null);
  /** A Gold facility's tools carry the Gold accent; a Free one stays exactly as it was. */
  readonly isGold = signal(false);
  /** A seeded facility says so on every page of its portal. */
  readonly isDemo = signal(false);

  readonly banner = computed<{ tone: 'pending' | 'bad'; icon: string; title: string; text: string } | null>(() => {
    const status = this.status();
    if (!status || status === 'Approved') {
      return null;
    }
    if (status === 'Rejected') {
      return {
        tone: 'bad',
        icon: 'block',
        title: 'اعتماد المنشأة مرفوض',
        text: 'لم تُعتمد المنشأة، لذلك لا يظهر ملفها ولا منشوراتها للطلاب. راجع بيانات المنشأة ثم تواصل مع الدعم لإعادة المراجعة.'
      };
    }
    return {
      tone: 'pending',
      icon: 'hourglass_top',
      title: 'حساب المنشأة قيد الاعتماد',
      text: 'منشأتك لم تُعتمد بعد، وكل ما تنشره من دورات وأجهزة لا يظهر للطلاب حتى يتم الاعتماد. يمكنك تجهيز كل شيء الآن، وسيظهر تلقائياً بعد الاعتماد.'
    };
  });

  constructor() {
    this.api.getFacility().subscribe({
      next: (facility) => {
        this.status.set(facility.approvalStatus);
        this.isGold.set(facility.isGold === true);
        this.isDemo.set(facility.isDemoData === true);
      },
      error: () => undefined
    });
  }
}
