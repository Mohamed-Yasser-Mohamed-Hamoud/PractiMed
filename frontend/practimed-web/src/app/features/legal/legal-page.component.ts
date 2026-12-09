import { Component, Input } from '@angular/core';

/**
 * One page for the two public documents Google's consent screen links to. Short and honest:
 * what the site keeps, what Google sign-in reads, and how to ask for deletion.
 */
@Component({
  selector: 'app-legal-page',
  standalone: true,
  template: `
    <div class="pm-container pm-legal">
      <article class="pm-card pm-legal__card">
        <h1>{{ title }}</h1>
        <p class="pm-legal__lead">{{ lead }}</p>
        @for (section of sections; track section.heading) {
          <section>
            <h2>{{ section.heading }}</h2>
            @for (line of section.lines; track line) {
              <p>{{ line }}</p>
            }
          </section>
        }
        <p class="pm-legal__contact">
          للاستفسار أو لطلب حذف حسابك وبياناتك: راسل إدارة المنصة على
          <a href="mailto:support@practimed.runasp.net">support@practimed.runasp.net</a>
          وسننفذ الطلب خلال 30 يومًا.
        </p>
      </article>
    </div>
  `,
  styles: [
    `
      .pm-legal {
        padding: 3rem 1rem 4rem;
      }
      .pm-legal__card {
        max-width: 760px;
        margin: 0 auto;
        padding: 2rem;
        line-height: 1.9;
      }
      h1 {
        font-size: 1.75rem;
        margin-bottom: 0.75rem;
      }
      h2 {
        font-size: 1.125rem;
        margin: 1.5rem 0 0.5rem;
      }
      .pm-legal__lead {
        color: #4b5563;
      }
      .pm-legal__contact {
        margin-top: 2rem;
        padding-top: 1rem;
        border-top: 1px solid #e5e7eb;
      }
    `
  ]
})
export class LegalPageComponent {
  @Input({ required: true }) title = '';
  @Input({ required: true }) lead = '';
  @Input() sections: { heading: string; lines: string[] }[] = [];
}
