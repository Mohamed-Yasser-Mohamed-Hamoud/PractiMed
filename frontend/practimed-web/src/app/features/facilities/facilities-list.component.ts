import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { FacilitySummary, Governorate, PagedResult } from '../../core/models/practimed.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { ApiFailure, describeHttpError } from '../../core/http-error';
import { SmartImageComponent } from '../../shared/components/smart-image/smart-image.component';
import { PaginationComponent } from '../../shared/components/pagination/pagination.component';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';
import { TrustBannerComponent } from '../../shared/components/trust-banner/trust-banner.component';

@Component({
  selector: 'app-facilities-list',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    PaginationComponent,
    StateFeedbackComponent,
    TrustBannerComponent,
    SmartImageComponent
  ],
  templateUrl: './facilities-list.component.html',
  styleUrl: './facilities-list.component.scss'
})
export class FacilitiesListComponent implements OnInit {
  private readonly api = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);

  readonly loading = signal(true);
  readonly error = signal<ApiFailure | null>(null);
  readonly governorates = signal<Governorate[]>([]);
  readonly facilities = signal<PagedResult<FacilitySummary> | null>(null);
  readonly page = signal(1);

  readonly filterForm = this.fb.group({
    governorateId: ['']
  });

  ngOnInit(): void {
    forkJoin({
      governorates: this.api.getGovernorates(),
      facilities: this.api.getFacilities(1, 12)
    }).subscribe({
      next: ({ governorates, facilities }) => {
        this.governorates.set(governorates);
        this.facilities.set(facilities);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.error.set(describeHttpError(err));
        this.loading.set(false);
      }
    });
  }

  loadPage(page = this.page()): void {
    const govId = this.filterForm.controls.governorateId.value;
    this.page.set(page);
    this.loading.set(true);
    this.error.set(null);
    this.api.getFacilities(page, 12, govId ? Number(govId) : null).subscribe({
      next: (res) => {
        this.facilities.set(res);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.error.set(describeHttpError(err));
        this.loading.set(false);
      }
    });
  }

  resetFilter(): void {
    this.filterForm.patchValue({ governorateId: '' });
    this.loadPage(1);
  }
}
