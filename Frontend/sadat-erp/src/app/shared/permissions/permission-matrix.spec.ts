import { TestBed } from '@angular/core/testing';
import { PermissionCatalog } from '../../core/permissions/permission-catalog';
import { ModulePick, PermissionMatrix } from './permission-matrix';
import { categoryStates, withAll } from './permission-set';

const permission = (id: number, code: string, flags: { isSensitive?: boolean; isBaseline?: boolean } = {}) => ({
  id,
  code,
  action: code.split('.')[2],
  isSensitive: false,
  isBaseline: false,
  ...flags,
});

const catalog: PermissionCatalog = {
  actions: ['View', 'Delete'],
  modules: [
    {
      code: 'Sales',
      name: 'المبيعات',
      screens: [
        { code: 'Sales.Invoices', name: 'فواتير البيع', permissions: [permission(1, 'Sales.Invoices.View'), permission(2, 'Sales.Invoices.Delete', { isSensitive: true })] },
        { code: 'Sales.Returns', name: 'مرتجعات البيع', permissions: [permission(3, 'Sales.Returns.View')] },
      ],
    },
    { code: 'Stock', name: 'الإدارة', screens: [{ code: 'Stock.Items', name: 'الأصناف', permissions: [permission(5, 'Stock.Items.View')] }] },
    { code: 'Me', name: 'مساحتي', screens: [{ code: 'Me.Home', name: 'الرئيسية', permissions: [permission(9, 'Me.Home.View', { isBaseline: true })] }] },
  ],
};

/** A category's grid (screens 12 and 13); the user's one is covered by the page of screen 11. */
describe('PermissionMatrix of a category', () => {
  const base = new Set([1, 3]);

  function create(draft: ReadonlySet<number>, editable = [1, 2, 3, 5]) {
    const fixture = TestBed.createComponent(PermissionMatrix);
    fixture.componentRef.setInput('kind', 'category');
    fixture.componentRef.setInput('catalog', catalog);
    fixture.componentRef.setInput('states', categoryStates(catalog, base, draft));
    fixture.componentRef.setInput('editable', new Set(editable));
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    return {
      root,
      picks: (): ModulePick[] => {
        const picked: ModulePick[] = [];
        fixture.componentInstance.modulePicked.subscribe((pick) => picked.push(pick));
        root.querySelector<HTMLButtonElement>('.whole')!.click();
        return picked;
      },
      search: (text: string) => {
        fixture.componentRef.setInput('search', text);
        fixture.detectChanges();
        return [...root.querySelectorAll('tbody th')].map((th) => th.textContent?.trim());
      },
      labels: () => [...root.querySelectorAll('.cell')].map((cell) => cell.getAttribute('aria-label')),
      modules: () => [...root.querySelectorAll('.module')].map((module) => module.textContent!.replace(/\s+/g, ' ').trim().slice(2)),
    };
  }

  it('says what stays, what goes in and what comes out, and marks the sensitive ones', () => {
    const { labels, root } = create(new Set([1, 2]));
    expect(labels()).toEqual(['فواتير البيع · عرض: في الفئة', 'فواتير البيع · حذف (حساسة): هتتضاف', 'مرتجعات البيع · عرض: هتتشال']);
    expect(root.querySelectorAll('.sensitive').length).toBe(1);
  });

  it('counts what each module holds', () => {
    expect(create(new Set([1, 2])).modules()).toEqual(['المبيعات · ٢ من ٣ · +١ · −١', 'الإدارة · ٠ من ١', 'مساحتي · ١ من ١ · أساسية، مقفولة']);
  });

  it('picks what is missing of a module, without what I may not give', () => {
    const { picks, root } = create(new Set([1]), [1, 3]);
    expect(root.querySelector('.whole')!.textContent).toContain('حدد المجموعة كلها');
    expect(picks()).toEqual([{ ids: [1, 3], held: true }]);
    expect([...withAll(new Set([1]), [1, 3], true)]).toEqual([1, 3]);
  });

  it('drops a module that is all in', () => {
    const { picks, root } = create(new Set([1, 2, 3]));
    expect(root.querySelector('.whole')!.textContent).toContain('شيل المجموعة كلها');
    expect(picks()).toEqual([{ ids: [1, 2, 3], held: false }]);
  });

  it('has no such button when nothing can be changed', () => {
    expect(create(new Set([1]), []).root.querySelector('.whole')).toBeNull();
  });

  it('finds a screen or a whole module by its name', () => {
    const { search, root } = create(new Set([1]));
    expect(search('مرتجعات')).toEqual(['مرتجعات البيع']);
    expect(search('اداره')).toEqual(['الأصناف']); // a closed module opens for what is found in it
    expect(search('حاجة تانية')).toEqual([]);
    expect(root.textContent).toContain('مفيش شاشة بالاسم ده');
  });
});
