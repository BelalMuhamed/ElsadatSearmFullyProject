import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormField, form, required } from '@angular/forms/signals';
import { Observable, of, throwError } from 'rxjs';
import { Field } from '../field/field';
import { Combobox, ComboboxOption } from './combobox';

const accounts: readonly ComboboxOption[] = [
  { id: 5, code: '5.4', label: 'مصروفات بيع وتوزيع', lockedReason: 'حساب أب' },
  { id: 7, code: '1.1.1.1', label: 'الخزنة الرئيسية' },
  { id: 57, code: '5.4.2', label: 'مصروفات نقل وشحن' },
  { id: 58, code: '5.4.3', label: 'صيانة عربيات' },
];

@Component({
  imports: [Combobox, Field, FormField],
  template: `
    <sr-field id="line" label="الحساب" required [error]="error()">
      <sr-combobox [formField]="entry.account" [search]="search" delay="0" />
    </sr-field>
    <sr-combobox id="filter" ariaLabel="الحساب" [(value)]="filter" [search]="search" delay="0" />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class ComboboxHost {
  readonly model = signal<{ account: ComboboxOption | null }>({ account: null });
  readonly entry = form(this.model, (path) => required(path.account));
  readonly filter = signal<ComboboxOption | null>(accounts[2]);
  readonly error = signal('');
  readonly terms: string[] = [];
  fail = false;
  readonly search = (term: string): Observable<readonly ComboboxOption[]> => {
    this.terms.push(term);
    return this.fail ? throwError(() => new Error('down')) : of(accounts.filter((a) => `${a.code} ${a.label}`.includes(term)));
  };
}

describe('Combobox (sr-combobox, D118)', () => {
  async function render() {
    const fixture = TestBed.createComponent(ComboboxHost);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const box = (id: string) => el.querySelector<HTMLInputElement>(`#${id} input`)!;
    const options = () => Array.from(document.querySelectorAll<HTMLElement>('[role="option"]'));
    const message = () => document.querySelector<HTMLElement>('.msg')?.textContent?.trim() ?? null;
    const key = async (input: HTMLInputElement, name: string) => {
      input.dispatchEvent(new KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true }));
      await fixture.whenStable();
    };
    const type = async (input: HTMLInputElement, text: string) => {
      input.value = text;
      input.dispatchEvent(new Event('input'));
      await fixture.whenStable();
    };
    return { fixture, el, box, options, message, key, type };
  }

  // jsdom has no layout, so no scrolling.
  beforeAll(() => (Element.prototype.scrollIntoView ??= () => undefined));

  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.remove()));

  it('is a combobox linked to its label, showing the picked choice with its code', async () => {
    const { el, box } = await render();
    expect(box('line').getAttribute('role')).toBe('combobox');
    expect(el.querySelector<HTMLLabelElement>('#line label')!.htmlFor).toBe(box('line').id);
    expect(box('line').getAttribute('aria-required')).toBe('true');
    expect(box('filter').value).toBe('5.4.2 مصروفات نقل وشحن');
  });

  it('opens on focus with the first choices, then searches what is typed', async () => {
    const { fixture, box, options, type } = await render();
    box('line').dispatchEvent(new Event('focus'));
    await fixture.whenStable();
    expect(fixture.componentInstance.terms).toEqual(['']);
    expect(options().length).toBe(4);
    expect(box('line').getAttribute('aria-expanded')).toBe('true');
    await type(box('line'), ' صيانة ');
    expect(fixture.componentInstance.terms.at(-1)).toBe('صيانة');
    expect(options().length).toBe(1);
    expect(options()[0].textContent).toContain('صيانة عربيات');
  });

  it('moves with the arrows and picks with Enter', async () => {
    const { fixture, box, options, key } = await render();
    box('line').dispatchEvent(new Event('focus'));
    await fixture.whenStable();
    // The locked parent on top is passed over.
    expect(box('line').getAttribute('aria-activedescendant')).toBe(options()[1].id);
    await key(box('line'), 'ArrowDown');
    await key(box('line'), 'ArrowDown');
    expect(box('line').getAttribute('aria-activedescendant')).toBe(options()[3].id);
    await key(box('line'), 'ArrowDown');
    expect(box('line').getAttribute('aria-activedescendant')).toBe(options()[1].id);
    await key(box('line'), 'ArrowUp');
    await key(box('line'), 'Enter');
    expect(fixture.componentInstance.model().account?.id).toBe(58);
    expect(box('line').value).toBe('5.4.3 صيانة عربيات');
    expect(options().length).toBe(0);
  });

  it('picks with a click and marks the picked one when it opens again', async () => {
    const { fixture, box, options } = await render();
    box('filter').dispatchEvent(new Event('focus'));
    await fixture.whenStable();
    expect(options()[2].getAttribute('aria-selected')).toBe('true');
    options()[1].click();
    await fixture.whenStable();
    expect(fixture.componentInstance.filter()?.id).toBe(7);
  });

  it('puts the picked label back on Esc or when left without picking', async () => {
    const { fixture, box, options, key, type } = await render();
    box('filter').dispatchEvent(new Event('focus'));
    await type(box('filter'), 'خزنة');
    await key(box('filter'), 'Escape');
    expect(options().length).toBe(0);
    expect(box('filter').value).toBe('5.4.2 مصروفات نقل وشحن');
    await type(box('filter'), 'xyz');
    box('filter').dispatchEvent(new FocusEvent('blur'));
    await fixture.whenStable();
    expect(box('filter').value).toBe('5.4.2 مصروفات نقل وشحن');
    expect(fixture.componentInstance.filter()?.id).toBe(57);
  });

  it('a locked choice says why and is never picked (D122)', async () => {
    const { fixture, box, options } = await render();
    box('line').dispatchEvent(new Event('focus'));
    await fixture.whenStable();
    expect(options()[0].getAttribute('aria-disabled')).toBe('true');
    expect(options()[0].textContent).toContain('حساب أب');
    options()[0].click();
    await fixture.whenStable();
    expect(fixture.componentInstance.model().account).toBeNull();
  });

  it('says when nothing matches and when the search failed', async () => {
    const { fixture, box, message, type } = await render();
    box('line').dispatchEvent(new Event('focus'));
    await type(box('line'), 'xyz');
    expect(message()).toBe('مفيش نتايج بالكلام ده');
    fixture.componentInstance.fail = true;
    await type(box('line'), 'abc');
    expect(message()).toContain('ماقدرناش');
  });

  it('empties an optional box with «✕», never a required one', async () => {
    const { fixture, el } = await render();
    expect(el.querySelector('#line .clear')).toBeNull();
    el.querySelector<HTMLButtonElement>('#filter .clear')!.click();
    await fixture.whenStable();
    expect(fixture.componentInstance.filter()).toBeNull();
  });

  it('turns red with the field error', async () => {
    const { fixture, box } = await render();
    expect(box('line').classList).not.toContain('err');
    fixture.componentInstance.error.set('اختار الحساب');
    await fixture.whenStable();
    expect(box('line').classList).toContain('err');
    expect(box('line').getAttribute('aria-invalid')).toBe('true');
  });
});
