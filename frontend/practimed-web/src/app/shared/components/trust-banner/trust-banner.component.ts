import { Component, input } from '@angular/core';

@Component({
  selector: 'app-trust-banner',
  standalone: true,
  template: `
    <div class="pm-trust-banner">
      <span class="material-symbols-outlined pm-trust-banner__icon" aria-hidden="true">verified_user</span>
      <p class="text-body-sm pm-trust-banner__text">
        <strong>{{ title() }}:</strong> {{ message() }}
      </p>
    </div>
  `,
  styles: [`
    .pm-trust-banner {
      background-color: var(--pm-surface-container-lowest);
      border: 1px solid var(--pm-outline-variant);
      border-radius: var(--pm-radius-md);
      padding: var(--pm-gutter-md);
      display: flex;
      align-items: flex-start;
      gap: var(--pm-gutter-md);

      &__icon {
        font-size: 20px;
        color: var(--pm-primary);
        flex-shrink: 0;
        margin-top: 2px;
      }

      &__text {
        margin: 0;
        color: var(--pm-on-surface-variant);

        strong {
          color: var(--pm-on-surface);
        }
      }
    }
  `]
})
export class TrustBannerComponent {
  readonly title = input('تنبيه الشفافية والسلامة');
  readonly message = input(
    'جميع البيانات والصور وتفاصيل التدريب مقدمة من المعامل والمستشفيات المسجلة، ولا تُعد المنصة جهة اعتماد أكاديمي أو ترخيص طبي. يُرجى التواصل المباشر مع المنشأة لتأكيد التوافر، شروط السلامة، وتفاصيل الإشراف قبل الزيارة.'
  );
}
