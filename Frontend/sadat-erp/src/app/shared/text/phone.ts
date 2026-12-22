import { latinDigits } from './fold';

/** The longest phone the server takes as typed, before it cleans it. */
export const PHONE_MAX_LENGTH = 30;

const mobilePattern = /^01[0125]\d{8}$/;
/** 9 or 10 digits after an area code; a short mobile isn't one. */
const landlinePattern = /^0(?!0|1[0125])\d{8,9}$/;

/**
 * A phone as the server stores it (`PhoneNumbers.Normalize`): Latin digits, no spaces, dashes or
 * invisible direction marks, and a leading +20, 0020 or 20 written as 0.
 */
export function normalizePhone(text: string): string {
  let number = latinDigits(text).replace(/[\s\-\p{Cf}]/gu, '');
  if (number.startsWith('+')) {
    number = number.slice(1);
  } else if (number.startsWith('00')) {
    number = number.slice(2);
  }
  return number.startsWith('20') ? '0' + number.slice(2).replace(/^0+/, '') : number;
}

/** True for a mobile, or a landline with its area code: what a supplier may have (`PhoneNumbers.IsMobileOrLandline`). */
export function isMobileOrLandline(normalized: string): boolean {
  return isMobile(normalized) || landlinePattern.test(normalized);
}

/** True for a normalized Egyptian mobile number: 11 digits from 010, 011, 012 or 015. */
export function isMobile(normalized: string): boolean {
  return mobilePattern.test(normalized);
}
