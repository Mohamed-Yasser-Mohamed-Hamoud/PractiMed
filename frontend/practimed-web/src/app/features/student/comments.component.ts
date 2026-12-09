import { Component } from '@angular/core';
import { MyReviewsComponent } from '../../shared/components/reviews/my-reviews.component';

/** The comments this student wrote on facility profiles, with edit and delete. */
@Component({
  selector: 'app-student-comments',
  standalone: true,
  imports: [MyReviewsComponent],
  template: `
    <h1 class="pm-page-title">تعليقاتي</h1>
    <p class="pm-muted pm-mb">
      كل تعليق كتبته على ملف منشأة، ويمكنك تعديله أو حذفه في أي وقت.
    </p>
    <app-my-reviews title="تعليقاتي على المنشآت" emptyText="لم تكتب أي تعليق على منشأة بعد." />
  `,
  styles: [
    `
      .pm-mb {
        margin: 0 0 var(--pm-gutter-md);
      }
    `
  ]
})
export class StudentCommentsComponent {}
