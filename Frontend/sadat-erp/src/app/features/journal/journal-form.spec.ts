import { balanceOf, emptyLine, isAmount, isBlank, lineErrorKey, toPiasters, toRequest } from './journal-form';

const line = (more: Partial<ReturnType<typeof emptyLine>>) => ({ ...emptyLine(), ...more });

describe('journal form', () => {
  it('reads amounts typed in Arabic or Latin digits, with grouping', () => {
    expect(toPiasters('3,200')).toBe(320000);
    expect(toPiasters('٣٬٢٠٠٫٥')).toBe(320050);
    expect(toPiasters('0.1')).toBe(10);
    expect(toPiasters('')).toBe(0);
    expect(isAmount('12.345')).toBe(false);
    expect(isAmount('-5')).toBe(false);
    expect(isAmount('')).toBe(true);
  });

  it('adds the sides in piasters, so 0.1 + 0.2 balances 0.3', () => {
    const balance = balanceOf([line({ debit: '0.1' }), line({ debit: '0.2' }), line({ credit: '0.3' }), line({})]);
    expect(balance).toEqual({ debit: 0.3, credit: 0.3, difference: 0, filled: 3 });
    expect(balanceOf([line({ debit: '5040' }), line({ credit: '4920' })]).difference).toBe(120);
  });

  it('leaves blank lines out and remembers where each sent line came from', () => {
    const { body, sent } = toRequest(
      {
        entryDate: '2026-10-19',
        manualType: 'OperatingExpenses',
        referenceNo: '  ',
        description: ' شحن ',
        lines: [line({ account: { id: 57, label: 'نقل' }, debit: '3,200' }), line({}), line({ account: { id: 7, label: 'خزنة' }, credit: '3200', description: ' كاش ' })],
      },
      true,
    );
    expect(sent).toEqual([0, 2]);
    expect(body).toEqual({
      entryDate: '2026-10-19',
      manualType: 'OperatingExpenses',
      referenceNo: null,
      description: 'شحن',
      post: true,
      lines: [
        { accountId: 57, description: null, debit: 3200, credit: 0 },
        { accountId: 7, description: 'كاش', debit: 0, credit: 3200 },
      ],
    });
    expect(isBlank(line({ description: ' ' }))).toBe(true);
  });

  it('reads the server line error keys', () => {
    expect(lineErrorKey('lines[2].debit')).toEqual({ line: 2, field: 'debit' });
    expect(lineErrorKey('lines[0].accountId')).toEqual({ line: 0, field: 'account' });
    expect(lineErrorKey('lines')).toBeNull();
  });
});
