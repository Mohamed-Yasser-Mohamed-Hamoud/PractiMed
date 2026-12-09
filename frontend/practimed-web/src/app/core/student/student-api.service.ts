import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  PagedStudents,
  ProfileReviews,
  Review,
  ReviewCreate,
  ReviewWrite,
  StudentProfile
} from '../student/student.models';

/** Student list and profiles as another signed-in account reads them. */
@Injectable({ providedIn: 'root' })
export class StudentApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/students`;

  list(q: string, page = 1, pageSize = 20): Observable<PagedStudents> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (q.trim()) {
      params = params.set('q', q.trim());
    }

    return this.http.get<PagedStudents>(this.base, { params, withCredentials: true });
  }

  getProfile(id: number): Observable<StudentProfile> {
    return this.http.get<StudentProfile>(`${this.base}/${id}`, { withCredentials: true });
  }
}

/** Comments and ratings on a student profile or a facility profile. */
@Injectable({ providedIn: 'root' })
export class ReviewsService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  forFacility(facilityId: number): Observable<ProfileReviews> {
    return this.http.get<ProfileReviews>(`${this.base}/facilities/${facilityId}/reviews`);
  }

  forStudent(studentId: number): Observable<ProfileReviews> {
    return this.http.get<ProfileReviews>(`${this.base}/students/${studentId}/reviews`, { withCredentials: true });
  }

  mine(): Observable<Review[]> {
    return this.http.get<Review[]>(`${this.base}/reviews/mine`, { withCredentials: true });
  }

  create(body: ReviewCreate): Observable<Review> {
    return this.http.post<Review>(`${this.base}/reviews`, body, { withCredentials: true });
  }

  update(id: number, body: ReviewWrite): Observable<Review> {
    return this.http.put<Review>(`${this.base}/reviews/${id}`, body, { withCredentials: true });
  }

  remove(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/reviews/${id}`, { withCredentials: true });
  }
}
