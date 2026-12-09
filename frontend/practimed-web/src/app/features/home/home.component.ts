import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HomeOverview } from '../../core/models/practimed.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';
import { TrustBannerComponent } from '../../shared/components/trust-banner/trust-banner.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, TrustBannerComponent, StateFeedbackComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss'
})
export class HomeComponent implements OnInit {
  private readonly api = inject(PractiMedApiService);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly overview = signal<HomeOverview | null>(null);
  readonly providerInfoOpen = signal(false);

  readonly searchForm = this.fb.nonNullable.group({
    q: ['']
  });

  ngOnInit(): void {
    this.loadOverview();
  }

  loadOverview(): void {
    this.loading.set(true);
    this.error.set(false);
    this.api.getHomeOverview().subscribe({
      next: (data) => {
        this.overview.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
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
