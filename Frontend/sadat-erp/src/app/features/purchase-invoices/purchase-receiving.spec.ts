import { boxKey, readSplit, wholeIn } from './purchase-receiving';

const lines = [
  { id: 71, quantity: 100 },
  { id: 72, quantity: 0.3 },
];

describe('purchase receiving (D169)', () => {
  it('puts the whole invoice in one warehouse', () => {
    const { receipts, left } = readSplit(lines, [1, 2], wholeIn(lines, 2));
    expect(receipts).toEqual([
      { lineId: 71, warehouseId: 2, quantity: 100 },
      { lineId: 72, warehouseId: 2, quantity: 0.3 },
    ]);
    expect([...left.values()]).toEqual([0, 0]);
  });

  it('says what is left, exact with decimals, and what is too much', () => {
    const boxes = new Map([
      [boxKey(71, 1), '٦٠'],
      [boxKey(71, 2), '50'],
      [boxKey(72, 1), '0.1'],
      [boxKey(72, 2), '0.2'],
    ]);
    const { left } = readSplit(lines, [1, 2], boxes);
    expect(left.get(71)).toBe(-10);
    expect(left.get(72)).toBe(0);
  });

  it('a wrong box is not sent; an empty or zero one receives nothing', () => {
    const boxes = new Map([
      [boxKey(71, 1), '1.2345'],
      [boxKey(71, 2), '0'],
      [boxKey(72, 1), ' '],
    ]);
    const { receipts, invalid } = readSplit(lines, [1, 2], boxes);
    expect(receipts).toEqual([]);
    expect([...invalid]).toEqual(['71:1']);
  });
});
