import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { SessionService } from '../session/session.service';
import { StudentAuthService } from './student-auth.service';
import { RegisterStudent } from './student.models';

describe('StudentAuthService', () => {
  let auth: StudentAuthService;
  let session: SessionService;
  let http: HttpTestingController;

  const me = {
    userId: 42,
    fullName: 'سارة عبد الرحمن',
    email: 'sara@example.com',
    phoneNumber: '01122334455',
    university: 'جامعة المنصورة',
    academicYear: 3,
    averageRating: null,
    reviewCount: 0,
    reviews: []
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    auth = TestBed.inject(StudentAuthService);
    session = TestBed.inject(SessionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('registers through the student endpoint and marks the session', () => {
    const body: RegisterStudent = {
      fullName: 'سارة عبد الرحمن',
      email: 'sara@example.com',
      phoneNumber: '01122334455',
      university: 'جامعة المنصورة',
      academicYear: 3,
      password: 'Str0ngPass!23',
      confirmPassword: 'Str0ngPass!23'
    };

    auth.register(body).subscribe();

    const request = http.expectOne(`${environment.apiBaseUrl}/student/auth/register`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    request.flush(me);

    expect(auth.me()?.userId).toBe(42);
    expect(auth.signedIn()).toBe(true);
    expect(session.user()?.role).toBe('Student');
  });

  it('signs in with email and password only, and clears the session on logout', () => {
    auth.login('sara@example.com', 'Str0ngPass!23').subscribe();
    const login = http.expectOne(`${environment.apiBaseUrl}/student/auth/login`);
    expect(login.request.body).toEqual({ email: 'sara@example.com', password: 'Str0ngPass!23' });
    login.flush(me);
    expect(auth.signedIn()).toBe(true);

    auth.logout().subscribe();
    const logout = http.expectOne(`${environment.apiBaseUrl}/student/auth/logout`);
    logout.flush(null);

    expect(auth.signedIn()).toBe(false);
    expect(session.user()).toBeNull();
  });

  it('reports who is signed in from the session endpoint', () => {
    session.load().subscribe();

    const request = http.expectOne(`${environment.apiBaseUrl}/auth/me`);
    request.flush({
      signedIn: true,
      user: { userId: 42, fullName: 'سارة عبد الرحمن', role: 'Student', facilityName: null }
    });

    expect(session.signedIn()).toBe(true);
    expect(session.isStudent()).toBe(true);
  });

  it('treats a signed-out visitor as no session instead of an error', () => {
    let result: unknown = 'not-set';
    session.load().subscribe((user) => (result = user));

    http.expectOne(`${environment.apiBaseUrl}/auth/me`).flush({ signedIn: false, user: null });

    expect(result).toBeNull();
    expect(session.signedIn()).toBe(false);
  });
});
