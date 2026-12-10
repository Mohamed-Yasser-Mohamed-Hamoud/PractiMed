import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  EquipmentCategory,
  EquipmentDetail,
  EquipmentSummary,
  FacilityDetail,
  FacilitySummary,
  FacilityType,
  Governorate,
  HomeOverview,
  PagedResult,
  PublicArticle,
  PublicArticleDetail,
  SearchFilters,
  SearchResultItem,
  Specialty,
  TrainingDetail,
  TrainingSummary
} from '../models/practimed.models';

@Injectable({ providedIn: 'root' })
export class PractiMedApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getHomeOverview(): Observable<HomeOverview> {
    return this.http.get<HomeOverview>(`${this.baseUrl}/home`);
  }

  getGovernorates(): Observable<Governorate[]> {
    return this.http.get<Governorate[]>(`${this.baseUrl}/governorates`);
  }

  getSpecialties(): Observable<Specialty[]> {
    return this.http.get<Specialty[]>(`${this.baseUrl}/specialties`);
  }

  getEquipmentCategories(): Observable<EquipmentCategory[]> {
    return this.http.get<EquipmentCategory[]>(`${this.baseUrl}/equipment-categories`);
  }

  getFacilityTypes(): Observable<FacilityType[]> {
    return this.http.get<FacilityType[]>(`${this.baseUrl}/facility-types`);
  }

  search(filters: SearchFilters): Observable<PagedResult<SearchResultItem>> {
    let params = new HttpParams();
    if (filters.q) params = params.set('q', filters.q);
    if (filters.type) params = params.set('type', filters.type);
    if (filters.governorateId) params = params.set('governorateId', filters.governorateId);
    if (filters.specialtyId) params = params.set('specialtyId', filters.specialtyId);
    if (filters.categoryId) params = params.set('categoryId', filters.categoryId);
    if (filters.facilityTypeId) params = params.set('facilityTypeId', filters.facilityTypeId);
    if (filters.availableOnly) params = params.set('availableOnly', 'true');
    if (filters.supervisedOnly) params = params.set('supervisedOnly', 'true');
    if (filters.sort) params = params.set('sort', filters.sort);
    if (filters.page) params = params.set('page', filters.page);
    if (filters.pageSize) params = params.set('pageSize', filters.pageSize);

    return this.http.get<PagedResult<SearchResultItem>>(`${this.baseUrl}/search`, { params });
  }

  getFacilities(page = 1, pageSize = 12, governorateId?: number | null): Observable<PagedResult<FacilitySummary>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (governorateId) params = params.set('governorateId', governorateId);
    return this.http.get<PagedResult<FacilitySummary>>(`${this.baseUrl}/facilities`, { params });
  }

  /**
   * One anonymous counting event: a page was opened. It answers 204 either way, so nothing here
   * waits on it and a failure never shows to a visitor.
   */
  recordMetric(facilityId: number, metric: 1 | 2 | 3 | 4 | 5 | 6): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/metrics`, { facilityId, metric });
  }

  /** The reviews a facility has received, used to count its comments on the provider's page. */
  getFacilityReviews(facilityId: number): Observable<{ averageRating: number | null; count: number; items: unknown[] }> {
    return this.http.get<{ averageRating: number | null; count: number; items: unknown[] }>(
      `${this.baseUrl}/reviews/facilities/${facilityId}/reviews`
    );
  }

  getFacilityById(id: number): Observable<FacilityDetail> {
    return this.http.get<FacilityDetail>(`${this.baseUrl}/facilities/${id}`);
  }

  getEquipmentList(page = 1, pageSize = 12): Observable<PagedResult<EquipmentSummary>> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<EquipmentSummary>>(`${this.baseUrl}/equipment`, { params });
  }

  getEquipmentById(id: number): Observable<EquipmentDetail> {
    return this.http.get<EquipmentDetail>(`${this.baseUrl}/equipment/${id}`);
  }

  getTrainingList(page = 1, pageSize = 12): Observable<PagedResult<TrainingSummary>> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<TrainingSummary>>(`${this.baseUrl}/training`, { params });
  }

  getTrainingById(id: number): Observable<TrainingDetail> {
    return this.http.get<TrainingDetail>(`${this.baseUrl}/training/${id}`);
  }

  /** Published articles from Gold providers. They stay readable after a plan lapses. */
  getArticles(q = '', page = 1): Observable<PagedResult<PublicArticle>> {
    const params: Record<string, string> = {};
    if (q) {
      params['q'] = q;
    }
    if (page > 1) {
      params['page'] = String(page);
    }
    return this.http.get<PagedResult<PublicArticle>>(`${this.baseUrl}/articles`, {
      params: Object.keys(params).length > 0 ? params : undefined
    });
  }

  getArticle(slug: string): Observable<PublicArticleDetail> {
    return this.http.get<PublicArticleDetail>(`${this.baseUrl}/articles/${encodeURIComponent(slug)}`);
  }
}
