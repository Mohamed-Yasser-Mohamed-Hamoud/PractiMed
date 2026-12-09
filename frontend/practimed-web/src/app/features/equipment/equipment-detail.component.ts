import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EquipmentDetail } from '../../core/models/practimed.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { ContactPanelComponent } from '../../shared/components/contact-panel/contact-panel.component';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';
import { TrustBannerComponent } from '../../shared/components/trust-banner/trust-banner.component';

@Component({
  selector: 'app-equipment-detail',
  standalone: true,
  imports: [RouterLink, ContactPanelComponent, StateFeedbackComponent, TrustBannerComponent],
  templateUrl: './equipment-detail.component.html',
  styleUrl: './equipment-detail.component.scss'
})
export class EquipmentDetailComponent implements OnInit {
  private readonly api = inject(PractiMedApiService);
  private readonly route = inject(ActivatedRoute);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly notFound = signal(false);
  readonly item = signal<EquipmentDetail | null>(null);
  readonly selectedImageUrl = signal<string>('/images/equip_chemistry_analyzer.jpg');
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
      this.loadEquipment(id);
    });
  }

  loadEquipment(id = this.currentId): void {
    this.loading.set(true);
    this.error.set(false);
    this.notFound.set(false);

    this.api.getEquipmentById(id).subscribe({
      next: (data) => {
        this.item.set(data);
        const primary = data.images.find((i) => i.isPrimary)?.imageUrl ?? data.images[0]?.imageUrl;
        this.selectedImageUrl.set(primary ?? '/images/equip_chemistry_analyzer.jpg');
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

  selectImage(url: string): void {
    this.selectedImageUrl.set(url);
  }
}
