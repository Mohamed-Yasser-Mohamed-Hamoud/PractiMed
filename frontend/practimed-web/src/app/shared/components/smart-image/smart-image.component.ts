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
  template: `
    <picture>
      @if (webpSrcset()) {
        <source type="image/webp" [attr.srcset]="webpSrcset()" [attr.sizes]="sizes()" />
      }
      <img
        [src]="resolvedSrc()"
        [attr.srcset]="fallbackSrcset()"
        [attr.sizes]="fallbackSrcset() ? sizes() : null"
        [alt]="alt()"
        [class.is-placeholder]="isPlaceholder()"
        [attr.loading]="loading()"
        decoding="async"
        (error)="onError()"
      />
    </picture>
  `,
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

  /** How wide the image is laid out, so the browser can pick the smallest variant that still looks sharp. */
  readonly sizes = input('(max-width: 700px) 92vw, (max-width: 1100px) 45vw, 400px');

  private readonly failedSrc = signal<string | null>(null);

  readonly isPlaceholder = computed(() => this.resolvedSrc() === this.fallback());

  readonly resolvedSrc = computed(() => {
    const value = this.src();
    if (!value) {
      return this.fallback();
    }

    return this.failedSrc() === value ? this.fallback() : value;
  });

  /** Widths generated next to each demo photo, as -480.webp / -960.webp and the matching JPEGs. */
  private static readonly variantWidths = [480, 960];

  private variantSrcset(extension: 'webp' | 'jpg'): string | null {
    const value = this.resolvedSrc();
    if (!value.startsWith('/images/') || !value.endsWith('.jpg')) {
      return null;
    }

    const base = value.slice(0, -'.jpg'.length);
    return SmartImageComponent.variantWidths
      .map((width) => `${base}-${width}.${extension} ${width}w`)
      .join(', ');
  }

  readonly webpSrcset = computed(() => (this.isPlaceholder() ? null : this.variantSrcset('webp')));
  readonly fallbackSrcset = computed(() => (this.isPlaceholder() ? null : this.variantSrcset('jpg')));

  onError(): void {
    const value = this.src();
    if (value) {
      this.failedSrc.set(value);
    }
  }
}
