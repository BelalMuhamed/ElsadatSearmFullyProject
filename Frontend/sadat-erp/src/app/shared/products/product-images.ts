import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';

/** Images kept in memory; past it the oldest is let go and read again if it is needed. */
const MAX_KEPT = 300;

/**
 * The products' images (D138). Reading one needs the access token, so `<img src>` can't ask for it:
 * it is downloaded once, kept, and shown from memory in every list.
 */
@Injectable({ providedIn: 'root' })
export class ProductImages {
  private readonly api = inject(ApiClient);
  private readonly kept = new Map<number, Promise<string | null>>();
  private readonly changes = signal(0);

  /** Moves when an image was replaced or removed, so the ones on screen are read again. */
  readonly version = this.changes.asReadonly();

  /** The image's address in memory; null when there is none or it didn't come. */
  url(productId: number): Promise<string | null> {
    const kept = this.kept.get(productId);
    if (kept) {
      return kept;
    }
    const url = firstValueFrom(this.api.download(`products/${productId}/image`)).then(
      (file) => URL.createObjectURL(file.blob),
      () => {
        this.kept.delete(productId); // asked again next time
        return null;
      },
    );
    this.kept.set(productId, url);
    const [oldest] = this.kept.keys();
    if (this.kept.size > MAX_KEPT && oldest !== undefined) {
      this.drop(oldest);
    }
    return url;
  }

  /** The product's image changed on the server. */
  changed(productId: number): void {
    this.drop(productId);
    this.changes.update((version) => version + 1);
  }

  private drop(productId: number): void {
    const url = this.kept.get(productId);
    this.kept.delete(productId);
    void url?.then((address) => address && URL.revokeObjectURL(address));
  }
}
