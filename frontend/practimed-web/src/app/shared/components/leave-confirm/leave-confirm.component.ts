import { Component, inject } from '@angular/core';
import { LeaveConfirmService } from '../../../core/leave-confirm/leave-confirm.service';

/**
 * The one dialog that stands between a half-filled form and a lost page. It is rendered once by the
 * shell, so every page that asks for it gets the same words and the same two choices.
 */
@Component({
  selector: 'app-leave-confirm',
  standalone: true,
  template: `
    @if (leave.asking(); as message) {
      <div class="pm-confirm" role="dialog" aria-modal="true" aria-labelledby="pm-leave-title">
        <div class="pm-confirm__panel pm-card pm-card--pad">
          <h2 class="pm-card__title" id="pm-leave-title">قبل ما تخرج</h2>
          <p class="pm-text-muted">{{ message }}</p>
          <div class="pm-actions">
            <button type="button" class="pm-btn pm-btn--primary" (click)="leave.answer(false)">
              ابقَ في الصفحة
            </button>
            <button type="button" class="pm-btn pm-btn--ghost" (click)="leave.answer(true)">
              اخرج وضيّع البيانات
            </button>
          </div>
        </div>
      </div>
    }
  `
})
export class LeaveConfirmComponent {
  readonly leave = inject(LeaveConfirmService);
}
