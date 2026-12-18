import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { tap } from 'rxjs';
import { resourceError } from '../../core/api/resource-error';
import { ImportFlow, ImportSource } from '../../shared/import';
import { countProducts } from '../../shared/text/counts';
import { Button, Crumb, Note, PageHeader, Skeleton, State } from '../../shared/ui';
import { WarehousesService } from './warehouses.service';

/**
 * A warehouse's opening stock from Excel (D125): product code, quantity and unit cost. Only for
 * products that never moved in it; the valid rows make one journal entry, shown at the end.
 */
@Component({
  selector: 'sr-opening-stock-page',
  imports: [Button, ImportFlow, Note, PageHeader, RouterLink, Skeleton, State],
  template: `
    <sr-page-header [crumbs]="crumbs()" [heading]="title()" i18n-sub="@@openingStock.sub" sub="الملف فيه كود المنتج والكمية وتكلفة الوحدة." />
    @if (error(); as failure) {
      <sr-state kind="error" i18n-heading="@@warehouses.loadFailed" heading="مقدرناش نجيب المخازن" [error]="failure" (retry)="reload()" />
    } @else if (loading()) {
      <sr-skeleton height="220px" />
    } @else if (warehouse(); as open) {
      @if (open.status === 'Active') {
        <sr-note i18n="@@openingStock.note">المنتج لازم يكون متضاف وشغال، ومعليهوش أي حركة في المخزن ده. الرصيد الافتتاحي مبيتمسحش بعد ما يتضاف، فراجع الكميات والتكلفة الأول.</sr-note>
        <sr-import-flow [source]="source" [count]="countProducts" [doneNote]="doneNote()" (finished)="back()" />
      } @else {
        <sr-state kind="empty" [heading]="open.status === 'Counting' ? counting : inactive">
          <a srButton routerLink="/stores/warehouses" i18n="@@openingStock.back">كل المخازن</a>
        </sr-state>
      }
    } @else {
      <sr-state kind="notFound" i18n-heading="@@openingStock.notFound" heading="المخزن ده مش موجود">
        <a srButton routerLink="/stores/warehouses" i18n="@@openingStock.back">كل المخازن</a>
      </sr-state>
    }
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
export class OpeningStockPage {
  private readonly service = inject(WarehousesService);
  private readonly router = inject(Router);

  /** The route's `:id`. */
  readonly id = input.required<string>();
  private readonly warehouseId = computed(() => Number(this.id()));

  private readonly loaded = rxResource({ stream: () => this.service.lookup() });
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly loading = computed(() => !this.loaded.hasValue());
  protected readonly warehouse = computed(() =>
    this.loaded.hasValue() ? (this.loaded.value().find((item) => item.id === this.warehouseId()) ?? null) : null,
  );

  private readonly name = $localize`:@@route.openingStock:رصيد افتتاحي`;
  protected readonly title = computed(() => {
    const name = this.warehouse()?.name;
    return name ? $localize`:@@openingStock.title:رصيد افتتاحي لـ «${name}:name:»` : this.name;
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.stores:المخازن` },
    { label: $localize`:@@nav.stores.warehouses:المخازن`, link: '/stores/warehouses' },
    { label: this.name },
  ]);
  protected readonly counting = $localize`:@@openingStock.counting:المخزن عليه جرد شغال، فمفيش رصيد يتضاف لحد ما يخلص`;
  protected readonly inactive = $localize`:@@openingStock.inactive:المخزن موقوف. شغّله الأول من شاشة المخازن`;

  protected readonly countProducts = countProducts;
  protected readonly doneNote = signal('');
  protected readonly source: ImportSource = {
    template: () => this.service.openingTemplate(this.warehouseId()),
    preview: (file) => this.service.openingPreview(this.warehouseId(), file),
    import: (file) =>
      this.service.openingImport(this.warehouseId(), file).pipe(
        tap(({ journalEntryNumber }) =>
          this.doneNote.set(
            journalEntryNumber
              ? $localize`:@@openingStock.entry:القيد ${journalEntryNumber}:number: اتسجل: مدين المخزون ودائن أرصدة افتتاحية.`
              : $localize`:@@openingStock.noEntry:كل التكاليف صفر، فمفيش قيد اتسجل.`,
          ),
        ),
      ),
    errors: (file) => this.service.openingErrors(this.warehouseId(), file),
  };

  protected reload(): void {
    this.loaded.reload();
  }

  protected back(): void {
    void this.router.navigate(['/stores/warehouses']);
  }
}
