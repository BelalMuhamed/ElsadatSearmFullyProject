import { countPermissions, countUsers } from './counts';
import { foldText } from './fold';

describe('counts', () => {
  const ar = 'ar-EG-u-nu-arab';

  it('says a number with its noun the way people do', () => {
    expect([0, 1, 2, 7, 12].map((n) => countUsers(ar, n))).toEqual(['مفيش مستخدمين', 'مستخدم واحد', 'مستخدمين اتنين', '٧ مستخدمين', '١٢ مستخدم']);
    expect([2, 10, 34].map((n) => countPermissions(ar, n))).toEqual(['صلاحيتين', '١٠ صلاحيات', '٣٤ صلاحية']);
  });
});

describe('foldText', () => {
  it('makes one of the letters people mix up', () => {
    expect(foldText('الإدارة')).toBe(foldText('الاداره'));
    expect(foldText(' مُستشفى ')).toBe('مستشفي');
    expect(foldText('HR')).toBe('hr');
  });
});
