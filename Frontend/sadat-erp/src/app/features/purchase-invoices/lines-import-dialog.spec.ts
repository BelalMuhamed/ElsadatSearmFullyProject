import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { LinesImportDialog } from './lines-import-dialog';

const lines = [{ productId: 11, productCode: 'MX-1', productName: 'خلاط حوض', quantity: 4, unitPrice: 50, discountPercent: null }];
const preview = {
  fileName: 'lines.xlsx',
  columns: [{ key: 'code', header: 'كود المنتج', required: true }],
  rows: [
    { row: 2, values: { code: 'MX-1' }, errors: [], note: null },
    { row: 3, values: { code: 'NO' }, errors: [{ column: 'code', message: 'المنتج مش موجود' }], note: null },
  ],
  validCount: 1,
  invalidCount: 1,
  lines,
};

describe('LinesImportDialog', () => {
  async function read(room: number) {
    const ref = { close: vi.fn(), config: {}, disableClose: false };
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: DialogRef, useValue: ref },
        { provide: DIALOG_DATA, useValue: { room } },
      ],
    });
    const fixture = TestBed.createComponent(LinesImportDialog);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const input = element.querySelector<HTMLInputElement>('input[type=file]')!;
    Object.defineProperty(input, 'files', { value: [new File(['x'], 'lines.xlsx')] });
    input.dispatchEvent(new Event('change'));
    const backend = TestBed.inject(HttpTestingController);
    backend.expectOne('/api/purchase-invoices/lines/import').flush({ isSuccess: true, statusCode: 200, data: preview });
    await new Promise((done) => setTimeout(done));
    await fixture.whenStable();
    const button = (label: string) => [...element.querySelectorAll('button')].find((item) => item.textContent!.trim().startsWith(label));
    return { ref, element, button };
  }

  it('shows the wrong rows and gives the form the valid ones', async () => {
    const { ref, element, button } = await read(500);
    expect(element.textContent).toContain('المنتج مش موجود');
    expect(button('حمّل ملف الأخطاء')).toBeUndefined(); // these lines have no errors file (contract M6 §2.6)
    button('ضيف الـ')!.click();
    expect(ref.close).toHaveBeenCalledWith(lines);
  });

  it('keeps the dialog open when the invoice has no room for them', async () => {
    const { ref, button } = await read(0);
    button('ضيف الـ')!.click();
    expect(ref.close).not.toHaveBeenCalled();
  });
});
