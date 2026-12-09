import { Component } from '@angular/core';
import { StateFeedbackComponent } from '../state-feedback/state-feedback.component';

@Component({
  selector: 'app-not-found-page',
  standalone: true,
  imports: [StateFeedbackComponent],
  template: `
    <div class="pm-container" style="padding-block: 48px;">
      <app-state-feedback
        kind="not-found"
        title="الصفحة غير موجودة (٤٠٤)"
        message="الرابط الذي طلبته غير متاح. يمكنك العودة إلى صفحة البحث والاستكشاف."
      />
    </div>
  `
})
export class NotFoundPageComponent {}
