import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProviderApiService } from '../../core/provider/provider-api.service';
import { SmartImageComponent } from '../../shared/components/smart-image/smart-image.component';

interface PostCard {
  key: string;
  kind: 'training' | 'equipment';
  label: string;
  title: string;
  subtitle: string;
  status: string;
  available: boolean;
  editLink: string[];
  editQuery: { edit: number };
  publicLink: string;
  imageUrl: string | null;
  fallback: string;
}

/**
 * المنشورات: everything this facility has published, courses and equipment, as the same cards the
 * public catalogue uses: the picture, the title, the specialty or category, the status and the edit
 * action. Each card opens the provider page that already edits that item, with the item loaded.
 * Built on the two lists the portal already loads, so there is no second source of truth for what a
 * facility has posted.
 */
@Component({
  selector: 'app-provider-posts',
  standalone: true,
  imports: [RouterLink, SmartImageComponent],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">
        المنشورات
        @if (!loading()) {
          <span class="pm-badge pm-badge--neutral">{{ rows().length }}</span>
        }
      </h1>
    </div>
    <p class="pm-muted">
      كل ما نشرته منشأتك من دورات وأجهزة في مكان واحد. افتح أي منشور لتعديله أو لرؤية صفحته العامة.
    </p>

    @if (loading()) {
      <p class="pm-muted">جارٍ التحميل…</p>
    } @else if (rows().length === 0) {
      <p class="pm-muted">
        لا توجد منشورات بعد. أضف دورة من «إضافة دورة» أو جهازاً من «إضافة أجهزة» وسيظهر هنا.
      </p>
    } @else {
      <div class="pm-post-grid">
        @for (row of rows(); track row.key) {
          <article class="pm-card pm-post-card">
            <div class="pm-post-card__media">
              <app-smart-image [src]="row.imageUrl" [fallback]="row.fallback" [alt]="row.title" />
            </div>

            <div class="pm-post-card__body">
              <div class="pm-post-card__badges">
                <span
                  class="pm-badge pm-post-card__kind"
                  [class.is-training]="row.kind === 'training'"
                  [class.is-equipment]="row.kind === 'equipment'">
                  {{ row.label }}
                </span>
                @if (row.subtitle) {
                  <span class="pm-badge pm-post-card__spec">{{ row.subtitle }}</span>
                }
              </div>

              <h2 class="text-title-lg pm-post-card__title">{{ row.title }}</h2>

              <p class="pm-post-card__status">
                <span class="pm-badge pm-post-card__state" [class.is-off]="!row.available">{{ row.status }}</span>
                @if (pending()) {
                  <span class="pm-chip pm-chip--pending">قيد الاعتماد — لا يظهر للطلاب</span>
                }
              </p>

              <div class="pm-post-card__actions">
                <a class="pm-btn pm-btn--primary" [routerLink]="row.editLink" [queryParams]="row.editQuery">
                  تعديل
                </a>
                <a class="pm-btn pm-btn--outline" [routerLink]="row.publicLink">الصفحة العامة</a>
              </div>
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [
    `
      .pm-post-grid {
        display: grid;
        grid-template-columns: 1fr;
        gap: var(--pm-gutter-lg);
        margin-top: var(--pm-gutter-md);
        align-items: stretch;
      }

      @media (min-width: 768px) {
        .pm-post-grid {
          grid-template-columns: repeat(2, 1fr);
        }
      }

      @media (min-width: 1100px) {
        .pm-post-grid {
          grid-template-columns: repeat(3, 1fr);
        }
      }

      .pm-post-card {
        overflow: hidden;
        display: flex;
        flex-direction: column;
        padding: 0;
      }

      .pm-post-card__media {
        width: 100%;
        aspect-ratio: 16 / 9;
        background-color: var(--pm-surface-container-low);
        overflow: hidden;
      }

      .pm-post-card__body {
        padding: var(--pm-gutter-lg);
        display: flex;
        flex-direction: column;
        gap: var(--pm-gutter-sm);
        flex: 1;
      }

      .pm-post-card__badges {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
      }

      .pm-post-card__title {
        margin: 0;
        font-weight: 700;
        line-height: 1.4;
      }

      .pm-post-card__status {
        margin: 0;
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        align-items: center;
      }

      .pm-post-card__kind.is-training {
        background: #d8f0ee;
        color: #0d5c55;
      }

      .pm-post-card__kind.is-equipment {
        background: #dde8fb;
        color: #1d3f7a;
      }

      .pm-post-card__spec {
        background: #eef1f5;
        color: #3c4757;
      }

      .pm-post-card__state {
        background: #e3f4e6;
        color: #1c5a2a;
      }

      .pm-post-card__state.is-off {
        background: #eef1f5;
        color: #5b6472;
      }

      .pm-post-card__actions {
        margin-top: auto;
        padding-top: var(--pm-gutter-sm);
        display: flex;
        flex-wrap: wrap;
        gap: var(--pm-gutter-sm);
      }
    `
  ]
})
export class ProviderPostsComponent {
  private readonly api = inject(ProviderApiService);

  readonly loading = signal(true);
  readonly approvalStatus = signal<string | null>(null);
  readonly pending = computed(() => {
    const status = this.approvalStatus();
    return !!status && status !== 'Approved';
  });
  private readonly training = signal<PostCard[]>([]);
  private readonly equipment = signal<PostCard[]>([]);
  readonly rows = computed(() => [...this.training(), ...this.equipment()]);

  constructor() {
    this.api.getFacility().subscribe({
      next: (facility) => this.approvalStatus.set(facility.approvalStatus),
      error: () => undefined
    });

    let pending = 2;
    const done = () => {
      pending -= 1;
      if (pending === 0) {
        this.loading.set(false);
      }
    };

    this.api
      .listTraining()
      .subscribe({
        next: (items) => {
          this.training.set(
            items.map((item) => ({
              key: `t-${item.id}`,
              kind: 'training' as const,
              label: 'دورة',
              title: item.titleAr,
              subtitle: item.specialtyNameAr,
              status: item.isAvailable ? 'متاحة' : 'غير متاحة',
              available: item.isAvailable,
              editLink: ['/provider/training'],
              editQuery: { edit: item.id },
              publicLink: `/training/${item.id}`,
              imageUrl: null,
              fallback: '/images/placeholder_training.svg'
            }))
          );

          // The list only carries an image count, so the picture itself comes from the item's own
          // detail call, one per post that actually has one.
          for (const item of items) {
            if (item.imageCount > 0) {
              this.api.getTraining(item.id).subscribe({
                next: (detail) => {
                  const url = detail.images[0]?.imageUrl;
                  if (url) {
                    this.patch(`t-${item.id}`, url);
                  }
                },
                error: () => undefined
              });
            }
          }
        },
        error: () => undefined
      })
      .add(done);

    this.api
      .listEquipment()
      .subscribe({
        next: (items) => {
          this.equipment.set(
            items.map((item) => ({
              key: `e-${item.id}`,
              kind: 'equipment' as const,
              label: 'جهاز',
              title: item.nameAr,
              subtitle: item.categoryNameAr || item.specialtyNameAr,
              status: item.isAvailable ? 'متاح' : 'غير متاح',
              available: item.isAvailable,
              editLink: ['/provider/equipment'],
              editQuery: { edit: item.id },
              publicLink: `/equipment/${item.id}`,
              imageUrl: null,
              fallback: '/images/placeholder_equipment.svg'
            }))
          );

          for (const item of items) {
            if (item.imageCount > 0) {
              this.api.getEquipment(item.id).subscribe({
                next: (detail) => {
                  const url = detail.images[0]?.imageUrl;
                  if (url) {
                    this.patch(`e-${item.id}`, url);
                  }
                },
                error: () => undefined
              });
            }
          }
        },
        error: () => undefined
      })
      .add(done);
  }

  private patch(key: string, imageUrl: string): void {
    this.training.update((list) => list.map((row) => (row.key === key ? { ...row, imageUrl } : row)));
    this.equipment.update((list) => list.map((row) => (row.key === key ? { ...row, imageUrl } : row)));
  }
}
