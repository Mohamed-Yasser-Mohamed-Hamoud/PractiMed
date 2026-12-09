import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FacilityDetail } from '../../core/models/practimed.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { ContactPanelComponent } from '../../shared/components/contact-panel/contact-panel.component';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';

type FacilityTab = 'overview' | 'training' | 'equipment' | 'contact';

@Component({
  selector: 'app-facility-profile',
  standalone: true,
  imports: [RouterLink, ContactPanelComponent, StateFeedbackComponent],
  templateUrl: './facility-profile.component.html',
  styleUrl: './facility-profile.component.scss'
})
export class FacilityProfileComponent implements OnInit {
  private readonly api = inject(PractiMedApiService);
  private readonly route = inject(ActivatedRoute);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly notFound = signal(false);
  readonly facility = signal<FacilityDetail | null>(null);
  readonly activeTab = signal<FacilityTab>('overview');
  private currentId = 0;

  ngOnInit(): void {
    this.route.fragment.subscribe((frag) => {
      if (frag === 'contact' || frag === 'training' || frag === 'equipment' || frag === 'overview') {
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

  loadFacility(id = this.currentId): void {
    this.loading.set(true);
    this.error.set(false);
    this.notFound.set(false);

    this.api.getFacilityById(id).subscribe({
      next: (data) => {
        this.facility.set(data);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        if (err.status === 404) {
          this.notFound.set(true);
        } else {
          this.error.set(true);
        }
        this.loading.set(false);
      }
    });
  }

  setTab(tab: FacilityTab): void {
    this.activeTab.set(tab);
  }
}
