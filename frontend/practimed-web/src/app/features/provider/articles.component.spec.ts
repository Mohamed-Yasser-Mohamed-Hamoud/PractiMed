import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ProviderArticlesComponent } from './articles.component';
import { ProviderApiService } from '../../core/provider/provider-api.service';

/**
 * A Free provider must never meet a dead button on the articles page: the create button is disabled,
 * a line says articles are a Gold feature, and the editor never opens.
 */
describe('ProviderArticlesComponent plan gating', () => {
  const setup = (isGold: boolean) => {
    const api = {
      getPlan: () => of({ plan: isGold ? 'Gold' : 'Free', isGold, startedAt: null, expiresAt: null, note: null, history: [] }),
      listArticles: () => of([])
    };

    TestBed.configureTestingModule({
      imports: [ProviderArticlesComponent],
      providers: [{ provide: ProviderApiService, useValue: api }]
    });

    const fixture = TestBed.createComponent(ProviderArticlesComponent);
    fixture.detectChanges();
    return fixture;
  };

  it('disables creating an article and explains that articles are Gold', () => {
    const fixture = setup(false);
    const text: string = fixture.nativeElement.textContent;
    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('button'));
    const create = buttons.find((b) => b.textContent?.includes('مقال جديد'));

    expect(text).toContain('المقالات متاحة في باقة Gold فقط');
    expect(create?.disabled).toBe(true);
  });

  it('does not open the editor when create is called on a Free plan', () => {
    const fixture = setup(false);
    const component = fixture.componentInstance;

    component.startCreate();

    expect(component.editing()).toBe(false);
  });

  it('lets a Gold provider create an article', () => {
    const fixture = setup(true);
    const text: string = fixture.nativeElement.textContent;
    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('button'));
    const create = buttons.find((b) => b.textContent?.includes('مقال جديد'));

    expect(text).not.toContain('المقالات متاحة في باقة Gold فقط');
    expect(create?.disabled).toBe(false);

    fixture.componentInstance.startCreate();
    expect(fixture.componentInstance.editing()).toBe(true);
  });
});
