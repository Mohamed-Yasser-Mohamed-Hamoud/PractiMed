import { HttpErrorResponse } from '@angular/common/http';
import { arabicDuration, egpPrice } from '../../core/services/arabic-text';
import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FacilityDetail, PublicArticle } from '../../core/models/practimed.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { uiDateLocale } from '../../core/services/language.service';
import { ApiFailure, describeHttpError } from '../../core/http-error';
import { SmartImageComponent } from '../../shared/components/smart-image/smart-image.component';
import { ContactPanelComponent } from '../../shared/components/contact-panel/contact-panel.component';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';
import { ReviewsSectionComponent } from '../../shared/components/reviews/reviews-section.component';

type FacilityTab = 'overview' | 'training' | 'equipment' | 'contact' | 'reviews' | 'articles';

@Component({
  selector: 'app-facility-profile',
  standalone: true,
  imports: [RouterLink, ContactPanelComponent, StateFeedbackComponent, SmartImageComponent, ReviewsSectionComponent],
  templateUrl: './facility-profile.component.html',
  styleUrl: './facility-profile.component.scss'
})
export class FacilityProfileComponent implements OnInit {
  /** «2 شهر» is read as «شهرين». */
  duration(value: string | null | undefined): string {
    return arabicDuration(value);
  }

  /** «١٢٠٠ جنيه» for a priced course, «غير محدد» for one written before the price field existed. */
  price(value: number | null | undefined): string {
    return egpPrice(value);
  }

  priceText(value: number | null | undefined): string {
    return egpPrice(value) || 'غير محدد';
  }

  private readonly api = inject(PractiMedApiService);
  private readonly route = inject(ActivatedRoute);

  readonly loading = signal(true);
  readonly error = signal<ApiFailure | null>(null);
  readonly notFound = signal(false);
  readonly facility = signal<FacilityDetail | null>(null);
  readonly activeTab = signal<FacilityTab>('overview');
  /** The facility's own published articles, read from the public list. */
  readonly articles = signal<PublicArticle[]>([]);
  private currentId = 0;

  ngOnInit(): void {
    this.route.fragment.subscribe((frag) => {
      if (
        frag === 'contact' ||
        frag === 'training' ||
        frag === 'equipment' ||
        frag === 'overview' ||
        frag === 'reviews' ||
        frag === 'articles'
      ) {
        this.activeTab.set(frag);
      }
    });

    this.route.paramMap.subscribe((params) => {
      const id = Number(params.get('id'));
      if (!Number.isFinite(id) || id <= 0) {
        this.notFound.set(true);
        this.loading.set(false);
        return;
      }
      this.currentId = id;
      this.loadFacility(id);
    });
  }

  /**
   * The public articles list has no facility filter, so the facility's own articles are picked out of
   * the published pages here. Ten pages is the cap: past that the tab would be partial, which the
   * backend needs a filter for.
   */
  private loadArticles(facilityId: number): void {
    this.api.getArticles('', 1).subscribe({
      next: (first) => {
        const mine = first.items.filter((item) => item.facilityId === facilityId);
        const lastPage = Math.min(first.totalPages, 10);
        if (lastPage <= 1) {
          this.articles.set(mine);
          return;
        }
        let collected = mine;
        const readPage = (page: number): void => {
          if (page > lastPage) {
            this.articles.set(collected);
            return;
          }
          this.api.getArticles('', page).subscribe({
            next: (next) => {
              collected = collected.concat(next.items.filter((item) => item.facilityId === facilityId));
              readPage(page + 1);
            },
            error: () => this.articles.set(collected)
          });
        };
        readPage(2);
      },
      error: () => this.articles.set([])
    });
  }

  loadFacility(id = this.currentId): void {
    this.loading.set(true);
    this.error.set(null);
    this.notFound.set(false);

    this.api.getFacilityById(id).subscribe({
      next: (data) => {
        this.facility.set(data);
        this.loading.set(false);
        this.loadArticles(id);
        this.api.recordMetric(id, 1).subscribe({ error: () => undefined });
      },
      error: (err: HttpErrorResponse) => {
        if (err.status === 404) {
          this.notFound.set(true);
        } else {
          this.error.set(describeHttpError(err));
        }
        this.loading.set(false);
      }
    });
  }

  setTab(tab: FacilityTab): void {
    this.activeTab.set(tab);
  }

  /** Publication date in the UI's own language, matching the rest of the site. */
  dateLabel(value: string): string {
    return new Date(value).toLocaleDateString(uiDateLocale(), { day: 'numeric', month: 'long', year: 'numeric' });
  }
}
