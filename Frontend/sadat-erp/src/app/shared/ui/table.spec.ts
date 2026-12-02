import { ChangeDetectionStrategy, Component, LOCALE_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ApiError } from '../../core/api/api.models';
import { CellDef, RowKey, Table, TableColumn, TableNote } from '.';

interface Invoice {
  readonly id: number;
  readonly number: string;
  readonly customer: string;
  readonly net: number;
  readonly points: number;
  readonly date: string;
}

const invoices: readonly Invoice[] = [
  { id: 1038, number: 'INV-1038', customer: 'مؤسسة النور', net: 42300, points: 420, date: '2026-10-14T08:00:00Z' },
  { id: 1040, number: 'INV-1040', customer: 'شركة الدلتا', net: 121859.5, points: 1164, date: '2026-10-18T08:00:00Z' },
];

@Component({
  imports: [Table, CellDef, TableNote],
  template: `
    <sr-table
      caption="فواتير البيع"
      [columns]="columns"
      [rows]="rows()"
      [loading]="loading()"
      [error]="error()"
      emptyHeading="مفيش فواتير بالفلاتر دي"
      [total]="total()"
      [page]="page()"
      [selectable]="selectable()"
      [(selection)]="selection"
      [totals]="totals()"
      (retry)="retries = retries + 1"
      (pageChange)="page.set($event)"
    >
      <ng-template srCell="customer" [srCellOf]="rows()" let-row>
        <b class="name">{{ row.customer }}</b>
      </ng-template>
      <span srTableNote>الصافي بالجنيه</span>
    </sr-table>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class TableHost {
  readonly columns: readonly TableColumn<Invoice>[] = [
    { key: 'number', header: 'الرقم', kind: 'code' },
    { key: 'customer', header: 'العميل' },
    { key: 'date', header: 'التاريخ', kind: 'date', dateStyle: 'short' },
    { key: 'net', header: 'الصافي', kind: 'money' },
    { key: 'points', header: 'النقاط', kind: 'number' },
    { key: 'actions', header: 'إجراءات', hideHeader: true, exportable: false },
  ];
  readonly rows = signal<readonly Invoice[]>(invoices);
  readonly loading = signal(false);
  readonly error = signal<ApiError | null>(null);
  readonly total = signal<number | null>(142);
  readonly page = signal(1);
  readonly selectable = signal(false);
  readonly selection = signal<readonly RowKey[]>([]);
  readonly totals = signal<Record<string, unknown> | null>(null);
  retries = 0;
}

async function render(setup: (host: TableHost) => void = () => undefined) {
  TestBed.configureTestingModule({ providers: [{ provide: LOCALE_ID, useValue: 'ar' }] });
  localStorage.clear();
  const fixture = TestBed.createComponent(TableHost);
  setup(fixture.componentInstance);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  const stable = () => fixture.whenStable();
  return { host: fixture.componentInstance, el, stable };
}

const cells = (el: HTMLElement, row: number) =>
  Array.from(el.querySelectorAll(`tbody tr:nth-child(${row}) td`)).map((td) => td.textContent!.trim());

describe('Table (rule 8, D57)', () => {
  it('formats each column by its kind and draws the screen cells', async () => {
    const { el } = await render();
    const headers = Array.from(el.querySelectorAll('th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['الرقم', 'العميل', 'التاريخ', 'الصافي', 'النقاط', 'إجراءات']);
    expect(el.querySelector('th:last-child .sr-only')).not.toBeNull();

    expect(cells(el, 2)).toEqual(['INV-1040', 'شركة الدلتا', '١٨ أكتوبر', '١٢١٬٨٥٩٫٥٠', '١٬١٦٤', '']);
    expect(el.querySelector('tbody tr:first-child td:first-child bdi.mono')).not.toBeNull();
    expect(el.querySelector('tbody tr:first-child b.name')!.textContent).toBe('مؤسسة النور');
    expect(el.querySelector('tbody tr:first-child td:nth-child(4)')!.classList).toContain('num');
    expect(el.querySelector('caption')!.textContent).toBe('فواتير البيع');
  });

  it('footer: the note and «١–٢٥ من ١٤٢»; next page asks for page 2', async () => {
    const { el, host, stable } = await render();
    const footer = el.querySelector('.sr-tfoot')!;
    expect(footer.textContent).toContain('الصافي بالجنيه');
    expect(footer.querySelector('.count')!.textContent!.trim()).toBe('١–٢٥ من ١٤٢');

    const [previous, next] = Array.from(footer.querySelectorAll<HTMLButtonElement>('.nav button'));
    expect(previous.disabled).toBe(true);
    next.click();
    await stable();
    expect(host.page()).toBe(2);
    expect(footer.querySelector('.count')!.textContent!.trim()).toBe('٢٦–٥٠ من ١٤٢');
  });

  it('no total: no pager (all rows are shown)', async () => {
    const { el } = await render((h) => h.total.set(null));
    expect(el.querySelector('sr-pager')).toBeNull();
    expect(el.querySelector('.sr-tfoot')!.textContent).toContain('الصافي بالجنيه');
  });

  it('first load: grey rows and «بيحمّل…»; a reload keeps the rows dimmed', async () => {
    const { el, host, stable } = await render((h) => {
      h.rows.set([]);
      h.loading.set(true);
    });
    expect(el.querySelectorAll('tr.skel')).toHaveLength(5);
    expect(el.querySelector('[role=status]')!.textContent).toBe('بيحمّل…');
    expect(el.querySelector('.sr-tbl-wrap')!.getAttribute('aria-busy')).toBe('true');

    host.rows.set(invoices);
    await stable();
    expect(el.querySelectorAll('tr.skel')).toHaveLength(0);
    expect(el.querySelector('table')!.classList).toContain('busy');
  });

  it('empty: the screen words; error: sr-state with «حاول تاني»', async () => {
    const { el, host, stable } = await render((h) => h.rows.set([]));
    expect(el.querySelector('sr-state.empty [role=heading]')!.textContent!.trim()).toBe('مفيش فواتير بالفلاتر دي');

    host.error.set(new ApiError(503, 'Common.ServiceUnavailable', 'السيرفر مش متاح'));
    await stable();
    const state = el.querySelector('sr-state.error')!;
    state.querySelector<HTMLButtonElement>('button')!.click();
    expect(host.retries).toBe(1);
  });

  it('selection: rows and the whole page; keys stay when the page changes', async () => {
    const { el, host, stable } = await render((h) => {
      h.selectable.set(true);
      h.selection.set([7]); // picked on another page
    });
    const all = el.querySelector<HTMLInputElement>('thead .sr-check')!;
    const first = el.querySelector<HTMLInputElement>('tbody tr:first-child .sr-check')!;
    expect(first.getAttribute('aria-label')).toBe('حدد الصف 1038');

    first.click();
    await stable();
    expect(host.selection()).toEqual([7, 1038]);
    expect(all.indeterminate).toBe(true);
    expect(el.querySelector('tbody tr:first-child')!.classList).toContain('sel');

    all.click();
    await stable();
    expect(host.selection()).toEqual([7, 1038, 1040]);
    expect(all.checked).toBe(true);

    all.click();
    await stable();
    expect(host.selection()).toEqual([7]);
  });

  it('totals: formatted like the column, the label in the first column', async () => {
    const { el } = await render((h) => h.totals.set({ net: 164159.5, points: 1584 }));
    const foot = Array.from(el.querySelectorAll('tfoot td')).map((td) => td.textContent!.trim());
    expect(foot).toEqual(['الإجمالي', '', '', '١٦٤٬١٥٩٫٥٠', '١٬٥٨٤', '']);
  });
});
