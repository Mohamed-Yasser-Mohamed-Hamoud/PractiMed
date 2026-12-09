import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HomeOverview } from '../../core/models/practimed.models';
import { StudentAuthService } from '../../core/student/student-auth.service';
import { ProviderAuthService } from '../../core/provider/provider-auth.service';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { ApiFailure, describeHttpError } from '../../core/http-error';
import { SmartImageComponent } from '../../shared/components/smart-image/smart-image.component';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';
import { TrustBannerComponent } from '../../shared/components/trust-banner/trust-banner.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, TrustBannerComponent, StateFeedbackComponent, SmartImageComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss'
})
export class HomeComponent implements OnInit {
  private readonly api = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly student = inject(StudentAuthService);
  private readonly provider = inject(ProviderAuthService);

  /** Where a signed-in visitor should go instead of being offered sign-in again. */
  readonly accountLink = computed<string | null>(() =>
    this.student.signedIn() ? '/student' : this.provider.signedIn() ? '/provider' : null
  );

  readonly loading = signal(true);
  readonly error = signal<ApiFailure | null>(null);
  readonly overview = signal<HomeOverview | null>(null);

  readonly searchForm = this.fb.nonNullable.group({
    q: ['']
  });

  ngOnInit(): void {
    this.loadOverview();
  }

  loadOverview(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getHomeOverview().subscribe({
      next: (data) => {
        this.overview.set(data);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.error.set(describeHttpError(err));
        this.loading.set(false);
      }
    });
  }

  onSearchSubmit(): void {
    const q = this.searchForm.controls.q.value.trim();
    this.router.navigate(['/search'], {
      queryParams: q ? { q } : {}
    });
  }
}
