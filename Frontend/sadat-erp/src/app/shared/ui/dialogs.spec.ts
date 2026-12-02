import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Button, ConfirmService, DialogBody, DialogFooter, DialogHeader, DrawerService, ModalService, ToastService, Toasts } from '.';

@Component({
  imports: [DialogHeader, DialogBody, DialogFooter, Button],
  template: `
    <sr-dialog-header heading="منتج جديد" />
    <sr-dialog-body><input id="name" aria-label="الاسم" cdkFocusInitial /></sr-dialog-body>
    <sr-dialog-footer><button id="save" srButton variant="primary" (click)="ref.close(data.name + ' saved')">احفظ</button></sr-dialog-footer>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class ProductForm {
  protected readonly ref = inject<DialogRef<string>>(DialogRef);
  protected readonly data = inject<{ name: string }>(DIALOG_DATA);
}

const tick = () => new Promise((resolve) => setTimeout(resolve));

function pane(): HTMLElement {
  return document.querySelector('.cdk-overlay-pane')!;
}

function press(key: string) {
  document.querySelector('.cdk-dialog-container')!.dispatchEvent(new KeyboardEvent('keydown', { key, keyCode: key === 'Escape' ? 27 : 0, bubbles: true }));
}

describe('DrawerService and ModalService (D53)', () => {
  afterEach(() => document.querySelector('.cdk-overlay-container')?.replaceChildren());

  it('opens a component as a drawer that gets data and returns a result', async () => {
    const ref = TestBed.inject(DrawerService).open<string, { name: string }>(ProductForm, { data: { name: 'صفاية' } });
    let result: string | undefined;
    ref.closed.subscribe((r) => (result = r));
    await tick();

    expect(pane().classList).toContain('sr-drawer-panel');
    const container = document.querySelector('.cdk-dialog-container')!;
    expect(container.getAttribute('role')).toBe('dialog');
    expect(container.getAttribute('aria-modal')).toBe('true');
    const title = document.getElementById(container.getAttribute('aria-labelledby')!)!;
    expect(title.textContent).toBe('منتج جديد');

    document.querySelector<HTMLButtonElement>('#save')!.click();
    await tick();
    expect(result).toBe('صفاية saved');
    expect(pane()).toBeNull();
  });

  it('closes on Escape and with the ×, and not when it is not dismissible', async () => {
    const modal = TestBed.inject(ModalService);
    let closed = 0;
    modal.open(ProductForm, { data: { name: 'x' } }).closed.subscribe(() => closed++);
    await tick();
    expect(pane().classList).toContain('sr-modal-panel');
    press('Escape');
    await tick();
    expect(closed).toBe(1);

    modal.open(ProductForm, { data: { name: 'x' } }).closed.subscribe(() => closed++);
    await tick();
    document.querySelector<HTMLButtonElement>('sr-dialog-header .close')!.click();
    await tick();
    expect(closed).toBe(2);

    const locked = modal.open(ProductForm, { data: { name: 'x' }, dismissible: false });
    await tick();
    press('Escape');
    await tick();
    expect(pane()).not.toBeNull();
    expect(document.querySelector('sr-dialog-header .close')).toBeNull();
    locked.close();
  });
});

describe('ConfirmService', () => {
  afterEach(() => document.querySelector('.cdk-overlay-container')?.replaceChildren());

  it('shows the consequence and answers true / false', async () => {
    const confirm = TestBed.inject(ConfirmService);
    const answer = confirm.ask({ title: 'إلغاء الفاتورة؟', consequences: ['قيد عكسي', 'المخزون يرجع'], confirmLabel: 'اطلب إلغاء', danger: true });
    await tick();
    expect(Array.from(document.querySelectorAll('.consequences li')).map((li) => li.textContent)).toEqual(['قيد عكسي', 'المخزون يرجع']);
    const [cancel, action] = Array.from(document.querySelectorAll<HTMLButtonElement>('sr-dialog-footer button'));
    expect(cancel.textContent?.trim()).toBe('رجوع');
    expect(action.classList).toContain('danger');
    action.click();
    expect(await answer).toBe(true);

    const second = confirm.ask({ title: 'متأكد؟', confirmLabel: 'أيوه' });
    await tick();
    document.querySelector<HTMLButtonElement>('sr-dialog-footer button')!.click();
    expect(await second).toBe(false);
  });

  it('asks for a reason and won’t confirm without one', async () => {
    const answer = TestBed.inject(ConfirmService).askReason({ title: 'توقف الحساب؟', confirmLabel: 'أوقف الحساب', danger: true });
    await tick();
    const action = document.querySelectorAll<HTMLButtonElement>('sr-dialog-footer button')[1];
    action.click();
    await tick();
    expect(document.querySelector('.errt')!.textContent).toBe('اكتب السبب الأول');

    const reason = document.querySelector<HTMLTextAreaElement>('textarea')!;
    reason.value = '  ساب الشغل  ';
    reason.dispatchEvent(new Event('input'));
    action.click();
    expect(await answer).toBe('ساب الشغل');
  });
});

describe('ToastService and Toasts (D54)', () => {
  afterEach(() => vi.useRealTimers());

  it('shows a toast in a live region and hides it after 4 seconds', () => {
    vi.useFakeTimers();
    const fixture = TestBed.createComponent(Toasts);
    const toasts = TestBed.inject(ToastService);
    toasts.success('اتحفظت المسودة INV-1043');
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('[role=status]')!.getAttribute('aria-live')).toBe('polite');
    expect(el.querySelector('.toast .text')!.textContent).toBe('اتحفظت المسودة INV-1043');

    vi.advanceTimersByTime(3999);
    expect(toasts.toasts().length).toBe(1);
    vi.advanceTimersByTime(1);
    expect(toasts.toasts().length).toBe(0);
  });

  it('waits while the pointer is on it, can be closed, and keeps at most three', () => {
    vi.useFakeTimers();
    const toasts = TestBed.inject(ToastService);
    toasts.error('مقدرناش نحفظ');
    const [first] = toasts.toasts();
    toasts.pause(first.id);
    vi.advanceTimersByTime(10000);
    expect(toasts.toasts().length).toBe(1);
    toasts.resume(first.id);
    vi.advanceTimersByTime(4000);
    expect(toasts.toasts().length).toBe(0);

    ['١', '٢', '٣', '٤'].forEach((n) => toasts.success(n));
    expect(toasts.toasts().map((t) => t.text)).toEqual(['٢', '٣', '٤']);
    toasts.dismiss(toasts.toasts()[0].id);
    expect(toasts.toasts().map((t) => t.text)).toEqual(['٣', '٤']);
  });
});
