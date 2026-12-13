import { ancestorIds, startingExpanded, visibleRows } from './account-tree';
import { AccountTreeItem } from './accounts.models';

const account = (id: number, parentId: number | null, code: string): AccountTreeItem => ({
  id,
  parentId,
  code,
  name: code,
  type: 'Assets',
  depth: code.split('.').length - 1,
  isLeaf: true,
  isActive: true,
  isSystem: false,
  kind: 'Normal',
  balance: 0,
  isMatch: true,
});

// 1 › 1.1 › 1.1.1 › 1.1.1.1, and 2 alone.
const items = [account(1, null, '1'), account(10, 1, '1.1'), account(30, 10, '1.1.1'), account(7, 30, '1.1.1.1'), account(2, null, '2')];
const codes = (open: ReadonlySet<number>) => visibleRows(items, open).map((row) => row.account.code);

describe('account tree (screen 39)', () => {
  it('shows an account only when everything above it is open', () => {
    expect(codes(new Set())).toEqual(['1', '2']);
    expect(codes(new Set([1]))).toEqual(['1', '1.1', '2']);
    expect(codes(new Set([1, 30]))).toEqual(['1', '1.1', '2']); // 1.1 closed hides 1.1.1 and below
    expect(codes(new Set([1, 10, 30]))).toEqual(['1', '1.1', '1.1.1', '1.1.1.1', '2']);
  });

  it('knows which rows have sub-accounts and are open', () => {
    const rows = visibleRows(items, new Set([1]));
    expect(rows.map((row) => [row.account.code, row.hasChildren, row.expanded])).toEqual([
      ['1', true, true],
      ['1.1', true, false],
      ['2', false, false],
    ]);
  });

  it('each row carries a guide per account above it, root first', () => {
    const rows = visibleRows(items, new Set([1, 10, 30]));
    expect(rows.map((row) => [row.account.code, row.guides])).toEqual([
      ['1', []],
      ['1.1', [1]],
      ['1.1.1', [1, 10]],
      ['1.1.1.1', [1, 10, 30]],
      ['2', []],
    ]);
  });

  it('walks up to the roots, nearest first', () => {
    expect(ancestorIds(items, 7)).toEqual([30, 10, 1]);
    expect(ancestorIds(items, 1)).toEqual([]);
    expect(ancestorIds(items, 999)).toEqual([]);
  });

  it('starts with the roots open and the way to the chosen account', () => {
    expect([...startingExpanded(items, null, false)]).toEqual([1, 2]);
    expect([...startingExpanded(items, 7, false)].sort((a, b) => a - b)).toEqual([1, 2, 10, 30]);
  });

  it('a search opens every account that has a match under it', () => {
    expect([...startingExpanded(items, null, true)].sort((a, b) => a - b)).toEqual([1, 10, 30]);
  });

  it('an account whose parent is not in the list shows as a root', () => {
    expect(visibleRows([account(7, 30, '1.1.1.1')], new Set()).map((row) => row.account.id)).toEqual([7]);
  });
});
