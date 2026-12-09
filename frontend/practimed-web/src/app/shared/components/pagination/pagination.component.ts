import { Component, computed, input, output } from '@angular/core';

const ELLIPSIS_LEFT = -1;
const ELLIPSIS_RIGHT = -2;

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
            @if (p === ELLIPSIS_LEFT || p === ELLIPSIS_RIGHT) {
              <span class="pm-pagination__gap" aria-hidden="true">…</span>
            } @else {
              <button
                type="button"
                class="pm-pagination__page tabular-nums"
                [class.is-active]="p === currentPage()"
                [attr.aria-current]="p === currentPage() ? 'page' : null"
                [attr.aria-label]="'الصفحة ' + p"
                (click)="pageChange.emit(p)"
              >
                {{ p }}
              </button>
            }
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

        <p class="pm-pagination__summary text-body-sm tabular-nums">
          صفحة {{ currentPage() }} من {{ totalPages() }}
        </p>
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

      &__gap {
        min-width: 24px;
        text-align: center;
        color: var(--pm-on-surface-variant);
      }

      &__summary {
        flex-basis: 100%;
        margin: 0;
        text-align: center;
        color: var(--pm-on-surface-variant);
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

  readonly ELLIPSIS_LEFT = ELLIPSIS_LEFT;
  readonly ELLIPSIS_RIGHT = ELLIPSIS_RIGHT;

  /** First, last and the pages around the current one; the rest collapse into an ellipsis. */
  readonly pages = computed(() => {
    const total = Math.max(0, Math.floor(this.totalPages()));
    const current = Math.min(Math.max(1, this.currentPage()), Math.max(1, total));

    if (total <= 7) {
      return Array.from({ length: total }, (_, index) => index + 1);
    }

    const result: number[] = [1];
    const start = Math.max(2, current - 1);
    const end = Math.min(total - 1, current + 1);

    if (start > 2) {
      result.push(ELLIPSIS_LEFT);
    }

    for (let page = start; page <= end; page += 1) {
      result.push(page);
    }

    if (end < total - 1) {
      result.push(ELLIPSIS_RIGHT);
    }

    result.push(total);
    return result;
  });
}
