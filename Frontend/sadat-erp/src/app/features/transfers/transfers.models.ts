/** A row of the transfers list, newest first (contract M4 §2.6). */
export interface TransferRow {
  readonly id: number;
  /** `TR-0094`. */
  readonly number: string;
  readonly date: string;
  readonly fromName: string;
  readonly toName: string;
  readonly reason: TransferReason;
  readonly itemCount: number;
  readonly totalQuantity: number;
  readonly createdBy: string | null;
}

/** Someone moved goods, or a warehouse was closed and everything in it moved. */
export type TransferReason = 'Normal' | 'WarehouseClosing';

export interface TransferLine {
  readonly productId: number;
  readonly code: string;
  readonly name: string;
  readonly quantity: number;
  /** Null without `Inventory.Stock.ViewCost`. */
  readonly unitCost: number | null;
}

/** A transfer with its lines. */
export interface TransferDetails {
  readonly id: number;
  readonly number: string;
  readonly date: string;
  readonly fromName: string;
  readonly toName: string;
  readonly reason: TransferReason;
  readonly note: string | null;
  readonly totalQuantity: number;
  readonly createdBy: string | null;
  readonly lines: readonly TransferLine[];
}

/** A transfer just made. */
export interface CreatedTransfer {
  readonly id: number;
  readonly number: string;
}

export interface QuantityLine {
  readonly productId: number;
  readonly quantity: number;
}

/** What moving goods and asking for them have in common. */
export interface TransferBody {
  readonly fromWarehouseId: number;
  readonly toWarehouseId: number;
  readonly lines: readonly QuantityLine[];
}

/** A product in the source warehouse (`GET /api/lookups/products?purpose=Transfer`). */
export interface TransferProduct {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  /** An inactive one still shows while it has stock, but can't be transferred. */
  readonly isActive: boolean;
  readonly available: number | null;
}

/** Where a request stands: the server's `ApprovalStatus`. */
export const requestStatus = { pending: 1, approved: 2, rejected: 3, withdrawn: 4 } as const;

/** A row of «طلباتي» (D146). */
export interface TransferRequestRow {
  readonly id: number;
  /** Its id in the approvals center. */
  readonly approvalId: number;
  readonly requestedAt: string;
  readonly fromName: string;
  readonly toName: string;
  readonly itemCount: number;
  readonly totalQuantity: number;
  /** What was let go; null unless approved. */
  readonly approvedQuantity: number | null;
  readonly status: number;
  readonly decidedByName: string | null;
  readonly decidedAt: string | null;
  readonly decisionReason: string | null;
  readonly transferId: number | null;
  readonly transferNumber: string | null;
}

export interface TransferRequestLine {
  readonly productId: number;
  readonly code: string;
  readonly name: string;
  readonly quantity: number;
  /** What the source holds now. */
  readonly available: number;
  readonly approvedQuantity: number | null;
}

/** A request with its lines, for its requester and whoever decides it. */
export interface TransferRequestDetails {
  readonly id: number;
  readonly approvalId: number;
  readonly requestedAt: string;
  readonly requestedByName: string | null;
  readonly fromName: string;
  readonly toName: string;
  readonly reason: string;
  readonly status: number;
  readonly decidedByName: string | null;
  readonly decidedAt: string | null;
  readonly decisionReason: string | null;
  readonly transferId: number | null;
  readonly transferNumber: string | null;
  readonly canDecide: boolean;
  /** Why nothing of it can be approved now, in the interface language. */
  readonly blockedReason: string | null;
  readonly lines: readonly TransferRequestLine[];
}

/** The longest note or reason the server takes. */
export const noteMaxLength = 500;
