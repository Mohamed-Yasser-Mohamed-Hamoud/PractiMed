import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../../environments/environment';
import { ReviewsSectionComponent } from './reviews-section.component';

const payload = {
  averageRating: 4.5,
  reviewCount: 2,
  reviews: [
    {
      id: 11,
      targetType: 'Student',
      targetId: 7,
      targetName: 'سارة عبد الرحمن',
      authorUserId: 3,
      authorName: 'د. هدى الشافعي',
      authorRole: 'Provider',
      authorFacilityName: 'معمل النور',
      rating: 5,
      note: 'طالبة منظمة ومهتمة.',
      createdAt: '2026-12-09T10:00:00Z',
      updatedAt: null,
      canEdit: true
    },
    {
      id: 12,
      targetType: 'Student',
      targetId: 7,
      targetName: 'سارة عبد الرحمن',
      authorUserId: 4,
      authorName: 'أحمد سمير',
      authorRole: 'Student',
      authorFacilityName: null,
      rating: 4,
      note: 'تجربة جيدة.',
      createdAt: '2026-12-09T11:00:00Z',
      updatedAt: null,
      canEdit: false
    }
  ]
};

describe('ReviewsSectionComponent', () => {
  let http: HttpTestingController;

  const setup = (readOnly = false) => {
    TestBed.configureTestingModule({
      imports: [ReviewsSectionComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    });

    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ReviewsSectionComponent);
    fixture.componentRef.setInput('targetType', 'Student');
    fixture.componentRef.setInput('targetId', 7);
    fixture.componentRef.setInput('readOnly', readOnly);
    fixture.detectChanges();

    http.expectOne(`${environment.apiBaseUrl}/auth/me`).flush({ signedIn: true, user: null });
    http.expectOne(`${environment.apiBaseUrl}/students/7/reviews`).flush(payload);
    fixture.detectChanges();
    return fixture;
  };

  afterEach(() => http.verify());

  it('shows the average, the count and every comment it received', () => {
    const fixture = setup();
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('4.5');
    expect(text).toContain('2 تعليق');
    expect(text).toContain('د. هدى الشافعي');
    expect(text).toContain('معمل النور');
    expect(text).toContain('طالبة منظمة ومهتمة.');
  });

  it('offers edit only on the comment this account wrote', () => {
    const fixture = setup();
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')).map((b) =>
      (b as HTMLButtonElement).textContent?.trim()
    );

    expect(buttons.filter((label) => label === 'تعديل').length).toBe(1);
    expect(buttons.filter((label) => label === 'حذف').length).toBe(1);
  });

  it('hides the comment form in read-only mode', () => {
    const fixture = setup(true);

    expect(fixture.nativeElement.querySelector('textarea')).toBeNull();
    expect((fixture.nativeElement.textContent as string)).not.toContain('أضف تعليقك');
  });

  it('posts a comment and reloads the list', () => {
    const fixture = setup();
    const component = fixture.componentInstance;

    component.note.set('تعليق جديد على الطالب.');
    component.rating.set(3);
    component.submit();

    const request = http.expectOne(`${environment.apiBaseUrl}/reviews`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      targetType: 'Student',
      targetId: 7,
      rating: 3,
      note: 'تعليق جديد على الطالب.'
    });
    request.flush({ ...payload.reviews[0], id: 13, note: 'تعليق جديد على الطالب.' });

    http.expectOne(`${environment.apiBaseUrl}/students/7/reviews`).flush(payload);
    expect(component.note()).toBe('');
  });

  it('refuses to send an empty comment', () => {
    const fixture = setup();
    const component = fixture.componentInstance;

    component.note.set(' ');
    component.submit();

    expect(component.error()).not.toBeNull();
    http.expectNone(`${environment.apiBaseUrl}/reviews`);
  });
});
