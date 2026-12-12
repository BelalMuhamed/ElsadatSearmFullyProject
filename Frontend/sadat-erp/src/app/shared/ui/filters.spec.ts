import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FilterBar, FilterDates, FilterOption, FilterSelect, FilterToggle, Search } from '.';

@Component({
  imports: [FilterBar, Search, FilterSelect, FilterToggle],
  template: `
    <sr-filter-bar label="فلاتر فواتير البيع">
      <sr-search label="رقم الفاتورة أو العميل" [value]="search()" (searched)="searches.push($event)" />
      <sr-filter-select label="الحالة" [options]="statuses" [(value)]="status" />
      <sr-filter-toggle label="علينا ليهم بس" [(on)]="owed" />
    </sr-filter-bar>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class FiltersHost {
  readonly search = signal('');
  readonly statuses: readonly FilterOption[] = [
    { value: 'draft', label: 'مسودة' },
    { value: 'confirmed', label: 'مؤكدة' },
  ];
  readonly status = signal<string | null>(null);
  readonly owed = signal(false);
  readonly searches: string[] = [];
}

async function render() {
  const fixture = TestBed.createComponent(FiltersHost);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  return { fixture, host: fixture.componentInstance, el, stable: () => fixture.whenStable() };
}

describe('Filters (rule 8)', () => {
  afterEach(() => vi.useRealTimers());

  it('the bar is the list search area', async () => {
    const { el } = await render();
    const bar = el.querySelector('sr-filter-bar')!;
    expect(bar.getAttribute('role')).toBe('search');
    expect(bar.getAttribute('aria-label')).toBe('فلاتر فواتير البيع');
  });

  it('search waits until typing stops, Enter searches at once, same text is not sent twice', async () => {
    const { el, host } = await render();
    vi.useFakeTimers();
    const input = el.querySelector<HTMLInputElement>('sr-search input')!;
    expect(input.placeholder).toBe('رقم الفاتورة أو العميل');

    input.value = 'INV';
    input.dispatchEvent(new Event('input'));
    input.value = 'INV-10 ';
    input.dispatchEvent(new Event('input'));
    vi.advanceTimersByTime(299);
    expect(host.searches).toEqual([]);
    vi.advanceTimersByTime(1);
    expect(host.searches).toEqual(['INV-10']);

    input.value = 'الدلتا';
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(host.searches).toEqual(['INV-10', 'الدلتا']);

    input.value = '';
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(host.searches).toEqual(['INV-10', 'الدلتا']); // '' equals the current value
  });

  it('select: «الحالة: الكل», picking a value marks it on; «الكل» clears it', async () => {
    const { el, host, stable } = await render();
    const trigger = el.querySelector<HTMLButtonElement>('sr-filter-select button')!;
    expect(trigger.textContent!.replace(/\s+/g, ' ').trim()).toBe('الحالة: الكل');

    trigger.click();
    await stable();
    const items = Array.from(document.querySelectorAll<HTMLButtonElement>('.sr-menu button'));
    expect(items.map((b) => b.textContent!.trim())).toEqual(['الكل', 'مسودة', 'مؤكدة']);
    expect(items[0].getAttribute('aria-checked')).toBe('true');

    items[2].click();
    await stable();
    expect(host.status()).toBe('confirmed');
    expect(trigger.textContent!.replace(/\s+/g, ' ').trim()).toBe('الحالة: مؤكدة');
    expect(trigger.classList).toContain('on');

    trigger.click();
    await stable();
    document.querySelectorAll<HTMLButtonElement>('.sr-menu button')[0].click();
    await stable();
    expect(host.status()).toBeNull();
    expect(trigger.classList).not.toContain('on');
  });

  it('toggle: a pressed button with ✕ while on', async () => {
    const { el, host, stable } = await render();
    const button = el.querySelector<HTMLButtonElement>('sr-filter-toggle button')!;
    expect(button.getAttribute('aria-pressed')).toBe('false');
    button.click();
    await stable();
    expect(host.owed()).toBe(true);
    expect(button.getAttribute('aria-pressed')).toBe('true');
    expect(button.querySelector('svg')).not.toBeNull();
  });
});

@Component({
  imports: [FilterDates],
  template: `<sr-filter-dates label="إمتى" maxDate="2026-12-12" [(from)]="from" [(to)]="to" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class DatesHost {
  readonly from = signal<string | null>('2026-12-06');
  readonly to = signal<string | null>(null);
}

describe('FilterDates (D105)', () => {
  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.remove()));

  async function renderDates() {
    const fixture = TestBed.createComponent(DatesHost);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const boxes = () => [...el.querySelectorAll<HTMLButtonElement>('sr-date .trigger')];
    const day = (iso: string) => document.querySelector<HTMLButtonElement>(`.calendar [data-day="${iso}"]`)!;
    return { fixture, host: fixture.componentInstance, el, boxes, day, stable: () => fixture.whenStable() };
  }

  it('shows «من» and «لحد» as a named group; an empty side reads «أي يوم»', async () => {
    const { el, boxes } = await renderDates();
    const group = el.querySelector('sr-filter-dates')!;
    expect(group.getAttribute('role')).toBe('group');
    expect(group.getAttribute('aria-label')).toBe('إمتى');
    expect(boxes().map((b) => b.getAttribute('aria-label'))).toEqual(['إمتى: من', 'إمتى: لحد']);
    expect(boxes()[0].textContent).toContain('٦ ديسمبر ٢٠٢٦');
    expect(boxes()[1].textContent!.trim()).toBe('أي يوم');
    expect(boxes()[0].classList).toContain('compact');
  });

  it('«لحد» starts at «من»: earlier days are locked, a later one is picked', async () => {
    const { host, boxes, day, stable } = await renderDates();
    boxes()[1].click();
    await stable();
    expect(day('2026-12-05').disabled).toBe(true);
    day('2026-12-09').click();
    await stable();
    expect(host.to()).toBe('2026-12-09');
  });

  it('«✕» empties a side', async () => {
    const { host, el, stable } = await renderDates();
    el.querySelector<HTMLButtonElement>('sr-date .clear')!.click();
    await stable();
    expect(host.from()).toBeNull();
  });
});
