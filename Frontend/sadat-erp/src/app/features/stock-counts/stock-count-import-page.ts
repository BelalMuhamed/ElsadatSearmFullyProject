import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { resourceError } from '../../core/api/resource-error';
import { ImportFlow, ImportSource } from '../../shared/import';
import { countItems } from '../../shared/text/counts';
import { Button, Crumb, Note, PageHeader, Skeleton, State } from '../../shared/ui';
import { StockCountsService } from './stock-counts.service';

/** What was counted, from Excel: the review says what each row changes on the sheet. */
@Component({
  selector: 'sr-stock-count-import-page',
  imports: [Button, ImportFlow, Note, PageHeader, RouterLink, Skeleton, State],
  template: `
    <sr-page-header [crumbs]="crumbs()" [heading]="name" i18n-sub="@@stockCount.importSub" sub="الملف فيه كود المنتج، والفعلي، وملاحظة لو فيه." />
    @if (error(); as failure) {
      <sr-state kind="error" i18n-heading="@@stockCount.openFailed" heading="مقدرناش نفتح الجرد" [error]="failure" [retryable]="failure.status !== 404" (retry)="loaded.reload()">
        <a srButton routerLink="/stores/count" i18n="@@stockCount.all">كل الجرد</a>
      </sr-state>
    } @else if (count(); as open) {
      @if (open.canCount) {
        <sr-note i18n="@@stockCount.importNote">الفعلي اللي في الملف بيتكتب مكان اللي متعدّ قبل كده. منتج مش في الجرد بيتضاف، والملاحظة الفاضية بتسيب القديمة.</sr-note>
        <sr-import-flow [source]="source" [count]="countItems" (finished)="back()" />
      } @else {
        <sr-state kind="empty" i18n-heading="@@stockCount.importClosed" heading="الجرد ده مقفول، أو مش انت اللي بتعدّه">
          <a srButton [routerLink]="['/stores/count', open.id]" i18n="@@stockCount.back">ارجع للجرد</a>
        </sr-state>
      }
    } @else {
      <sr-skeleton height="220px" />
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
export class StockCountImportPage {
  private readonly service = inject(StockCountsService);
  private readonly router = inject(Router);

  /** The route's `:id`. */
  readonly id = input.required<string>();
  private readonly countId = computed(() => Number(this.id()));

  protected readonly loaded = rxResource({ params: () => this.countId(), stream: ({ params }) => this.service.get(params) });
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly count = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));

  protected readonly name = $localize`:@@stockCount.import:استيراد العدّ من Excel`;
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.stores:المخازن` },
    { label: $localize`:@@nav.stores.count:الجرد`, link: '/stores/count' },
    { label: this.count()?.number ?? $localize`:@@route.stockCount:جرد`, link: `/stores/count/${this.id()}` },
    { label: this.name },
  ]);

  protected readonly countItems = countItems;
  protected readonly source: ImportSource = {
    template: () => this.service.template(this.countId()),
    preview: (file) => this.service.preview(this.countId(), file),
    import: (file) => this.service.import(this.countId(), file),
    errors: (file) => this.service.errors(this.countId(), file),
  };

  protected back(): void {
    void this.router.navigate(['/stores/count', this.countId()]);
  }
}
