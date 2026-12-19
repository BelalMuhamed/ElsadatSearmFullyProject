import { latinDigits } from './fold';

/** A typed number without grouping, in Latin digits, ready for `Number`; '' when nothing is typed. */
export function cleanNumber(text: string): string {
  return latinDigits(text).replace(/[,٬\s]/g, '').replace('٫', '.');
}

/** A typed count: zero or more with three decimals at most (D124); null when empty, undefined when it isn't one. */
export function countOf(text: string): number | null | undefined {
  const typed = cleanNumber(text);
  if (!typed) {
    return null;
  }
  return /^\d{1,9}(\.\d{1,3})?$/.test(typed) ? Number(typed) : undefined;
}

/** A typed quantity above zero with three decimals at most (D124), or null. */
export function quantityOf(text: string): number | null {
  const typed = cleanNumber(text);
  return /^\d{1,9}(\.\d{1,3})?$/.test(typed) && Number(typed) > 0 ? Number(typed) : null;
}
