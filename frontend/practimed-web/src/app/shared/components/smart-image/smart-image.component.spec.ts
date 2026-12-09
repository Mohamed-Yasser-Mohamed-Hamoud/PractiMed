import { TestBed } from '@angular/core/testing';
import { SmartImageComponent } from './smart-image.component';

describe('SmartImageComponent', () => {
  const create = () => {
    const fixture = TestBed.createComponent(SmartImageComponent);
    fixture.detectChanges();
    return fixture;
  };

  it('uses the placeholder when the record has no image', () => {
    const fixture = create();
    fixture.componentRef.setInput('src', null);
    fixture.detectChanges();

    const img = fixture.nativeElement.querySelector('img') as HTMLImageElement;
    expect(img.getAttribute('src')).toBe('/images/placeholder_generic.svg');
  });

  it('renders the real image when one is supplied', () => {
    const fixture = create();
    fixture.componentRef.setInput('src', '/images/equip_centrifuge.jpg');
    fixture.componentRef.setInput('fallback', '/images/placeholder_equipment.svg');
    fixture.detectChanges();

    const img = fixture.nativeElement.querySelector('img') as HTMLImageElement;
    expect(img.getAttribute('src')).toBe('/images/equip_centrifuge.jpg');
  });

  it('swaps to the type placeholder when the image fails to load', () => {
    const fixture = create();
    fixture.componentRef.setInput('src', '/images/missing.jpg');
    fixture.componentRef.setInput('fallback', '/images/placeholder_training.svg');
    fixture.detectChanges();

    const img = fixture.nativeElement.querySelector('img') as HTMLImageElement;
    img.dispatchEvent(new Event('error'));
    fixture.detectChanges();

    expect(img.getAttribute('src')).toBe('/images/placeholder_training.svg');
  });

  it('retries a new url after a previous failure', () => {
    const fixture = create();
    fixture.componentRef.setInput('src', '/images/missing.jpg');
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('img') as HTMLImageElement).dispatchEvent(new Event('error'));
    fixture.detectChanges();

    fixture.componentRef.setInput('src', '/images/equip_microscope.jpg');
    fixture.detectChanges();

    const img = fixture.nativeElement.querySelector('img') as HTMLImageElement;
    expect(img.getAttribute('src')).toBe('/images/equip_microscope.jpg');
  });

  it('offers the generated WebP variants for a demo photo', () => {
    const fixture = create();
    fixture.componentRef.setInput('src', '/images/equip_centrifuge.jpg');
    fixture.detectChanges();

    const source = fixture.nativeElement.querySelector('source') as HTMLSourceElement;
    expect(source.getAttribute('type')).toBe('image/webp');
    expect(source.getAttribute('srcset')).toContain('/images/equip_centrifuge-480.webp 480w');
    expect(source.getAttribute('srcset')).toContain('/images/equip_centrifuge-960.webp 960w');

    const img = fixture.nativeElement.querySelector('img') as HTMLImageElement;
    expect(img.getAttribute('src')).toBe('/images/equip_centrifuge.jpg');
    expect(img.getAttribute('srcset')).toContain('/images/equip_centrifuge-960.jpg 960w');
  });

  it('offers no variants for a placeholder', () => {
    const fixture = create();
    fixture.componentRef.setInput('src', null);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('source')).toBeNull();
  });
});
