import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  EquipmentDetail,
  EquipmentListItem,
  EquipmentUpsert,
  ImageStatus,
  ProviderFacilityDetail,
  ProviderFacilityUpdate,
  TrainingDetail,
  TrainingListItem,
  TrainingUpsert,
  ProviderAnalytics,
  ProviderArticle,
  ProviderArticleUpsert,
  ProviderPaymentInfo,
  ProviderPlan
} from './provider.models';

/** Everything under /api/provider except authentication, which lives in ProviderAuthService. */
@Injectable({ providedIn: 'root' })
export class ProviderApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/provider`;

  getFacility(): Observable<ProviderFacilityDetail> {
    return this.http.get<ProviderFacilityDetail>(`${this.base}/facility`, { withCredentials: true });
  }

  updateFacility(body: ProviderFacilityUpdate): Observable<ProviderFacilityDetail> {
    return this.http.put<ProviderFacilityDetail>(`${this.base}/facility`, body, { withCredentials: true });
  }

  listEquipment(): Observable<EquipmentListItem[]> {
    return this.http.get<EquipmentListItem[]>(`${this.base}/equipment`, { withCredentials: true });
  }

  getEquipment(id: number): Observable<EquipmentDetail> {
    return this.http.get<EquipmentDetail>(`${this.base}/equipment/${id}`, { withCredentials: true });
  }

  createEquipment(body: EquipmentUpsert): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(`${this.base}/equipment`, body, { withCredentials: true });
  }

  updateEquipment(id: number, body: EquipmentUpsert): Observable<void> {
    return this.http.put<void>(`${this.base}/equipment/${id}`, body, { withCredentials: true });
  }

  deleteEquipment(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/equipment/${id}`, { withCredentials: true });
  }

  listTraining(): Observable<TrainingListItem[]> {
    return this.http.get<TrainingListItem[]>(`${this.base}/training`, { withCredentials: true });
  }

  getTraining(id: number): Observable<TrainingDetail> {
    return this.http.get<TrainingDetail>(`${this.base}/training/${id}`, { withCredentials: true });
  }

  createTraining(body: TrainingUpsert): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(`${this.base}/training`, body, { withCredentials: true });
  }

  updateTraining(id: number, body: TrainingUpsert): Observable<void> {
    return this.http.put<void>(`${this.base}/training/${id}`, body, { withCredentials: true });
  }

  deleteTraining(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/training/${id}`, { withCredentials: true });
  }

  imageStatus(): Observable<ImageStatus> {
    return this.http.get<ImageStatus>(`${this.base}/images/status`, { withCredentials: true });
  }

  uploadFacilityImage(file: File, altText: string): Observable<{ id: number; imageUrl: string }> {
    return this.upload(`${this.base}/facility/images`, file, altText);
  }

  uploadEquipmentImage(equipmentId: number, file: File, altText: string): Observable<{ id: number; imageUrl: string }> {
    return this.upload(`${this.base}/equipment/${equipmentId}/images`, file, altText);
  }

  uploadTrainingImage(trainingId: number, file: File, altText: string): Observable<{ id: number; imageUrl: string }> {
    return this.upload(`${this.base}/training/${trainingId}/images`, file, altText);
  }

  deleteFacilityImage(imageId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/facility/images/${imageId}`, { withCredentials: true });
  }

  deleteEquipmentImage(imageId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/equipment/images/${imageId}`, { withCredentials: true });
  }

  deleteTrainingImage(imageId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/training/images/${imageId}`, { withCredentials: true });
  }

  private upload(url: string, file: File, altText: string): Observable<{ id: number; imageUrl: string }> {
    const form = new FormData();
    form.append('file', file);
    form.append('altText', altText);
    return this.http.post<{ id: number; imageUrl: string }>(url, form, { withCredentials: true });
  }

  getPlan(): Observable<ProviderPlan> {
    return this.http.get<ProviderPlan>(`${this.base}/plan`, { withCredentials: true });
  }

  getPaymentInfo(): Observable<ProviderPaymentInfo> {
    return this.http.get<ProviderPaymentInfo>(`${this.base}/plan/payment`, { withCredentials: true });
  }

  /** The amount, the reference and the receipt go in one multipart body; the server checks the amount. */
  submitPayment(amount: number, reference: string, receipt: File | null): Observable<ProviderPaymentInfo> {
    const form = new FormData();
    form.append('amount', String(amount));
    form.append('reference', reference);
    if (receipt) {
      form.append('receipt', receipt);
    }
    return this.http.post<ProviderPaymentInfo>(`${this.base}/plan/payment`, form, { withCredentials: true });
  }

  getAnalytics(range: '7' | '30' | 'all'): Observable<ProviderAnalytics> {
    return this.http.get<ProviderAnalytics>(`${this.base}/analytics`, {
      params: { range },
      withCredentials: true
    });
  }

  listArticles(): Observable<ProviderArticle[]> {
    return this.http.get<ProviderArticle[]>(`${this.base}/articles`, { withCredentials: true });
  }

  createArticle(body: ProviderArticleUpsert): Observable<ProviderArticle> {
    return this.http.post<ProviderArticle>(`${this.base}/articles`, body, { withCredentials: true });
  }

  updateArticle(id: number, body: ProviderArticleUpsert): Observable<ProviderArticle> {
    return this.http.put<ProviderArticle>(`${this.base}/articles/${id}`, body, { withCredentials: true });
  }

  submitArticle(id: number): Observable<ProviderArticle> {
    return this.http.post<ProviderArticle>(`${this.base}/articles/${id}/submit`, {}, { withCredentials: true });
  }

  deleteArticle(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/articles/${id}`, { withCredentials: true });
  }

  setPromotion(trainingId: number, isPromoted: boolean): Observable<{ id: number; isPromoted: boolean; maxPromoted: number }> {
    return this.http.put<{ id: number; isPromoted: boolean; maxPromoted: number }>(
      `${this.base}/training/${trainingId}/promotion`,
      { isPromoted },
      { withCredentials: true }
    );
  }
}
