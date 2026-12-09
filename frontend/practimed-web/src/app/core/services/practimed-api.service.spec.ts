import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { PractiMedApiService } from './practimed-api.service';

describe('PractiMedApiService', () => {
  let api: PractiMedApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    api = TestBed.inject(PractiMedApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends every active filter to the search endpoint', () => {
    api
      .search({
        q: 'معمل',
        type: 'equipment',
        specialtyId: 4,
        categoryId: 2,
        governorateId: 1,
        facilityTypeId: 1,
        supervisedOnly: true,
        availableOnly: true,
        sort: 'name',
        page: 2,
        pageSize: 12
      })
      .subscribe();

    const request = http.expectOne((req) => req.url === `${environment.apiBaseUrl}/search`);
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('q')).toBe('معمل');
    expect(request.request.params.get('type')).toBe('equipment');
    expect(request.request.params.get('specialtyId')).toBe('4');
    expect(request.request.params.get('categoryId')).toBe('2');
    expect(request.request.params.get('governorateId')).toBe('1');
    expect(request.request.params.get('facilityTypeId')).toBe('1');
    expect(request.request.params.get('supervisedOnly')).toBe('true');
    expect(request.request.params.get('availableOnly')).toBe('true');
    expect(request.request.params.get('sort')).toBe('name');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('12');
    request.flush({ items: [], totalCount: 0, page: 1, pageSize: 12, totalPages: 0 });
  });

  it('omits filters that are not set', () => {
    api.search({ type: 'all', page: 1, pageSize: 12 }).subscribe();

    const request = http.expectOne((req) => req.url === `${environment.apiBaseUrl}/search`);
    expect(request.request.params.has('q')).toBe(false);
    expect(request.request.params.has('governorateId')).toBe(false);
    request.flush({ items: [], totalCount: 0, page: 1, pageSize: 12, totalPages: 0 });
  });

  it('calls the detail endpoints by id', () => {
    api.getFacilityById(3).subscribe();
    http.expectOne(`${environment.apiBaseUrl}/facilities/3`).flush({});

    api.getEquipmentById(5).subscribe();
    http.expectOne(`${environment.apiBaseUrl}/equipment/5`).flush({});

    api.getTrainingById(2).subscribe();
    http.expectOne(`${environment.apiBaseUrl}/training/2`).flush({});
  });
});
