import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Button, Card, Chip, Kpi, MenuButton, MenuItem, Note } from '.';

@Component({
  imports: [Button],
  template: `
    <form (submit)="submitted = submitted + 1; $event.preventDefault()">
      <button id="confirm" srButton variant="primary" [disabledReason]="reason()" [loading]="busy()" (click)="clicks = clicks + 1">
        أكّد
      </button>
    </form>
    <a id="link" srButton variant="ghost" size="sm" href="/x">رابط</a>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class ButtonHost {
  readonly reason = signal('');
  readonly busy = signal(false);
  clicks = 0;
  submitted = 0;
}

async function renderButtons() {
  const fixture = TestBed.createComponent(ButtonHost);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  return { fixture, host: fixture.componentInstance, el, button: el.querySelector<HTMLButtonElement>('#confirm')! };
}

describe('Button', () => {
  it('keeps the native element and maps variant and size to classes', async () => {
    const { el, button } = await renderButtons();
    expect(button.tagName).toBe('BUTTON');
    expect(button.classList).toContain('primary');
    const link = el.querySelector('#link')!;
    expect(link.tagName).toBe('A');
    expect(link.classList).toContain('ghost');
    expect(link.classList).toContain('sm');
  });

  it('works normally without a reason', async () => {
    const { host, button } = await renderButtons();
    button.click();
    expect(host.clicks).toBe(1);
    expect(button.getAttribute('aria-disabled')).toBeNull();
    expect(button.getAttribute('aria-describedby')).toBeNull();
  });

  it('with a reason: stays focusable, ignores clicks, and shows the reason after it (rule 5)', async () => {
    const { fixture, host, el, button } = await renderButtons();
    host.reason.set('فيه سطر كميته صفر');
    await fixture.whenStable();

    expect(button.disabled).toBe(false);
    expect(button.getAttribute('aria-disabled')).toBe('true');
    const reasonId = button.getAttribute('aria-describedby')!;
    const reason = el.querySelector(`#${reasonId}`)!;
    expect(reason.textContent?.trim()).toBe('فيه سطر كميته صفر');
    expect(button.contains(reason)).toBe(false);
    expect(button.nextElementSibling).toBe(reason);

    button.click();
    expect(host.clicks).toBe(0);
    expect(host.submitted).toBe(0);

    host.reason.set('');
    await fixture.whenStable();
    expect(el.querySelector(`#${reasonId}`)).toBeNull();
    button.click();
    expect(host.clicks).toBe(1);
  });

  it('while loading: busy, spinner, no second click', async () => {
    const { fixture, host, button } = await renderButtons();
    host.busy.set(true);
    await fixture.whenStable();
    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(button.querySelector('.spinner')).not.toBeNull();
    button.click();
    expect(host.clicks).toBe(0);
  });
});

@Component({
  imports: [Chip, Card, Kpi, Note, Button],
  template: `
    <sr-chip id="chip" tone="warn">مستنية موافقة</sr-chip>
    <sr-chip id="plain">مسودة</sr-chip>
    <sr-card id="card" heading="العميل" highlight>
      <button srCardActions srButton size="sm">غيّر</button>
      <p>المحتوى</p>
    </sr-card>
    <sr-card id="bare"><p>من غير عنوان</p></sr-card>
    <sr-kpi id="kpi" label="مبيعات الشهر" sub="١٤٢ فاتورة" link="/sales">١٫٢٨ مليون</sr-kpi>
    <sr-kpi id="kpi2" label="مستني موافقتك" gold>٧</sr-kpi>
    <sr-kpi id="kpi3" label="مسودة" [pressed]="on()" (picked)="on.set(!on())">٣</sr-kpi>
    <sr-note id="note" tone="bad">مينفعش</sr-note>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class BasicsHost {
  readonly on = signal(false);
}

describe('Chip, Card, Kpi, Note', () => {
  async function render() {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(BasicsHost);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('a kpi with `pressed` is a filter button', async () => {
    const element = await render();
    const button = element.querySelector<HTMLButtonElement>('#kpi3 button')!;
    expect(button.getAttribute('aria-pressed')).toBe('false');
    button.click();
    await new Promise((done) => setTimeout(done));
    expect(button.getAttribute('aria-pressed')).toBe('true');
    expect(element.querySelector('#kpi2 button')).toBeNull();
  });

  it('chip takes its tone as a class, neutral by default', async () => {
    const el = await render();
    expect(el.querySelector('#chip')!.classList).toContain('warn');
    expect(el.querySelector('#plain')!.classList).toContain('neu');
  });

  it('card shows a heading with its actions, and none without a heading', async () => {
    const el = await render();
    const card = el.querySelector('#card')!;
    expect(card.classList).toContain('highlight');
    expect(card.querySelector('header h2')!.textContent).toBe('العميل');
    expect(card.querySelector('header button')!.textContent?.trim()).toBe('غيّر');
    expect(el.querySelector('#bare header')).toBeNull();
  });

  it('kpi is a link only when it has one', async () => {
    const el = await render();
    const link = el.querySelector<HTMLAnchorElement>('#kpi a.box')!;
    expect(link.getAttribute('href')).toBe('/sales');
    expect(link.querySelector('.value')!.textContent).toBe('١٫٢٨ مليون');
    expect(link.querySelector('small')!.textContent).toBe('١٤٢ فاتورة');
    expect(el.querySelector('#kpi2 a')).toBeNull();
    expect(el.querySelector('#kpi2')!.classList).toContain('gold');
  });

  it('note has a tone and a hidden icon', async () => {
    const el = await render();
    const note = el.querySelector('#note')!;
    expect(note.classList).toContain('bad');
    expect(note.querySelector('svg')!.getAttribute('aria-hidden')).toBe('true');
    expect(note.textContent?.trim()).toBe('مينفعش');
  });
});

@Component({
  imports: [MenuButton],
  template: `<sr-menu-button compact label="إجراءات" [items]="items" (picked)="picked = $event" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class MenuHost {
  readonly items: MenuItem[] = [
    { id: 'stop', label: 'أوقف', danger: true },
    { id: 'self', label: 'كلمة مرور', disabledReason: 'مينفعش لحسابك' },
  ];
  picked = '';
}

describe('sr-menu-button', () => {
  it('opens its actions, runs the picked one, and keeps a locked one with its reason', async () => {
    const fixture = TestBed.createComponent(MenuHost);
    await fixture.whenStable();
    const trigger = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('button')!;
    expect(trigger.getAttribute('aria-label')).toBe('إجراءات');
    const items = () => [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')];
    const open = async () => {
      trigger.click();
      await fixture.whenStable();
    };

    await open();
    expect(items().length).toBe(2);
    expect(items()[1].textContent).toContain('مينفعش لحسابك');
    expect(items()[1].getAttribute('aria-disabled')).toBe('true');
    items()[1].click();
    await fixture.whenStable();
    expect(fixture.componentInstance.picked).toBe('');

    if (!items().length) await open();
    items()[0].click();
    await fixture.whenStable();
    expect(fixture.componentInstance.picked).toBe('stop');
    expect(items().length).toBe(0);
  });
});
