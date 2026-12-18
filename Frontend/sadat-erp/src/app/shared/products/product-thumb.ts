import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  booleanAttribute,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { ProductImages } from './product-images';

/**
 * A product's small picture next to its name (`.thumb`). It is read only once it comes into view;
 * without an image it is an empty dashed square. Decorative: the name is always written beside it.
 *
 * ```html
 * <sr-product-thumb [productId]="row.id" [hasImage]="row.hasImage" />
 * ```
 */
@Component({
  selector: 'sr-product-thumb',
  template: `
    @if (url(); as address) {
      <img [src]="address" alt="" />
    }
  `,
  styles: `
    :host {
      display: block;
      flex: none;
      inline-size: 36px;
      block-size: 36px;
      border-radius: 10px;
      border: 1px dashed var(--sr-control-border);
      overflow: hidden;
    }
    :host(.large) {
      inline-size: 84px;
      block-size: 84px;
      border-radius: 20px;
    }
    :host(.filled) {
      border: 0;
    }
    img {
      display: block;
      inline-size: 100%;
      block-size: 100%;
      object-fit: cover;
    }
  `,
  host: { 'aria-hidden': 'true', '[class.large]': 'large()', '[class.filled]': '!!url()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductThumb {
  readonly productId = input.required<number>();
  readonly hasImage = input.required<boolean>();
  /** 84px, for the head of the product file. */
  readonly large = input(false, { transform: booleanAttribute });

  private readonly images = inject(ProductImages);
  private readonly inView = signal(false);
  protected readonly url = signal<string | null>(null);

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const destroyed = inject(DestroyRef);
    afterNextRender(() => {
      if (typeof IntersectionObserver === 'undefined') {
        this.inView.set(true);
        return;
      }
      const observer = new IntersectionObserver((entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          this.inView.set(true);
          observer.disconnect();
        }
      });
      observer.observe(host);
      destroyed.onDestroy(() => observer.disconnect());
    });

    effect((onCleanup) => {
      this.images.version();
      const id = this.productId();
      if (!this.hasImage()) {
        this.url.set(null);
        return;
      }
      if (!this.inView()) {
        return;
      }
      let current = true;
      onCleanup(() => (current = false));
      void this.images.url(id).then((url) => current && this.url.set(url));
    });
  }
}
