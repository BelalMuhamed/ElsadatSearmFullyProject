import { Names } from '../../shared/forms/names';
import { ImportResult } from '../../shared/import';

/** Working, frozen by a running count, or inactive (`WarehouseStatus`). */
export type WarehouseStatus = 'Active' | 'Counting' | 'Inactive';

/** A warehouse card on screen 35 (`GET /api/warehouses`, contract M4 §2.3). */
export interface Warehouse {
  readonly id: number;
  /** In the interface language. */
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  readonly isDefault: boolean;
  readonly status: WarehouseStatus;
  /** All with the same rights (D150); may be empty. */
  readonly keepers: readonly { readonly id: string; readonly name: string }[];
  /** Products with a quantity above zero. */
  readonly productCount: number;
  /** At cost; null without `Inventory.Stock.ViewCost`. */
  readonly totalValue: number | null;
  readonly runningCountId: number | null;
  readonly canDeactivate: boolean;
  /** Why not, in the interface language. */
  readonly deactivateBlockedReason: string | null;
}

/** What `POST` and `PUT /api/warehouses` take. */
export interface SaveWarehouse extends Names {
  readonly keeperUserIds: readonly string[];
  readonly isDefault: boolean;
}

/** What deactivating would move, and where it can go. */
export interface DeactivatePreview {
  readonly itemCount: number;
  readonly totalQuantity: number;
  /** Null without `Inventory.Stock.ViewCost`. */
  readonly totalValue: number | null;
  readonly keeperNames: readonly string[];
  /** The default warehouse first. */
  readonly targets: readonly { readonly id: number; readonly name: string }[];
}

/** The transfer that emptied the warehouse; nulls when it was empty. */
export interface DeactivatedWarehouse {
  readonly transferId: number | null;
  readonly transferNumber: string | null;
}

/** A warehouse in a picker or filter (`GET /api/lookups/warehouses`). */
export interface WarehouseLookup {
  readonly id: number;
  readonly name: string;
  readonly isDefault: boolean;
  /** The signed-in user keeps it. */
  readonly isMine: boolean;
  readonly status: WarehouseStatus;
}

/** A user who can keep a warehouse (`GET /api/lookups/users?purpose=Keeper`). */
export interface KeeperLookup {
  readonly id: string;
  readonly name: string;
  readonly categoryName: string | null;
}

/** The opening stock's answer: the rows, and the one journal entry they made (null when all cost zero). */
export interface OpeningStockResult extends ImportResult {
  readonly journalEntryNumber: string | null;
}

/** Server answers shown under a field instead of on top. */
export const WarehouseErrors = {
  nameTaken: 'Warehouse.NameTaken',
  invalidKeeper: 'Warehouse.InvalidKeeper',
} as const;
