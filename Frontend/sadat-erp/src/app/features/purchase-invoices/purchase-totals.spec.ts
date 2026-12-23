import { TypedInvoice, TypedLine, isPercent, isQuantity, isUnitPrice, liveTotals } from './purchase-totals';

const line = (quantity: string, unitPrice: string, discount = '', discountType: TypedLine['discountType'] = 'Percent'): TypedLine => ({
  quantity,
  unitPrice,
  discount,
  discountType,
});
const invoice = (lines: TypedLine[], more: Partial<TypedInvoice> = {}) => liveTotals({ lines, discount: '', discountType: 'Percent', vatRate: '14', ...more });

describe('liveTotals (contract M6 §1.4)', () => {
  it('takes each line discount, then the invoice discount, then adds the VAT', () => {
    const totals = invoice([line('120', '310', '5'), line('40', '85.5', '20', 'Amount')], { discount: '2' });
    expect(totals.lines.map(({ total }) => total)).toEqual([35340, 3400]);
    expect(totals.linesTotal).toBe(38740);
    expect(totals.discount).toBe(774.8);
    expect(totals.vat).toBe(5315.13); // 14% of 37965.20 = 5315.128
    expect(totals.total).toBe(43280.33);
  });

  it('rounds half a piaster up, where a plain number would lose it', () => {
    expect(1.005 * 100).toBeLessThan(100.5);
    expect(invoice([line('1.005', '1')]).lines[0].total).toBe(1.01);
    expect(invoice([line('0.5', '0.01')]).lines[0].total).toBe(0.01);
  });

  it('stays exact at the largest quantity and price', () => {
    expect(invoice([line('99999', '9999999.99')], { vatRate: '0' }).total).toBe(999989999000.01);
  });

  it('reads Arabic digits and counts what is not a number yet as zero', () => {
    expect(invoice([line('٢', '١٠٫٥')], { vatRate: '٠' }).total).toBe(21);
    expect(invoice([line('', '10'), line('2', 'abc')]).total).toBe(0);
  });

  it('says a discount is more than its amount, and never goes under zero', () => {
    const totals = invoice([line('1', '10', '11', 'Amount')], { discount: '1', discountType: 'Amount' });
    expect(totals.lines[0]).toEqual({ total: 0, discountTooBig: true });
    expect(totals.discountTooBig).toBe(true);
    expect(totals.total).toBe(0);
  });
});

describe('the typed numbers', () => {
  it('follow the server limits', () => {
    expect(['0.001', '999999999', '٥'].every(isQuantity)).toBe(true);
    expect(['', '0', '0.0001', '-1', '1000000000'].some(isQuantity)).toBe(false);
    expect(['0', '9999999.99'].every(isUnitPrice)).toBe(true);
    expect(['', '1.005', '10000000'].some(isUnitPrice)).toBe(false);
    expect(['0', '100', '14.5'].every(isPercent)).toBe(true);
    expect(['', '100.01'].some(isPercent)).toBe(false);
  });
});
