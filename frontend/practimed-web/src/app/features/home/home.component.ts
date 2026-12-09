import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HomeOverview } from '../../core/models/practimed.models';
import { SessionService } from '../../core/session/session.service';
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
  readonly session = inject(SessionService);

  /**
   * Whether this visitor already has an account. The landing page must not offer "اعمل حساب" to
   * someone who is signed in, and must not tell him to sign in to see the facilities he can open.
   */
  readonly signedIn = computed(() => this.session.user() !== null);

  readonly loading = signal(true);
  readonly error = signal<ApiFailure | null>(null);
  readonly overview = signal<HomeOverview | null>(null);

  readonly searchForm = this.fb.nonNullable.group({
    q: ['']
  });

  ngOnInit(): void {
    this.session.load().subscribe();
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
