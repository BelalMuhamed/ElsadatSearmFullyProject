import { PagedResult } from '../../core/api/api.models';

/** A row of the suppliers list (`GET /api/suppliers`, contract M5 §2.2). */
export interface SupplierListItem {
  readonly id: number;
  readonly name: string;
  readonly phone: string;
  readonly cityName: string | null;
  /** Above zero we owe them («علينا»), below it they owe us («لينا»); null without `Purchases.Suppliers.ViewBalance`. */
  readonly balance: number | null;
  readonly isActive: boolean;
}

/** The list's answer: the page, and a summary over every supplier whatever the filters. */
export interface SupplierList {
  readonly suppliers: PagedResult<SupplierListItem>;
  readonly summary: {
    readonly supplierCount: number;
    /** What we owe; a supplier who owes us isn't subtracted. Null without the balance permission. */
    readonly totalPayable: number | null;
  };
}

/** `GET /api/suppliers/{id}` (screen 29). */
export interface SupplierDetails {
  readonly id: number;
  readonly name: string;
  readonly phone: string;
  readonly governorateId: number | null;
  readonly governorateName: string | null;
  readonly cityId: number | null;
  readonly cityName: string | null;
  readonly address: string | null;
  readonly balance: number | null;
  readonly isActive: boolean;
  readonly createdAt: string;
  readonly createdBy: string | null;
}

/** What `POST` and `PUT /api/suppliers` take. */
export interface SaveSupplier {
  readonly name: string;
  readonly phone: string;
  readonly cityId: number | null;
  readonly address: string | null;
}

/** The supplier who already has a phone. */
export interface SupplierPhoneOwner {
  readonly name: string;
  readonly supplierId: number;
}

/** Server answers shown under the phone instead of on top. */
export const SupplierErrors = {
  phoneTaken: 'Supplier.PhoneTaken',
  phoneInvalid: 'Party.InvalidSupplierPhone',
} as const;
