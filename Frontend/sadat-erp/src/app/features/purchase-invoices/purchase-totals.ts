import { cleanNumber } from '../../shared/text/numbers';
import { DiscountType } from './purchase-invoices.models';

/**
 * The invoice's amounts while it is typed. Same rules as the server's `PurchaseTotals` (contract M6
 * §1.4), which computes them again on saving: each line is rounded to piasters, then its discount,
 * then the invoice's, then the VAT; a half rounds up. It works in whole piasters with `bigint`, since
 * quantity × price doesn't fit a `number` exactly.
 */

/** The largest unit price and quantity the server takes. */
const MAX_UNIT_PRICE = 999_999_999n; // 9,999,999.99
const MAX_QUANTITY = 999_999_999_000n; // 999,999,999.000

const HUNDRED_PERCENT = 10_000n; // 100.00

/** A typed number as a whole count of its last decimal (`12.5` with 2 → 1250n); null when it isn't one. */
function scaled(text: string, decimals: number): bigint | null {
  const match = new RegExp(`^(\\d{1,15})(?:\\.(\\d{1,${decimals}}))?$`).exec(cleanNumber(text));
  return match ? BigInt(match[1] + (match[2] ?? '').padEnd(decimals, '0')) : null;
}

/** `amount / by`, a half away from zero; both are never negative. */
const divide = (amount: bigint, by: bigint) => (amount * 2n + by) / (by * 2n);

/** Above zero, three decimals at most. */
export function isQuantity(text: string): boolean {
  const value = scaled(text, 3);
  return value !== null && value > 0n && value <= MAX_QUANTITY;
}

/** Zero or more, two decimals at most. */
export function isMoney(text: string): boolean {
  return scaled(text, 2) !== null;
}

/** Zero (free goods) up to the largest price. */
export function isUnitPrice(text: string): boolean {
  const value = scaled(text, 2);
  return value !== null && value <= MAX_UNIT_PRICE;
}

/** 0–100, two decimals at most. */
export function isPercent(text: string): boolean {
  const value = scaled(text, 2);
  return value !== null && value <= HUNDRED_PERCENT;
}

export interface TypedLine {
  readonly quantity: string;
  readonly unitPrice: string;
  readonly discountType: DiscountType;
  readonly discount: string;
}

export interface TypedInvoice {
  readonly lines: readonly TypedLine[];
  readonly discountType: DiscountType;
  readonly discount: string;
  readonly vatRate: string;
}

export interface LiveLine {
  /** After the line's discount, in pounds. */
  readonly total: number;
  /** The discount takes more than the line is worth. */
  readonly discountTooBig: boolean;
}

/** In pounds. What isn't a number yet counts as zero. */
export interface LiveTotals {
  readonly lines: readonly LiveLine[];
  readonly linesTotal: number;
  readonly discount: number;
  readonly discountTooBig: boolean;
  readonly vat: number;
  readonly total: number;
}

/** What a discount takes from `amount`, never more than all of it. */
function discountOf(amount: bigint, type: DiscountType, text: string): { readonly value: bigint; readonly tooBig: boolean } {
  const typed = scaled(text, 2) ?? 0n;
  const tooBig = type === 'Percent' ? typed > HUNDRED_PERCENT : typed > amount;
  if (tooBig) {
    return { value: amount, tooBig };
  }
  return { value: type === 'Percent' ? divide(amount * typed, HUNDRED_PERCENT) : typed, tooBig };
}

const pounds = (piasters: bigint) => Number(piasters) / 100;

export function liveTotals(invoice: TypedInvoice): LiveTotals {
  let linesTotal = 0n;
  const lines = invoice.lines.map((line): LiveLine => {
    const gross = divide((scaled(line.quantity, 3) ?? 0n) * (scaled(line.unitPrice, 2) ?? 0n), 1000n);
    const discount = discountOf(gross, line.discountType, line.discount);
    linesTotal += gross - discount.value;
    return { total: pounds(gross - discount.value), discountTooBig: discount.tooBig };
  });
  const discount = discountOf(linesTotal, invoice.discountType, invoice.discount);
  const net = linesTotal - discount.value;
  const vat = divide(net * (scaled(invoice.vatRate, 2) ?? 0n), HUNDRED_PERCENT);
  return {
    lines,
    linesTotal: pounds(linesTotal),
    discount: pounds(discount.value),
    discountTooBig: discount.tooBig,
    vat: pounds(vat),
    total: pounds(net + vat),
  };
}
