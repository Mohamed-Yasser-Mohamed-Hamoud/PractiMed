import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { PublicArticle } from '../../core/models/practimed.models';
import { describeHttpError } from '../../core/http-error';

/** Published articles from Gold providers. Readable by everyone, including after a plan lapses. */
@Component({
  selector: 'app-articles-list',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="pm-container pm-articles">
      <div class="pm-page-head">
        <h1 class="pm-page-title">مقالات المنشآت</h1>
        <span class="pm-badge pm-badge--neutral">مقالات منشورة من المنشآت</span>
      </div>

      @if (error()) { <p class="pm-alert pm-alert--error">{{ error() }}</p> }

      @if (items().length === 0) {
        <div class="pm-card pm-card--pad"><p class="pm-text-muted">لا توجد مقالات منشورة بعد.</p></div>
      } @else {
        <div class="pm-card-grid">
          @for (item of items(); track item.id) {
            <article class="pm-card pm-article-card">
              <div class="pm-article-card__body">
                <h2 class="pm-article-card__title text-title-lg">
                  <a [routerLink]="['/articles', item.slug]">{{ item.titleAr }}</a>
                </h2>
                <p class="pm-article-card__meta text-body-sm">{{ item.facilityNameAr }} — {{ item.governorateNameAr }}</p>
                <p class="text-body-sm">{{ item.summaryAr }}</p>
              </div>
              <footer class="pm-article-card__footer">
                <a [routerLink]="['/articles', item.slug]" class="pm-btn pm-btn--primary">قراءة المقال</a>
              </footer>
            </article>
          }
        </div>
      }
    </section>
  `
})
export class ArticlesListComponent implements OnInit {
  private readonly api = inject(PractiMedApiService);
  readonly items = signal<PublicArticle[]>([]);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.api.getArticles().subscribe({
      next: (value) => this.items.set(value.items),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }
}
