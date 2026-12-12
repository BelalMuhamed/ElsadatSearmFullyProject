import { Direction, Directionality } from '@angular/cdk/bidi';
import { ChangeDetectionStrategy, Component, LOCALE_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormField, form, required } from '@angular/forms/signals';
import { Field } from '../field/field';
import { DateInput } from './date-input';
import { addDays, addMonths, daysBetween, formatDay, formatDayRange, monthWeeks, parseDay, today, weekdayIndex } from './days';

const latin = 'en-GB-u-nu-latn';

describe('days', () => {
  it('reads yyyy-MM-dd days and refuses impossible ones', () => {
    expect(parseDay('2026-03-20')?.toISOString()).toBe('2026-03-20T00:00:00.000Z');
    expect(parseDay('2026-02-30')).toBeNull();
    expect(parseDay('20/03/2026')).toBeNull();
    expect(parseDay(null)).toBeNull();
  });

  it('moves by days and months, keeping the month end', () => {
    expect(addDays('2026-12-31', 1)).toBe('2027-01-01');
    expect(addMonths('2026-03-31', 1)).toBe('2026-04-30');
    expect(addMonths('2026-01-15', -1)).toBe('2025-12-15');
    expect(daysBetween('2026-03-20', '2026-03-22')).toBe(3);
  });

  it('lays a month out in weeks from Saturday', () => {
    // 1 March 2026 is a Sunday: one empty cell (Saturday) before it.
    const weeks = monthWeeks(2026, 2);
    expect(weeks[0]).toEqual([null, '2026-03-01', '2026-03-02', '2026-03-03', '2026-03-04', '2026-03-05', '2026-03-06']);
    expect(weeks.at(-1)).toEqual(['2026-03-28', '2026-03-29', '2026-03-30', '2026-03-31', null, null, null]);
    expect(weekdayIndex('2026-03-07')).toBe(0); // Saturday
    expect(weekdayIndex('2026-03-13')).toBe(6); // Friday
  });

  it('takes today in Cairo, not in the browser zone', () => {
    expect(today(new Date('2026-03-19T23:30:00Z'))).toBe('2026-03-20');
  });

  it('writes a day and a run of days in words, with the years only when they differ', () => {
    expect(formatDay(latin, '2026-03-20')).toBe('20 March 2026');
    expect(formatDayRange(latin, '2026-10-06', '2026-10-06')).toBe('6 October');
    expect(formatDayRange(latin, '2026-03-20', '2026-03-22')).toMatch(/^20\s?–\s?22 March$/);
    expect(formatDayRange(latin, '2026-12-31', '2027-01-02')).toMatch(/2026.*2027/);
    expect(formatDay('ar-EG-u-nu-arab', '2026-03-20')).toBe('٢٠ مارس ٢٠٢٦');
  });
});

@Component({
  imports: [DateInput, Field, FormField],
  template: `
    <sr-field id="from" label="من" required [error]="error()">
      <sr-date [formField]="days.from" />
    </sr-field>
    <sr-field id="to" label="لحد">
      <sr-date minDate="2026-03-10" maxDate="2026-03-25" [(value)]="to" />
    </sr-field>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class DateHost {
  readonly model = signal<{ from: string | null }>({ from: '2026-03-20' });
  readonly days = form(this.model, (path) => required(path.from));
  readonly to = signal<string | null>(null);
  readonly error = signal('');
}

describe('DateInput (sr-date, D104)', () => {
  function setUp(direction: Direction = 'rtl') {
    TestBed.configureTestingModule({
      providers: [
        { provide: LOCALE_ID, useValue: 'ar' },
        { provide: Directionality, useValue: { value: direction, change: { subscribe: () => ({}) }, valueSignal: signal(direction) } },
      ],
    });
  }

  async function render() {
    const fixture = TestBed.createComponent(DateHost);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const trigger = (id: string) => el.querySelector<HTMLButtonElement>(`#${id} .trigger`)!;
    const calendar = () => document.querySelector<HTMLElement>('.calendar');
    const day = (iso: string) => calendar()!.querySelector<HTMLButtonElement>(`[data-day="${iso}"]`)!;
    return { fixture, el, trigger, calendar, day };
  }

  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.remove()));

  it('shows the day in words, linked to its label', async () => {
    setUp();
    const { el, trigger } = await render();
    expect(trigger('from').textContent).toContain('مارس');
    expect(el.querySelector<HTMLLabelElement>('#from label')!.htmlFor).toBe(trigger('from').id);
    expect(trigger('from').getAttribute('aria-required')).toBe('true');
    expect(trigger('to').textContent).toContain('اختار يوم');
  });

  it('opens on the chosen day, from Saturday, and focuses it', async () => {
    setUp();
    const { fixture, trigger, calendar, day } = await render();
    trigger('from').click();
    await fixture.whenStable();
    expect(trigger('from').getAttribute('aria-expanded')).toBe('true');
    expect(calendar()!.querySelectorAll('th').length).toBe(7);
    expect(day('2026-03-20').classList).toContain('picked');
    expect(day('2026-03-20').tabIndex).toBe(0);
    expect(document.activeElement).toBe(day('2026-03-20'));
  });

  it('moves with the arrows (left = next day in Arabic) and picks with a click', async () => {
    setUp();
    const { fixture, trigger, calendar, day } = await render();
    trigger('from').click();
    await fixture.whenStable();
    const grid = calendar()!.querySelector('table')!;
    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }));
    await fixture.whenStable();
    expect(document.activeElement).toBe(day('2026-03-21'));
    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'PageDown', bubbles: true }));
    await fixture.whenStable();
    expect(document.activeElement).toBe(day('2026-04-21'));
    day('2026-04-21').click();
    await fixture.whenStable();
    expect(fixture.componentInstance.model().from).toBe('2026-04-21');
    expect(calendar()).toBeNull();
    expect(document.activeElement).toBe(trigger('from'));
  });

  it('locks the days outside min and max, and keeps the cursor inside them', async () => {
    setUp('ltr');
    const { fixture, trigger, calendar, day } = await render();
    trigger('to').click();
    await fixture.whenStable();
    expect(day('2026-03-09').disabled).toBe(true);
    expect(day('2026-03-10').disabled).toBe(false);
    calendar()!.querySelector('table')!.dispatchEvent(new KeyboardEvent('keydown', { key: 'PageDown', bubbles: true }));
    await fixture.whenStable();
    expect(document.activeElement).toBe(day('2026-03-25'));
  });

  it('empties an optional box with «✕», never a required one', async () => {
    setUp();
    const { fixture, el, trigger, day } = await render();
    expect(el.querySelector('#from .clear')).toBeNull();
    trigger('to').click();
    await fixture.whenStable();
    day('2026-03-12').click();
    await fixture.whenStable();
    expect(fixture.componentInstance.to()).toBe('2026-03-12');
    el.querySelector<HTMLButtonElement>('#to .clear')!.click();
    await fixture.whenStable();
    expect(fixture.componentInstance.to()).toBeNull();
  });

  it('turns red with the field error', async () => {
    setUp();
    const { fixture, trigger } = await render();
    expect(trigger('from').classList).not.toContain('err');
    fixture.componentInstance.error.set('اختار أول يوم');
    await fixture.whenStable();
    expect(trigger('from').classList).toContain('err');
    expect(trigger('from').getAttribute('aria-invalid')).toBe('true');
  });
});
