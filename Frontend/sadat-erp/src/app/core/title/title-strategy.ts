import { Injectable, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';

/** The product name at the end of every tab title. */
export const productName = 'Sadat Searm';

/** Tab titles like the mockups: «فواتير البيع — Sadat Searm» (FE-S2). */
@Injectable()
export class SrTitleStrategy extends TitleStrategy {
  private readonly title = inject(Title);

  override updateTitle(snapshot: RouterStateSnapshot): void {
    const page = this.buildTitle(snapshot);
    this.title.setTitle(page ? `${page} — ${productName}` : productName);
  }
}
