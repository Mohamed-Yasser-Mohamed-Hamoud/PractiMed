import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { ContactPanelComponent } from './shared/components/contact-panel/contact-panel.component';

describe('PractiMed App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App, ContactPanelComponent],
      providers: [provideRouter([]), provideHttpClient()]
    }).compileComponents();
  });

  it('should create the app shell with header, main, and footer', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('app-header')).toBeTruthy();
    expect(compiled.querySelector('main')).toBeTruthy();
    expect(compiled.querySelector('app-footer')).toBeTruthy();
  });

  it('ContactPanel should only render tel and WhatsApp links when valid numbers exist', () => {
    const fixture = TestBed.createComponent(ContactPanelComponent);
    fixture.componentRef.setInput('contact', {
      phoneNumber: null,
      whatsAppNumber: null,
      email: 'demo@practimed.example',
      website: null
    });
    fixture.componentRef.setInput('isDemoData', true);
    fixture.componentRef.setInput('startExpanded', true);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('a[href^="tel:"]')).toBeNull();
    expect(compiled.querySelector('a[href^="https://wa.me/"]')).toBeNull();
    expect(compiled.querySelector('a[href^="mailto:"]')).toBeTruthy();

    fixture.componentRef.setInput('contact', {
      phoneNumber: '0233300000',
      whatsAppNumber: '01001234567',
      email: null,
      website: null
    });
    fixture.detectChanges();

    expect(compiled.querySelector('a[href^="tel:"]')?.getAttribute('href')).toBe('tel:0233300000');
    expect(compiled.querySelector('a[href^="https://wa.me/"]')?.getAttribute('href')).toBe('https://wa.me/201001234567');
  });
});
