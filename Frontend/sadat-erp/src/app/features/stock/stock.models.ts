import { PagedResult } from '../../core/api/api.models';

/** A quantity against the minimum (`StockLevel`); `NotStocked` = the warehouse never held it. */
export type MatrixStatus = 'Out' | 'Critical' | 'Near' | 'Safe' | 'NotStocked';

/** What a row's total suggests: move stock between warehouses, or buy. */
export type MatrixHint = 'Misdistributed' | 'NeedsPurchase';

export interface MatrixCell {
  readonly warehouseId: number;
  /** Null when the warehouse doesn't stock it. */
  readonly quantity: number | null;
  readonly status: MatrixStatus;
}

export interface MatrixTotal {
  readonly quantity: number | null;
  /** The minimum × the warehouses that stock it. */
  readonly minTotal: number;
  readonly status: MatrixStatus;
  readonly hint: MatrixHint | null;
  /** With `Misdistributed`: the warehouses that need a transfer. */
  readonly hintWarehouses: readonly string[];
}

/** One product of the matrix. */
export interface MatrixRow {
  readonly productId: number;
  readonly name: string;
  readonly code: string;
  /** 0 = no minimum. */
  readonly minStockPerWarehouse: number;
  /** One per warehouse, in the columns' order. */
  readonly cells: readonly MatrixCell[];
  readonly total: MatrixTotal;
}

/** `GET /api/stock/matrix` (contract M4 §2.4). */
export interface StockMatrix {
  /** The columns, the default warehouse first. */
  readonly warehouses: readonly { readonly id: number; readonly name: string }[];
  /** Over the whole result, not the page. */
  readonly summary: { readonly productCount: number; readonly warehouseCount: number; readonly attentionCells: number };
  readonly rows: PagedResult<MatrixRow>;
}
