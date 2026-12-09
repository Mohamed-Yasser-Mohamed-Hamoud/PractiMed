import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { SearchComponent } from './search.component';
import { PractiMedApiService } from '../../core/services/practimed-api.service';

describe('SearchComponent error state', () => {
  const setup = (searchImpl: () => unknown) => {
    const api = {
      getGovernorates: () => of([]),
      getSpecialties: () => of([]),
      getEquipmentCategories: () => of([]),
      getFacilityTypes: () => of([]),
      search: searchImpl
    };

    TestBed.configureTestingModule({
      imports: [SearchComponent],
      providers: [
        provideRouter([]),
        { provide: PractiMedApiService, useValue: api },
        { provide: ActivatedRoute, useValue: { queryParams: of(convertToParamMap({ q: 'PCR' })) } }
      ]
    });

    const fixture = TestBed.createComponent(SearchComponent);
    fixture.detectChanges();
    return fixture;
  };

  it('clears the results and the count when the search fails', () => {
    const fixture = setup(() => throwError(() => new HttpErrorResponse({ status: 500 })));
    const component = fixture.componentInstance;

    expect(component.results()).toBeNull();
    expect(component.error()).not.toBeNull();
    expect(fixture.nativeElement.textContent).not.toContain('من أصل');
  });

  it('keeps the results when the search succeeds', () => {
    const fixture = setup(() =>
      of({ items: [], totalCount: 0, page: 1, pageSize: 12, totalPages: 0 })
    );

    expect(fixture.componentInstance.results()).not.toBeNull();
    expect(fixture.componentInstance.error()).toBeNull();
  });
});
