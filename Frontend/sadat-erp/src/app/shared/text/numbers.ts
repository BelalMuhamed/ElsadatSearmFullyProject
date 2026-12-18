import { latinDigits } from './fold';

/** A typed number without grouping, in Latin digits, ready for `Number`; '' when nothing is typed. */
export function cleanNumber(text: string): string {
  return latinDigits(text).replace(/[,٬\s]/g, '').replace('٫', '.');
}
