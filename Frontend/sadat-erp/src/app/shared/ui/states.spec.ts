import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ApiError } from '../../core/api/api.models';
import { Field, InputControl, Skeleton, State, StateKind } from '.';

@Component({
  imports: [State, Skeleton],
  template: `
    <sr-state [kind]="kind()" [heading]="heading()" [error]="error()" [page]="page()" (retry)="retries = retries + 1">
      <a href="/">رجوع</a>
    </sr-state>
    <sr-skeleton id="lines" [lines]="4" />
    <sr-skeleton id="block" height="120px" />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class StateHost {
  readonly kind = signal<StateKind>('empty');
  readonly heading = signal('');
  readonly error = signal<ApiError | null>(null);
  readonly page = signal('');
  retries = 0;
}

describe('State (screen 14)', () => {
  async function render(setup: (host: StateHost) => void = () => undefined) {
    const fixture = TestBed.createComponent(StateHost);
    setup(fixture.componentInstance);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    return { host: fixture.componentInstance, el, state: el.querySelector('sr-state')! };
  }

  const title = (state: Element) => state.querySelector('[role=heading]')!.textContent!.trim();

  it('each kind has its own look and default title; projected actions stay', async () => {
    const { state } = await render();
    expect(state.classList).toContain('empty');
    expect(title(state)).toBe('مفيش حاجة هنا لسه');
    expect(state.querySelector('[role=heading]')!.getAttribute('aria-level')).toBe('2');
    expect(state.querySelector('a')!.textContent).toBe('رجوع');
    expect(state.querySelector('button')).toBeNull();
  });

  it('forbidden names the page', async () => {
    const { state } = await render((h) => {
      h.kind.set('forbidden');
      h.page.set('فواتير الشراء · عرض');
    });
    expect(state.classList).toContain('forbidden');
    expect(title(state)).toBe('الصفحة دي محتاجة صلاحية «فواتير الشراء · عرض»');
  });

  it('error: screen title, offline text, retry, ERR code with Cairo time, trace id', async () => {
    const { host, state } = await render((h) => {
      h.kind.set('error');
      h.heading.set('مقدرناش نجيب فواتير البيع');
      h.error.set(new ApiError(0, 'Client.Offline', 'offline', '00-abc'));
    });
    expect(title(state)).toBe('مقدرناش نجيب فواتير البيع');
    expect(state.querySelector('.text')!.textContent).toContain('الاتصال بالسيرفر وقع');
    expect(state.querySelector('.code bdi')!.textContent).toMatch(/^ERR-OFFLINE · \d{2}:\d{2}:\d{2}$/);
    expect(state.querySelector('.trace')!.textContent).toBe('00-abc');
    state.querySelector<HTMLButtonElement>('button')!.click();
    expect(host.retries).toBe(1);
  });

  it('error from the server shows its message and status', async () => {
    const { state } = await render((h) => {
      h.kind.set('error');
      h.error.set(new ApiError(503, 'Common.ServiceUnavailable', 'الخدمة مش متاحة دلوقتي'));
    });
    expect(state.querySelector('.text')!.textContent).toBe('الخدمة مش متاحة دلوقتي');
    expect(state.querySelector('.code bdi')!.textContent).toMatch(/^ERR-503 · /);
    expect(state.querySelector('.trace')).toBeNull();
  });

  it('skeleton: lines or one block, hidden bars, one loading announcement', async () => {
    const { el } = await render();
    const lines = el.querySelector('#lines')!;
    expect(lines.getAttribute('role')).toBe('status');
    expect(lines.querySelector('.sr-only')!.textContent).toBe('بيحمّل…');
    expect(lines.querySelectorAll('.bar.line').length).toBe(4);
    expect(lines.querySelector('.bar')!.getAttribute('aria-hidden')).toBe('true');
    const block = el.querySelector<HTMLElement>('#block .bar')!;
    expect(block.style.blockSize).toBe('120px');
  });
});

@Component({
  imports: [Field, InputControl],
  template: `<sr-field label="كلمة المرور"><input id="password" srInput /></sr-field>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class OwnIdHost {}

describe('Field with its own control id', () => {
  it('keeps the id and points the label at it', async () => {
    const fixture = TestBed.createComponent(OwnIdHost);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('input')!.id).toBe('password');
    expect(el.querySelector('label')!.htmlFor).toBe('password');
  });
});
