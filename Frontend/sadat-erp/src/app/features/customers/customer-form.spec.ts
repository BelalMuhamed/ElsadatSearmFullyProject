import { isMobile, normalizePhone } from '../../shared/text/phone';
import { percentOf, toCustomerForm, toSaveCustomer } from './customer-form';

describe('customer form', () => {
  it('cleans a phone the way the server does', () => {
    expect(normalizePhone('٠١٠ ١١١٢-٢٢٣٣')).toBe('01011122233');
    expect(normalizePhone('+20 101 112 2233')).toBe('01011122233');
    expect(normalizePhone('00201011122233')).toBe('01011122233');
    expect(normalizePhone('+20 (0)1'.replace(/[()]/g, ''))).toBe('01');
    expect(normalizePhone('\u200E01011122233\u200F')).toBe('01011122233');
    expect(isMobile('01011122233')).toBe(true);
    expect(isMobile('01311122233')).toBe(false);
    expect(isMobile('0101112223')).toBe(false);
  });

  it('tells an empty discount (the general one) from 0 (none), and refuses what is not a percent', () => {
    expect(percentOf('')).toBeNull();
    expect(percentOf('٠')).toBe(0);
    expect(percentOf('٤٫٥٪')).toBe(4.5);
    expect(percentOf('100')).toBe(100);
    expect(percentOf('101')).toBeUndefined();
    expect(percentOf('1.234')).toBeUndefined();
    expect(percentOf('-1')).toBeUndefined();
  });

  it('sends cleaned fields, without the governorate', () => {
    const typed = { ...toCustomerForm(), name: ' محلات الشربيني ', phone: '+201011122233', type: 'Merchant' as const, governorateId: '5', cityId: '41', firstDiscount: '4', secondDiscount: '0' };
    expect(toSaveCustomer(typed)).toEqual({
      name: 'محلات الشربيني',
      phone: '01011122233',
      type: 'Merchant',
      cityId: 41,
      address: null,
      firstDiscount: 4,
      secondDiscount: 0,
      thirdDiscount: null,
    });
  });
});
