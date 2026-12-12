import { Component, computed, HostListener, inject, OnInit, signal } from '@angular/core';
import { arabicDuration, egpPrice } from '../../core/services/arabic-text';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import {
  EquipmentCategory,
  FacilityType,
  Governorate,
  PagedResult,
  SearchFilters,
  SearchResultItem,
  Specialty
} from '../../core/models/practimed.models';
import { PractiMedApiService } from '../../core/services/practimed-api.service';
import { ApiFailure, describeHttpError } from '../../core/http-error';
import { SmartImageComponent } from '../../shared/components/smart-image/smart-image.component';
import { PaginationComponent } from '../../shared/components/pagination/pagination.component';
import { StateFeedbackComponent } from '../../shared/components/state-feedback/state-feedback.component';
import { TrustBannerComponent } from '../../shared/components/trust-banner/trust-banner.component';

interface ActiveChip {
  key: string;
  label: string;
}

@Component({
  selector: 'app-search',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    PaginationComponent,
    StateFeedbackComponent,
    TrustBannerComponent,
    SmartImageComponent
  ],
  templateUrl: './search.component.html',
  styleUrl: './search.component.scss'
})
export class SearchComponent implements OnInit {
  /** A duration typed as «2 شهر» is read as «شهرين» on the card. */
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
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly governorates = signal<Governorate[]>([]);
  readonly specialties = signal<Specialty[]>([]);
  readonly categories = signal<EquipmentCategory[]>([]);
  readonly facilityTypes = signal<FacilityType[]>([]);

  readonly loading = signal(true);
  readonly error = signal<ApiFailure | null>(null);
  readonly results = signal<PagedResult<SearchResultItem> | null>(null);
  readonly currentPage = signal(1);
  readonly mobileSheetOpen = signal(false);

  readonly pageSize = 12;

  readonly filterForm = this.fb.group({
    q: [''],
    type: ['facilities' as 'training' | 'equipment' | 'facilities'],
    specialtyId: ['' as string],
    categoryId: ['' as string],
    governorateId: ['' as string],
    facilityTypeId: ['' as string],
    supervisedOnly: [false],
    availableOnly: [false],
    sort: ['training-first']
  });

  /** The three sections the discovery page offers. Each shows one kind of thing and nothing else. */
  readonly sections = [
    { type: 'facilities' as const, label: 'البحث والاستكشاف', hint: 'معامل ومستشفيات خاصة' },
    { type: 'training' as const, label: 'التدريب العملي', hint: 'دورات وورش عمل' },
    { type: 'equipment' as const, label: 'الأجهزة الطبية', hint: 'أجهزة متاحة' }
  ];

  readonly currentSection = computed(() => {
    const type = this.filterForm.controls.type.value;
    return this.sections.find((s) => s.type === type) ?? this.sections[0];
  });

  readonly activeChips = computed<ActiveChip[]>(() => {
    // Depend on results() so chips re-evaluate whenever a search completes
    this.results();
    const v = this.filterForm.getRawValue();
    const chips: ActiveChip[] = [];

    if (v.q?.trim()) {
      chips.push({ key: 'q', label: `بحث: ${v.q.trim()}` });
    }
    if (v.specialtyId) {
      const spec = this.specialties().find((s) => s.id === Number(v.specialtyId));
      if (spec) chips.push({ key: 'specialtyId', label: spec.nameAr });
    }
    if (v.categoryId) {
      const cat = this.categories().find((c) => c.id === Number(v.categoryId));
      if (cat) chips.push({ key: 'categoryId', label: cat.nameAr });
    }
    if (v.governorateId) {
      const gov = this.governorates().find((g) => g.id === Number(v.governorateId));
      if (gov) chips.push({ key: 'governorateId', label: gov.nameAr });
    }
    if (v.facilityTypeId) {
      const ft = this.facilityTypes().find((f) => f.id === Number(v.facilityTypeId));
      if (ft) chips.push({ key: 'facilityTypeId', label: ft.nameAr });
    }
    if (v.supervisedOnly) {
      chips.push({ key: 'supervisedOnly', label: 'تحت إشراف عملي فقط' });
    }
    if (v.availableOnly) {
      chips.push({ key: 'availableOnly', label: 'المتاح حالياً فقط' });
    }
    return chips;
  });

  ngOnInit(): void {
    forkJoin({
      governorates: this.api.getGovernorates(),
      specialties: this.api.getSpecialties(),
      categories: this.api.getEquipmentCategories(),
      facilityTypes: this.api.getFacilityTypes()
    }).subscribe({
      next: (lookups) => {
        this.governorates.set(lookups.governorates);
        this.specialties.set(lookups.specialties);
        this.categories.set(lookups.categories);
        this.facilityTypes.set(lookups.facilityTypes);
      },
      error: (err: unknown) => {
        // Non-blocking: search results call will also report error if API is down
      }
    });

    this.route.queryParams.subscribe((params) => {
      const typeParam = params['type'];
      const validType: 'training' | 'equipment' | 'facilities' =
        typeParam === 'training' || typeParam === 'equipment' ? typeParam : 'facilities';

      this.filterForm.patchValue(
        {
          q: params['q'] ?? '',
          type: validType,
          specialtyId: params['specialtyId'] ?? '',
          categoryId: params['categoryId'] ?? '',
          governorateId: params['governorateId'] ?? '',
          facilityTypeId: params['facilityTypeId'] ?? '',
          supervisedOnly: params['supervisedOnly'] === 'true',
          availableOnly: params['availableOnly'] === 'true',
          sort: params['sort'] ?? 'training-first'
        },
        { emitEvent: false }
      );

      const page = Number(params['page']) > 0 ? Number(params['page']) : 1;
      this.currentPage.set(page);
      this.executeSearch(page);
    });
  }

  /** Switching section keeps the typed words and the filters that still apply. */
  selectSection(type: 'facilities' | 'training' | 'equipment'): void {
    if (this.filterForm.controls.type.value === type) {
      return;
    }
    this.filterForm.patchValue({ type });
    this.updateUrlAndSearch(1);
  }

  /** What the toolbar counts: facility cards in the discovery section, result cards elsewhere. */
  shownCount(): number {
    const res = this.results();
    if (!res) {
      return 0;
    }
    return (res.facilities?.length ?? 0) + res.items.length;
  }

  onFilterSubmit(): void {
    this.mobileSheetOpen.set(false);
    this.updateUrlAndSearch(1);
  }

  onFilterChanged(): void {
    if (!this.mobileSheetOpen()) {
      this.updateUrlAndSearch(1);
    }
  }

  /** Escape closes the mobile filter sheet, so the keyboard is never trapped behind it. */
  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.mobileSheetOpen()) {
      this.mobileSheetOpen.set(false);
    }
  }

  onPageChange(page: number): void {
    this.updateUrlAndSearch(page);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  clearKeyword(): void {
    this.filterForm.patchValue({ q: '' });
    this.updateUrlAndSearch(1);
  }

  removeChip(key: string): void {
    switch (key) {
      case 'q':
        this.filterForm.patchValue({ q: '' });
        break;
      case 'specialtyId':
        this.filterForm.patchValue({ specialtyId: '' });
        break;
      case 'categoryId':
        this.filterForm.patchValue({ categoryId: '' });
        break;
      case 'governorateId':
        this.filterForm.patchValue({ governorateId: '' });
        break;
      case 'facilityTypeId':
        this.filterForm.patchValue({ facilityTypeId: '' });
        break;
      case 'supervisedOnly':
        this.filterForm.patchValue({ supervisedOnly: false });
        break;
      case 'availableOnly':
        this.filterForm.patchValue({ availableOnly: false });
        break;
    }
    this.updateUrlAndSearch(1);
  }

  resetAllFilters(): void {
    this.mobileSheetOpen.set(false);
    this.filterForm.reset({
      q: '',
      type: 'facilities',
      specialtyId: '',
      categoryId: '',
      governorateId: '',
      facilityTypeId: '',
      supervisedOnly: false,
      availableOnly: false,
      sort: 'training-first'
    });
    this.updateUrlAndSearch(1);
  }

  retrySearch(): void {
    this.executeSearch(this.currentPage());
  }

  private updateUrlAndSearch(page: number): void {
    const v = this.filterForm.getRawValue();
    const queryParams: Record<string, string> = {};

    if (v.q?.trim()) queryParams['q'] = v.q.trim();
    queryParams['type'] = v.type || 'facilities';
    if (v.specialtyId) queryParams['specialtyId'] = v.specialtyId;
    if (v.categoryId) queryParams['categoryId'] = v.categoryId;
    if (v.governorateId) queryParams['governorateId'] = v.governorateId;
    if (v.facilityTypeId) queryParams['facilityTypeId'] = v.facilityTypeId;
    if (v.supervisedOnly) queryParams['supervisedOnly'] = 'true';
    if (v.availableOnly) queryParams['availableOnly'] = 'true';
    if (v.sort && v.sort !== 'training-first') queryParams['sort'] = v.sort;
    if (page > 1) queryParams['page'] = String(page);

    this.router.navigate([], {
      relativeTo: this.route,
      queryParams
    });
  }

  private executeSearch(page: number): void {
    const v = this.filterForm.getRawValue();
    const filters: SearchFilters = {
      q: v.q?.trim() || undefined,
      type: v.type || 'facilities',
      specialtyId: v.specialtyId ? Number(v.specialtyId) : null,
      categoryId: v.categoryId ? Number(v.categoryId) : null,
      governorateId: v.governorateId ? Number(v.governorateId) : null,
      facilityTypeId: v.facilityTypeId ? Number(v.facilityTypeId) : null,
      supervisedOnly: Boolean(v.supervisedOnly),
      availableOnly: Boolean(v.availableOnly),
      sort: v.sort || 'training-first',
      page,
      pageSize: this.pageSize
    };

    this.loading.set(true);
    this.error.set(null);

    this.api.search(filters).subscribe({
      next: (res) => {
        this.results.set(res);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.error.set(describeHttpError(err));
        // A failed search must not leave the previous result count on screen next to the error.
        this.results.set(null);
        this.loading.set(false);
      }
    });
  }
}
