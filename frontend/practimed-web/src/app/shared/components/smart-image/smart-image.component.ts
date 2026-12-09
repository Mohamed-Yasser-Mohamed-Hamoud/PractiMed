import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';

/**
 * Renders an image and degrades honestly: when the record has no image, or the URL fails to load,
 * it shows a neutral "illustrative image" placeholder for that content type instead of borrowing
 * a photo of an unrelated device.
 */
@Component({
  selector: 'app-smart-image',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<img
    [src]="resolvedSrc()"
    [alt]="alt()"
    [class.is-placeholder]="isPlaceholder()"
    [attr.loading]="loading()"
    decoding="async"
    (error)="onError()"
  />`,
  styles: [
    `
      :host {
        display: block;
        width: 100%;
        height: 100%;
        overflow: hidden;
      }

      img {
        display: block;
        width: 100%;
        height: 100%;
        object-fit: cover;
      }

      /* The placeholder is drawn whole, never cropped: it keeps the card's shape with a calm
         neutral surface and the icon fully inside, whatever aspect ratio the container has. */
      img.is-placeholder {
        object-fit: contain;
        background: #f1f4f8;
        padding: 6%;
        box-sizing: border-box;
      }
    `
  ]
})
export class SmartImageComponent {
  readonly src = input<string | null | undefined>(null);
  readonly fallback = input('/images/placeholder_generic.svg');
  readonly alt = input('');
  readonly loading = input<'lazy' | 'eager'>('lazy');

  private readonly failedSrc = signal<string | null>(null);

  readonly isPlaceholder = computed(() => this.resolvedSrc() === this.fallback());

  readonly resolvedSrc = computed(() => {
    const value = this.src();
    if (!value) {
      return this.fallback();
    }

    return this.failedSrc() === value ? this.fallback() : value;
  });

  onError(): void {
    const value = this.src();
    if (value) {
      this.failedSrc.set(value);
    }
  }
}
