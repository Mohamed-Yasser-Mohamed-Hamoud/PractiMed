import { HttpErrorResponse } from '@angular/common/http';
import { arabicDuration, egpPrice } from '../../core/services/arabic-text';
import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TrainingDetail } from '../../core/models/practimed.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { ApiFailure, describeHttpError } from '../../core/http-error';
import { SmartImageComponent } from '../../shared/components/smart-image/smart-image.component';
import { ContactPanelComponent } from '../../shared/components/contact-panel/contact-panel.component';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';
import { TrustBannerComponent } from '../../shared/components/trust-banner/trust-banner.component';

@Component({
  selector: 'app-training-detail',
  standalone: true,
  imports: [RouterLink, ContactPanelComponent, StateFeedbackComponent, TrustBannerComponent, SmartImageComponent],
  templateUrl: './training-detail.component.html',
  styleUrl: './training-detail.component.scss'
})
export class TrainingDetailComponent implements OnInit {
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
  readonly item = signal<TrainingDetail | null>(null);
  private currentId = 0;

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const id = Number(params.get('id'));
      if (!Number.isFinite(id) || id <= 0) {
        this.notFound.set(true);
        this.loading.set(false);
        return;
      }
      this.currentId = id;
      this.loadTraining(id);
    });
  }

  loadTraining(id = this.currentId): void {
    this.loading.set(true);
    this.error.set(null);
    this.notFound.set(false);

    this.api.getTrainingById(id).subscribe({
      next: (data) => {
        this.item.set(data);
        this.loading.set(false);
        this.api.recordMetric(data.facilityId, 3).subscribe({ error: () => undefined });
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
}
