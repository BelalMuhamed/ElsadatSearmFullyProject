import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ImportFlow, ImportSource } from '../../shared/import';
import { countProducts } from '../../shared/text/counts';
import { Crumb, Note, PageHeader } from '../../shared/ui';
import { ProductsService } from './products.service';

/**
 * «استيراد ▾ ← ارفع ملف منتجات» on screen 31: adds products from Excel, never changes one that is
 * there, and never creates a category (an unknown or stopped one is a row error, D131).
 */
@Component({
  selector: 'sr-products-import-page',
  imports: [ImportFlow, Note, PageHeader],
  template: `
    <sr-page-header [crumbs]="crumbs" [heading]="title" i18n-sub="@@productsImport.sub" sub="المنتجات بتتضاف تحت تصنيفات موجودة. اكتب التصنيف بالعربي أو بالإنجليزي." />
    <sr-note i18n="@@productsImport.note">تصنيف مش موجود أو موقوف يبقى الصف غلط: ضيفه من تاب «التصنيفات» الأول. ومنتج كوده أو اسمه موجود قبل كده ميتضافش تاني.</sr-note>
    <sr-import-flow [source]="source" [count]="countProducts" (finished)="back()" />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductsImportPage {
  private readonly products = inject(ProductsService);
  private readonly router = inject(Router);

  protected readonly title = $localize`:@@productsImport.title:استيراد منتجات من Excel`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.stores:المخازن` },
    { label: $localize`:@@nav.stores.products:المنتجات`, link: '/stores/products' },
    { label: $localize`:@@regionsImport.crumb:استيراد` },
  ];
  protected readonly countProducts = countProducts;
  protected readonly source: ImportSource = {
    template: () => this.products.importTemplate(),
    preview: (file) => this.products.importPreview(file),
    import: (file) => this.products.importFile(file),
    errors: (file) => this.products.importErrors(file),
  };

  protected back(): void {
    void this.router.navigate(['/stores/products']);
  }
}
