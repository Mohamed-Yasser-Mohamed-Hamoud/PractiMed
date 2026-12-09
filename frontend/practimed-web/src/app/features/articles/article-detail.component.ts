import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { PublicArticleDetail } from '../../core/models/practimed.models';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** One published article, with the facility it belongs to. */
@Component({
  selector: 'app-article-detail',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="pm-container pm-articles">
      @if (error()) {
        <p class="pm-alert pm-alert--error">{{ error() }}</p>
        <a routerLink="/articles" class="pm-link-btn">كل المقالات</a>
      } @else if (article(); as a) {
        <article class="pm-card pm-card--pad">
          <p class="pm-text-muted">
            <a routerLink="/articles">المقالات</a> /
            <a [routerLink]="['/facilities', a.facilityId]">{{ a.facilityNameAr }}</a>
          </p>
          <h1 class="pm-page-title">{{ a.titleAr }}</h1>
          <p class="pm-text-muted">
            {{ a.facilityTypeNameAr }} · {{ a.governorateNameAr }} — {{ a.cityArea }}
            @if (a.facilityIsGold) { <span class="pm-badge pm-badge--gold">Gold</span> }
            @if (a.publishedAt) { <span>· نُشر في {{ fmt(a.publishedAt) }}</span> }
          </p>
          <p class="pm-article__summary">{{ a.summaryAr }}</p>
          <div class="pm-article__body">{{ a.bodyAr }}</div>
          <p class="pm-text-muted pm-mt-sm">
            هذا المحتوى مقدم من المنشأة وراجعته إدارة PractiMed قبل نشره. شارة Gold تعني باقة مدفوعة،
            وليست توثيقاً أو اعتماداً مهنياً.
          </p>
        </article>
      } @else if (!error()) {
        <p class="pm-text-muted">جارٍ التحميل…</p>
      }
    </section>
  `
})
export class ArticleDetailComponent implements OnInit {
  private readonly api = inject(PractiMedApiService);
  private readonly route = inject(ActivatedRoute);

  readonly article = signal<PublicArticleDetail | null>(null);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    const slug = this.route.snapshot.paramMap.get('slug') ?? '';
    this.api.getArticle(slug).subscribe({
      next: (value) => this.article.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  fmt(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale());
  }
}
