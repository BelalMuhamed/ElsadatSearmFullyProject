import { Direction, Directionality } from '@angular/cdk/bidi';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Field, InputControl, Seg, SegOption, Switch, TabItem, Tabs } from '.';
import { rovingIndex } from './roving';

function useDirection(value: Direction) {
  TestBed.configureTestingModule({ providers: [{ provide: Directionality, useValue: { value, change: { subscribe: () => ({}) } } }] });
}

function key(el: Element, k: string) {
  el.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
}

@Component({
  imports: [Field, InputControl],
  template: `
    <sr-field id="price" label="سعر الوحدة" required hint="بالجنيه" [error]="error()">
      <input srInput />
    </sr-field>
    <sr-field id="user" label="اسم المستخدم"><input srInput ltr readonly value="hesham.adel" /></sr-field>
    <input id="loose" srInput invalid aria-label="الكمية" />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class FieldHost {
  readonly error = signal('');
}

describe('Field and srInput', () => {
  async function render() {
    const fixture = TestBed.createComponent(FieldHost);
    await fixture.whenStable();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('links the label, marks required, and describes the control with the hint', async () => {
    const { el } = await render();
    const input = el.querySelector<HTMLInputElement>('#price input')!;
    const label = el.querySelector<HTMLLabelElement>('#price label')!;
    expect(input.classList).toContain('sr-inp');
    expect(label.htmlFor).toBe(input.id);
    expect(label.querySelector('.req')!.getAttribute('aria-hidden')).toBe('true');
    expect(input.getAttribute('aria-required')).toBe('true');
    expect(el.querySelector(`#${input.getAttribute('aria-describedby')}`)!.textContent).toBe('بالجنيه');
    expect(input.getAttribute('aria-invalid')).toBeNull();
  });

  it('shows the error in words under the control and marks it invalid (rule 3)', async () => {
    const { fixture, el } = await render();
    fixture.componentInstance.error.set('السعر لازم يبقى أكبر من صفر');
    await fixture.whenStable();
    const input = el.querySelector<HTMLInputElement>('#price input')!;
    expect(input.classList).toContain('err');
    expect(input.getAttribute('aria-invalid')).toBe('true');
    const ids = input.getAttribute('aria-describedby')!.split(' ');
    expect(ids.map((id) => el.querySelector(`#${id}`)!.textContent)).toEqual(['بالجنيه', 'السعر لازم يبقى أكبر من صفر']);
  });

  it('gives each field its own id; ltr and invalid work without a field', async () => {
    const { el } = await render();
    const user = el.querySelector('#user input')!;
    expect(user.id).not.toBe(el.querySelector('#price input')!.id);
    expect(user.classList).toContain('ltr');
    expect(user.getAttribute('aria-describedby')).toBeNull();
    const loose = el.querySelector('#loose')!;
    expect(loose.classList).toContain('err');
    expect(loose.getAttribute('aria-invalid')).toBe('true');
  });
});

describe('rovingIndex', () => {
  it('moves forward with the left arrow in right-to-left, and wraps', () => {
    expect(rovingIndex('ArrowLeft', 0, 3, true)).toBe(1);
    expect(rovingIndex('ArrowRight', 0, 3, true)).toBe(2);
    expect(rovingIndex('ArrowRight', 2, 3, false)).toBe(0);
    expect(rovingIndex('End', 0, 3, false)).toBe(2);
    expect(rovingIndex('Enter', 0, 3, false)).toBeNull();
  });
});

@Component({
  imports: [Seg, Tabs, Switch],
  template: `
    <sr-seg ariaLabel="مقاس الطباعة" [options]="sizes" [(value)]="size" />
    <sr-tabs #tabs ariaLabel="ملف العميل" [tabs]="sections" [(selected)]="section" />
    <section role="tabpanel" [id]="tabs.panelId(section())" [attr.aria-labelledby]="tabs.tabId(section())"></section>
    <sr-switch id="alerts" [(checked)]="alerts">الفواتير المستنية تأكيد</sr-switch>
    <sr-switch id="approvals" [checked]="true" locked>طلبات الموافقة</sr-switch>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class ToggleHost {
  readonly sizes: SegOption<'a4' | 'a5' | 'none'>[] = [
    { value: 'a4', label: 'A4' },
    { value: 'a5', label: 'A5' },
    { value: 'none', label: 'من غير طباعة' },
  ];
  readonly size = signal<'a4' | 'a5' | 'none' | null>('a4');
  readonly sections: TabItem<'data' | 'invoices'>[] = [
    { id: 'data', label: 'البيانات' },
    { id: 'invoices', label: 'الفواتير', count: 4 },
  ];
  readonly section = signal<'data' | 'invoices'>('data');
  readonly alerts = signal(false);
}

describe('Seg, Tabs, Switch', () => {
  async function render() {
    useDirection('rtl');
    const fixture = TestBed.createComponent(ToggleHost);
    await fixture.whenStable();
    return { fixture, host: fixture.componentInstance, el: fixture.nativeElement as HTMLElement };
  }

  it('seg is a radio group with one tab stop; click and arrows select', async () => {
    const { fixture, host, el } = await render();
    const group = el.querySelector('sr-seg')!;
    expect(group.getAttribute('role')).toBe('radiogroup');
    expect(group.getAttribute('aria-label')).toBe('مقاس الطباعة');
    const radios = Array.from(group.querySelectorAll('button'));
    expect(radios.map((b) => b.tabIndex)).toEqual([0, -1, -1]);
    expect(radios[0].getAttribute('aria-checked')).toBe('true');

    radios[2].click();
    await fixture.whenStable();
    expect(host.size()).toBe('none');

    key(radios[2], 'ArrowLeft');
    await fixture.whenStable();
    expect(host.size()).toBe('a4');
    expect(radios.map((b) => b.tabIndex)).toEqual([0, -1, -1]);
  });

  it('tabs select by click and arrows, and give the panel its ids', async () => {
    const { fixture, host, el } = await render();
    const tabs = Array.from(el.querySelectorAll<HTMLButtonElement>('[role=tab]'));
    expect(tabs[1].querySelector('.count')!.textContent).toBe('4');
    expect(tabs[0].getAttribute('aria-selected')).toBe('true');

    key(tabs[0], 'ArrowLeft');
    await fixture.whenStable();
    expect(host.section()).toBe('invoices');
    const panel = el.querySelector('[role=tabpanel]')!;
    expect(panel.getAttribute('aria-labelledby')).toBe(tabs[1].id);
    expect(tabs[1].getAttribute('aria-controls')).toBe(panel.id);
  });

  it('switch toggles, and a locked one does not', async () => {
    const { fixture, host, el } = await render();
    const alerts = el.querySelector<HTMLButtonElement>('#alerts [role=switch]')!;
    expect(alerts.getAttribute('aria-checked')).toBe('false');
    alerts.click();
    await fixture.whenStable();
    expect(host.alerts()).toBe(true);
    expect(alerts.getAttribute('aria-checked')).toBe('true');

    const approvals = el.querySelector<HTMLButtonElement>('#approvals [role=switch]')!;
    approvals.click();
    await fixture.whenStable();
    expect(approvals.getAttribute('aria-checked')).toBe('true');
    expect(approvals.getAttribute('aria-disabled')).toBe('true');
  });
});
