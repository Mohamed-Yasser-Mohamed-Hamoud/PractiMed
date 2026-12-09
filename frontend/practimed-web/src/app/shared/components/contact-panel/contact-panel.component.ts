import { Component, computed, input, signal } from '@angular/core';
import { FacilityContact } from '../../../core/models/practimed.models';

@Component({
  selector: 'app-contact-panel',
  standalone: true,
  template: `
    <div class="pm-contact">
      <button
        type="button"
        (click)="expanded.set(!expanded())"
        class="pm-btn pm-btn--secondary pm-btn--lg pm-btn--full"
      >
        <span class="material-symbols-outlined" aria-hidden="true">chat</span>
        <span>{{ buttonLabel() }}</span>
      </button>

      @if (expanded()) {
        <div class="pm-contact__details">
          <p class="text-body-sm pm-contact__hint">
            تواصل مع المعمل لمعرفة التفاصيل، المواعيد المتاحة، وشروط الإشراف قبل الزيارة:
          </p>

          @if (validWhatsAppHref()) {
            <a
              [href]="validWhatsAppHref()"
              target="_blank"
              rel="noopener noreferrer"
              class="pm-btn pm-btn--outline-secondary pm-btn--full"
            >
              <span class="material-symbols-outlined" aria-hidden="true">chat</span>
              <span>واتساب: <span dir="ltr">{{ contact()?.whatsAppNumber }}</span></span>
            </a>
          }

          @if (validPhoneHref()) {
            <a
              [href]="validPhoneHref()"
              class="pm-btn pm-btn--outline pm-btn--full"
            >
              <span class="material-symbols-outlined" aria-hidden="true">phone_in_talk</span>
              <span>هاتف: <span dir="ltr">{{ contact()?.phoneNumber }}</span></span>
            </a>
          }

          @if (validEmailHref()) {
            <a
              [href]="validEmailHref()"
              class="pm-btn pm-btn--outline pm-btn--full"
            >
              <span class="material-symbols-outlined" aria-hidden="true">mail</span>
              <span dir="ltr">{{ contact()?.email }}</span>
            </a>
          }

          @if (validWebsiteHref()) {
            <a
              [href]="validWebsiteHref()"
              target="_blank"
              rel="noopener noreferrer"
              class="pm-btn pm-btn--outline pm-btn--full"
            >
              <span class="material-symbols-outlined" aria-hidden="true">language</span>
              <span>الموقع الإلكتروني للمنشأة</span>
            </a>
          }

          @if (!hasPhoneOrWhatsApp()) {
            <div class="pm-contact__demo-note">
              <span class="material-symbols-outlined" aria-hidden="true">info</span>
              <span class="text-body-sm">
                {{ isDemoData()
                  ? 'هذا الملف نموذج تجريبي للتوضيح — لا يتم عرض أرقام هواتف أو واتساب وهمية. ستظهر قنوات الاتصال الفعلية عند تسجيل المنشآت في المرحلة الثانية.'
                  : 'لم تقم المنشأة بإضافة رقم هاتف أو واتساب صالح حتى الآن.' }}
              </span>
            </div>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .pm-contact {
      display: flex;
      flex-direction: column;
      gap: var(--pm-gutter-sm);

      &__details {
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-sm);
        padding-top: var(--pm-gutter-sm);
        border-top: 1px solid var(--pm-outline-variant);
      }

      &__hint {
        margin: 0;
        color: var(--pm-on-surface-variant);
      }

      &__demo-note {
        display: flex;
        align-items: flex-start;
        gap: var(--pm-gutter-xs);
        padding: var(--pm-gutter-sm);
        border-radius: var(--pm-radius);
        background-color: var(--pm-surface-container-low);
        color: var(--pm-on-surface-variant);

        .material-symbols-outlined {
          font-size: 18px;
          color: var(--pm-primary);
          flex-shrink: 0;
          margin-top: 2px;
        }
      }
    }
  `]
})
export class ContactPanelComponent {
  readonly contact = input<FacilityContact | null>(null);
  readonly isDemoData = input<boolean>(false);
  readonly buttonLabel = input<string>('تواصل مع المنشأة');
  readonly startExpanded = input<boolean>(false);

  readonly expanded = signal(false);

  ngOnInit(): void {
    if (this.startExpanded()) {
      this.expanded.set(true);
    }
  }

  readonly validPhoneHref = computed(() => {
    const raw = this.contact()?.phoneNumber?.trim();
    if (!raw) return null;
    const digits = raw.replace(/[^\d+]/g, '');
    return digits.replace(/\D/g, '').length >= 7 ? `tel:${digits}` : null;
  });

  readonly validWhatsAppHref = computed(() => {
    const raw = this.contact()?.whatsAppNumber?.trim();
    if (!raw) return null;
    const digits = raw.replace(/\D/g, '');
    if (digits.length < 10) return null;
    const international = digits.startsWith('0') ? `2${digits}` : digits;
    return `https://wa.me/${international}`;
  });

  readonly validEmailHref = computed(() => {
    const email = this.contact()?.email?.trim();
    if (!email || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return null;
    return `mailto:${email}`;
  });

  readonly validWebsiteHref = computed(() => {
    const url = this.contact()?.website?.trim();
    if (!url || !/^https?:\/\//i.test(url)) return null;
    return url;
  });

  readonly hasPhoneOrWhatsApp = computed(
    () => Boolean(this.validPhoneHref() || this.validWhatsAppHref())
  );
}
