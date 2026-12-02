import { ChangeDetectionStrategy, Component, LOCALE_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Stepper } from '../ui';
import { ImportPreview, ImportReview, ImportRow, ImportUpload } from '.';

const columns = [
  { key: 'name', header: 'الاسم', required: true },
  { key: 'phone', header: 'الموبايل', required: true },
  { key: 'city', header: 'المدينة', required: false },
];

const valid = (row: number): ImportRow => ({ row, values: { name: `عميل ${row}`, phone: '01001234567', city: 'طنطا' }, errors: [] });

const preview = (overrides: Partial<ImportPreview> = {}): ImportPreview => ({
  fileName: 'عملاء-الغربية.xlsx',
  columns,
  rows: [
    valid(2),
    { row: 12, values: { name: 'محلات النجار', phone: '0101234', city: 'طنطا' }, errors: [{ column: 'phone', message: 'الرقم ناقص — لازم ١١ رقم' }] },
    { row: 33, values: { name: null, phone: '01099887766', city: 'زفتى' }, errors: [{ column: 'name', message: 'الاسم إجباري' }] },
    { row: 48, values: { name: 'أبو زيد', phone: '01011122233', city: null }, errors: [{ column: null, message: 'الموبايل متكرر في الملف (صف ٥٠)' }] },
    valid(3),
  ],
  validCount: 2,
  invalidCount: 3,
  ...overrides,
});

@Component({
  imports: [ImportReview, ImportUpload, Stepper],
  template: `
    <sr-stepper [steps]="['رفع', 'مراجعة', 'تأكيد']" [current]="2" />
    <sr-import-review [preview]="preview()" (add)="adds = adds + 1" (downloadErrors)="errorFiles = errorFiles + 1" (uploadFixed)="files.push($event)" />
    <sr-import-upload id="zone" (picked)="files.push($event)" (template)="templates = templates + 1" />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class ImportHost {
  readonly preview = signal(preview());
  adds = 0;
  errorFiles = 0;
  templates = 0;
  readonly files: File[] = [];
}

async function render() {
  TestBed.configureTestingModule({ providers: [{ provide: LOCALE_ID, useValue: 'ar' }] });
  localStorage.clear();
  const fixture = TestBed.createComponent(ImportHost);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  return { host: fixture.componentInstance, el, stable: () => fixture.whenStable() };
}

const review = (el: HTMLElement) => el.querySelector('sr-import-review')!;
const rowNumbers = (el: HTMLElement) => Array.from(review(el).querySelectorAll('tbody tr td:first-child')).map((td) => td.textContent!.trim());

describe('Import review (screen 74)', () => {
  it('counts, the advice, and the errors tab first', async () => {
    const { el } = await render();
    const kpis = Array.from(review(el).querySelectorAll('sr-kpi'));
    expect(kpis.map((k) => k.querySelector('.value')!.textContent!.trim())).toEqual(['٢', '٣']);
    expect(kpis[0].classList).toContain('ok');
    expect(kpis[1].classList).toContain('bad');
    expect(review(el).querySelector('sr-note')!.textContent).toContain('تصلّح الـ ٣ بعدين');
    expect(rowNumbers(el)).toEqual(['١٢', '٣٣', '٤٨']);
    const headers = Array.from(review(el).querySelectorAll('th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['الصف', 'الاسم *', 'الموبايل *', 'المدينة']);
  });

  it('each error sits under its cell, which is marked; an empty cell says «فاضي»', async () => {
    const { el } = await render();
    const phone = review(el).querySelector('tbody tr:nth-child(1) td:nth-child(3)')!;
    expect(phone.classList).toContain('cell-err');
    expect(phone.querySelector('bdi')!.textContent).toBe('0101234');
    expect(phone.querySelector('.cell-error')!.textContent).toBe('الرقم ناقص — لازم ١١ رقم');
    expect(review(el).querySelector('tbody tr:nth-child(1)')!.classList).toContain('err');

    const name = review(el).querySelector('tbody tr:nth-child(2) td:nth-child(2)')!;
    expect(name.querySelector('.blank')!.textContent).toBe('فاضي');
    expect(review(el).querySelector('tbody tr:nth-child(1) td:nth-child(2)')!.classList).not.toContain('cell-err');
  });

  it('a whole-row error is listed under the table', async () => {
    const { el } = await render();
    const notes = review(el).querySelectorAll('sr-note');
    expect(notes[notes.length - 1].textContent!.trim()).toBe('صف ٤٨: الموبايل متكرر في الملف (صف ٥٠)');
  });

  it('«الكل» shows every row; the buttons say what the user chose', async () => {
    const { el, host, stable } = await render();
    review(el).querySelectorAll<HTMLButtonElement>('sr-tabs button')[1].click();
    await stable();
    expect(rowNumbers(el)).toEqual(['٢', '١٢', '٣٣', '٤٨', '٣']);

    const add = review(el).querySelector<HTMLButtonElement>('.actions > button')!;
    expect(add.textContent!.trim()).toBe('ضيف الـ ٢ السليمين');
    add.click();
    review(el).querySelector<HTMLButtonElement>('.secondary > button')!.click();
    expect(host.adds).toBe(1);
    expect(host.errorFiles).toBe(1);
  });

  it('nothing valid: «ضيف» is off with its reason; all valid: no errors button, all rows first', async () => {
    const { el, host, stable } = await render();
    host.preview.set(preview({ validCount: 0 }));
    await stable();
    const add = review(el).querySelector<HTMLButtonElement>('.actions > button')!;
    expect(add.getAttribute('aria-disabled')).toBe('true');

    host.preview.set(preview({ rows: [valid(2), valid(3)], validCount: 2, invalidCount: 0 }));
    await stable();
    expect(rowNumbers(el)).toEqual(['٢', '٣']);
    expect(review(el).querySelector('.secondary > button')).toBeNull();
    expect(review(el).querySelector('sr-note')!.textContent!.trim()).toBe('كل الصفوف سليمة وجاهزة تتضاف.');
  });
});

describe('Import upload', () => {
  const pick = (input: HTMLInputElement, file: File) => {
    Object.defineProperty(input, 'files', { value: [file], configurable: true });
    input.dispatchEvent(new Event('change'));
  };

  it('takes an .xlsx; refuses another type or a file over 10 MB, in words', async () => {
    const { el, host, stable } = await render();
    const zone = el.querySelector('#zone')!;
    const input = zone.querySelector<HTMLInputElement>('input[type=file]')!;

    pick(input, new File(['x'], 'عملاء.csv'));
    await stable();
    expect(zone.querySelector('[role=alert]')!.textContent).toBe('الملف لازم يكون Excel بامتداد .xlsx.');

    const big = new File(['x'], 'كبير.xlsx');
    Object.defineProperty(big, 'size', { value: 11 * 1024 * 1024 });
    pick(input, big);
    await stable();
    expect(zone.querySelector('[role=alert]')!.textContent).toBe('الملف أكبر من ١٠ ميجا. قسّمه على أكتر من ملف.');

    pick(input, new File(['x'], 'عملاء.XLSX'));
    await stable();
    expect(zone.querySelector('[role=alert]')).toBeNull();
    expect(host.files.map((f) => f.name)).toEqual(['عملاء.XLSX']);
    expect(zone.querySelector('.rules')!.textContent!.trim()).toBe('ملف .xlsx بس · ١٠ ميجا بالكتير · ٥٬٠٠٠ صف بالكتير');

    zone.querySelectorAll<HTMLButtonElement>('.actions button')[1].click();
    expect(host.templates).toBe(1);
  });
});

describe('Stepper', () => {
  it('done steps are ticked, the current one is marked for screen readers', async () => {
    const { el } = await render();
    const steps = Array.from(el.querySelectorAll('sr-stepper li'));
    expect(steps[0].classList).toContain('done');
    expect(steps[0].querySelector('svg')).not.toBeNull();
    expect(steps[1].getAttribute('aria-current')).toBe('step');
    expect(steps[2].querySelector('.dot')!.textContent!.trim()).toBe('٣');
  });
});
