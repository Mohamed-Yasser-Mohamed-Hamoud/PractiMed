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
  TrainingUpsert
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
}
