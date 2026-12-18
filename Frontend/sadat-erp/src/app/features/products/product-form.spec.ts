import { fitInside } from '../../shared/products/shrink-image';
import { toProductForm, toSaveProduct, typedNumber } from './product-form';

describe('product form', () => {
  it('reads Arabic digits and grouping, and refuses what the server would', () => {
    expect(typedNumber('١٬٤٥٠٫٥', 'price')).toBe(1450.5);
    expect(typedNumber('180.555', 'price')).toBeNull();
    expect(typedNumber('-5', 'price')).toBeNull();
    expect(typedNumber('', 'price')).toBeNull();
    expect(typedNumber('٠', 'whole')).toBe(0);
    expect(typedNumber('2.5', 'whole')).toBeNull();
    expect(typedNumber('12.125', 'quantity')).toBe(12.125);
    expect(typedNumber('1000000000', 'quantity')).toBeNull();
  });

  it('sends the code upper-case, an empty English name as null and an empty minimum as 0', () => {
    const typed = { ...toProductForm(null, '3'), nameAr: ' صفاية ', code: ' nr-010 ', sellingPrice: '١٨٠', pointsPerUnit: '2' };
    expect(toSaveProduct(typed)).toEqual({
      nameAr: 'صفاية',
      nameEn: null,
      code: 'NR-010',
      categoryId: 3,
      sellingPrice: 180,
      pointsPerUnit: 2,
      minStockPerWarehouse: 0,
    });
  });

  it('fits an image inside 800px without stretching or enlarging it (D138)', () => {
    expect(fitInside(4000, 3000)).toEqual({ width: 800, height: 600 });
    expect(fitInside(300, 900)).toEqual({ width: 267, height: 800 });
    expect(fitInside(120, 90)).toEqual({ width: 120, height: 90 });
  });
});
