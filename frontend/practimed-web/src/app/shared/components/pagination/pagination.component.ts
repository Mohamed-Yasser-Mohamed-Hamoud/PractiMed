import { Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  standalone: true,
  template: `
    @if (totalPages() > 1) {
      <nav aria-label="التنقل بين الصفحات" class="pm-pagination">
        <button
          type="button"
          class="pm-btn pm-btn--outline"
          [disabled]="currentPage() <= 1"
          (click)="pageChange.emit(currentPage() - 1)"
        >
          السابق
        </button>

        <div class="pm-pagination__pages">
          @for (p of pages(); track p) {
            <button
              type="button"
              class="pm-pagination__page tabular-nums"
              [class.is-active]="p === currentPage()"
              [attr.aria-current]="p === currentPage() ? 'page' : null"
              (click)="pageChange.emit(p)"
            >
              {{ p }}
            </button>
          }
        </div>

        <button
          type="button"
          class="pm-btn pm-btn--outline"
          [disabled]="currentPage() >= totalPages()"
          (click)="pageChange.emit(currentPage() + 1)"
        >
          التالي
        </button>
      </nav>
    }
  `,
  styles: [`
    .pm-pagination {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: center;
      gap: var(--pm-gutter-sm);
      padding-top: var(--pm-gutter-sm);

      &__pages {
        display: flex;
        align-items: center;
        gap: var(--pm-gutter-xs);
      }

      &__page {
        min-width: 40px;
        height: 40px;
        border-radius: var(--pm-radius);
        border: 1px solid var(--pm-outline-variant);
        background-color: var(--pm-surface-container-lowest);
        color: var(--pm-on-surface);
        font-weight: 600;
        cursor: pointer;

        &:hover {
          background-color: var(--pm-surface-container-low);
        }

        &.is-active {
          background-color: var(--pm-primary);
          border-color: var(--pm-primary);
          color: var(--pm-on-primary);
        }
      }

      button:disabled {
        opacity: 0.45;
        cursor: not-allowed;
      }
    }
  `]
})
export class PaginationComponent {
  readonly currentPage = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly pageChange = output<number>();

  readonly pages = computed(() => {
    const total = this.totalPages();
    return Array.from({ length: total }, (_, idx) => idx + 1);
  });
}
