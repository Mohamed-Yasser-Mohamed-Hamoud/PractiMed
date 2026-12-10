import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProviderApiService } from '../../core/provider/provider-api.service';

interface PostRow {
  key: string;
  kind: 'training' | 'equipment';
  label: string;
  title: string;
  subtitle: string;
  status: string;
  editLink: string;
  publicLink: string;
}

/**
 * المنشورات: everything this facility has published, courses and equipment in one list, each one
 * opening on the provider page that already edits it. Built on the two lists the portal already
 * loads, so there is no second source of truth for what a facility has posted.
 */
@Component({
  selector: 'app-provider-posts',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">المنشورات</h1>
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
      <div class="pm-table-wrap">
        <table class="pm-table">
          <thead>
            <tr>
              <th scope="col">النوع</th>
              <th scope="col">المنشور</th>
              <th scope="col">التفاصيل</th>
              <th scope="col">الحالة</th>
              <th scope="col">تعديل</th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track row.key) {
              <tr>
                <td>{{ row.label }}</td>
                <td>{{ row.title }}</td>
                <td class="pm-muted">{{ row.subtitle }}</td>
                <td>{{ row.status }}</td>
                <td>
                  <a class="pm-btn pm-btn--ghost" [routerLink]="row.editLink">تعديل</a>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
      <p class="pm-muted pm-mt">{{ rows().length }} منشوراً.</p>
    }
  `
})
export class ProviderPostsComponent {
  private readonly api = inject(ProviderApiService);

  readonly loading = signal(true);
  private readonly training = signal<PostRow[]>([]);
  private readonly equipment = signal<PostRow[]>([]);
  readonly rows = computed(() => [...this.training(), ...this.equipment()]);

  constructor() {
    let pending = 2;
    const done = () => {
      pending -= 1;
      if (pending === 0) {
        this.loading.set(false);
      }
    };

    this.api.listTraining().subscribe({
      next: (items) =>
        this.training.set(
          items.map((item) => ({
            key: `t-${item.id}`,
            kind: 'training' as const,
            label: 'دورة',
            title: item.titleAr,
            subtitle: item.specialtyNameAr,
            status: item.isAvailable ? 'متاحة' : 'غير متاحة',
            editLink: `/provider/training?edit=${item.id}`,
            publicLink: `/training/${item.id}`
          }))
        ),
      error: () => undefined
    }).add(done);

    this.api.listEquipment().subscribe({
      next: (items) =>
        this.equipment.set(
          items.map((item) => ({
            key: `e-${item.id}`,
            kind: 'equipment' as const,
            label: 'جهاز',
            title: item.nameAr,
            subtitle: item.categoryNameAr,
            status: item.isAvailable ? 'متاح' : 'غير متاح',
            editLink: `/provider/equipment?edit=${item.id}`,
            publicLink: `/equipment/${item.id}`
          }))
        ),
      error: () => undefined
    }).add(done);
  }
}
