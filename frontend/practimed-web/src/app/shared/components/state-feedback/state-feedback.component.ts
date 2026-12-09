import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-state-feedback',
  standalone: true,
  imports: [RouterLink],
  template: `
    @if (kind() === 'loading') {
      <div class="pm-state pm-card" role="status" aria-live="polite">
        <div class="pm-spinner" aria-hidden="true"></div>
        <p class="text-body-md pm-state__desc">{{ message() || 'جاري تحميل البيانات...' }}</p>
      </div>
    } @else if (kind() === 'error') {
      <div class="pm-state pm-card" role="alert">
        <span class="pm-state__badge pm-state__badge--error">
          <span class="material-symbols-outlined" aria-hidden="true">error_outline</span>
        </span>
        <h2 class="text-headline-sm pm-state__title">{{ title() || 'تعذر تحميل البيانات' }}</h2>
        <p class="text-body-md pm-state__desc">
          {{ message() || 'حدث خطأ أثناء الاتصال بالخادم. يرجى التأكد من تشغيل واجهة البرمجة ثم إعادة المحاولة.' }}
        </p>
        <button type="button" (click)="retry.emit()" class="pm-btn pm-btn--primary">
          إعادة المحاولة
        </button>
      </div>
    } @else if (kind() === 'not-found') {
      <div class="pm-state pm-card">
        <span class="pm-state__badge">
          <span class="material-symbols-outlined" aria-hidden="true">find_in_page</span>
        </span>
        <h2 class="text-headline-sm pm-state__title">{{ title() || 'المحتوى غير موجود' }}</h2>
        <p class="text-body-md pm-state__desc">
          {{ message() || 'لم نتمكن من العثور على الصفحة أو العنصر المطلوب.' }}
        </p>
        <a routerLink="/search" class="pm-btn pm-btn--primary">
          العودة إلى البحث والاستكشاف
        </a>
      </div>
    } @else {
      <div class="pm-state pm-card">
        <span class="pm-state__badge">
          <span class="material-symbols-outlined" aria-hidden="true">search_off</span>
        </span>
        <h2 class="text-headline-sm pm-state__title">{{ title() || 'لم يتم العثور على نتائج مطابقة' }}</h2>
        <p class="text-body-md pm-state__desc">
          {{ message() || 'جرب تعديل كلمات البحث أو إزالة بعض الفلاتر لاستعراض المزيد من المعامل وفرص التدريب.' }}
        </p>
        @if (actionLabel()) {
          <button type="button" (click)="action.emit()" class="pm-btn pm-btn--primary">
            {{ actionLabel() }}
          </button>
        }
      </div>
    }
  `,
  styles: [`
    .pm-state {
      padding: var(--pm-gutter-xl);
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
      gap: var(--pm-gutter-md);

      &__badge {
        width: 48px;
        height: 48px;
        border-radius: var(--pm-radius-full);
        background-color: var(--pm-surface-container-low);
        color: var(--pm-primary);
        display: flex;
        align-items: center;
        justify-content: center;

        &--error {
          background-color: var(--pm-error-container);
          color: var(--pm-on-error-container);
        }
      }

      &__title {
        color: var(--pm-on-surface);
      }

      &__desc {
        margin: 0;
        max-width: 440px;
        color: var(--pm-on-surface-variant);
      }
    }

    .pm-spinner {
      width: 36px;
      height: 36px;
      border-radius: 50%;
      border: 3px solid var(--pm-surface-container);
      border-top-color: var(--pm-primary);
      animation: pm-spin 0.8s linear infinite;
    }

    @keyframes pm-spin {
      to {
        transform: rotate(360deg);
      }
    }
  `]
})
export class StateFeedbackComponent {
  readonly kind = input<'loading' | 'empty' | 'error' | 'not-found'>('loading');
  readonly title = input<string>('');
  readonly message = input<string>('');
  readonly actionLabel = input<string>('');
  readonly retry = output<void>();
  readonly action = output<void>();
}
