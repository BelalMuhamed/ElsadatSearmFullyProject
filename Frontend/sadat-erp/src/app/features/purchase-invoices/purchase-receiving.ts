import { countOf } from '../../shared/text/numbers';
import { PurchaseReceipt } from './purchase-invoices.models';

/** What is typed in the split's boxes, by `boxKey`. A missing or empty box receives nothing. */
export type Boxes = ReadonlyMap<string, string>;

interface ReceivingLine {
  readonly id: number;
  readonly quantity: number;
}

/** What the boxes say, ready to send once nothing is wrong and nothing is left. */
export interface Split {
  readonly receipts: readonly PurchaseReceipt[];
  /** What each line still has without a warehouse; below zero = more than the invoice has. */
  readonly left: ReadonlyMap<number, number>;
  /** The boxes that aren't a quantity. */
  readonly invalid: ReadonlySet<string>;
}

export function boxKey(lineId: number, warehouseId: number): string {
  return `${lineId}:${warehouseId}`;
}

/** The whole invoice in one warehouse. */
export function wholeIn(lines: readonly ReceivingLine[], warehouseId: number): Boxes {
  return new Map(lines.map((line) => [boxKey(line.id, warehouseId), String(line.quantity)]));
}

/** Reads the boxes. Summed in thousandths, so 0.1 + 0.2 pieces is 0.3 (D124). */
export function readSplit(lines: readonly ReceivingLine[], warehouseIds: readonly number[], boxes: Boxes): Split {
  const receipts: PurchaseReceipt[] = [];
  const left = new Map<number, number>();
  const invalid = new Set<string>();
  for (const line of lines) {
    let rest = Math.round(line.quantity * 1000);
    for (const warehouseId of warehouseIds) {
      const key = boxKey(line.id, warehouseId);
      const quantity = countOf(boxes.get(key) ?? '');
      if (quantity === undefined) {
        invalid.add(key);
      } else if (quantity) {
        rest -= Math.round(quantity * 1000);
        receipts.push({ lineId: line.id, warehouseId, quantity });
      }
    }
    left.set(line.id, rest / 1000);
  }
  return { receipts, left, invalid };
}
