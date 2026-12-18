import { PagedResult } from '../../core/api/api.models';

/** A row of the products list (`GET /api/products`, contract M4 §2.1). */
export interface ProductListItem {
  readonly id: number;
  readonly code: string;
  /** In the interface language. */
  readonly name: string;
  readonly categoryName: string;
  readonly sellingPrice: number;
  readonly pointsPerUnit: number;
  /** Over every warehouse. */
  readonly totalQuantity: number;
  readonly isActive: boolean;
  readonly hasImage: boolean;
}

/** A quantity against the product's minimum (`StockLevels`). */
export type StockStatus = 'Out' | 'Critical' | 'Near' | 'Safe';

/** A warehouse card on the product file (screen 32). */
export interface ProductWarehouse {
  readonly warehouseId: number;
  readonly name: string;
  readonly quantity: number;
  readonly status: StockStatus;
  /** Null without `Inventory.Stock.ViewCost`, like `value`. */
  readonly avgCost: number | null;
  readonly value: number | null;
  /** The day its last movement emptied it (`yyyy-MM-dd`). */
  readonly outSince: string | null;
}

/** `GET /api/products/{id}`. */
export interface ProductDetails {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  readonly categoryId: number;
  readonly categoryName: string;
  readonly sellingPrice: number;
  readonly pointsPerUnit: number;
  /** 0 = no minimum. */
  readonly minStockPerWarehouse: number;
  readonly isActive: boolean;
  readonly hasImage: boolean;
  /** True once it moved or was invoiced: the code can't change (D133). */
  readonly codeLocked: boolean;
  /** The warehouses it is stocked in, the default one first. */
  readonly warehouses: readonly ProductWarehouse[];
}

/** What `POST` and `PUT /api/products` take. */
export interface SaveProduct {
  readonly nameAr: string;
  readonly nameEn: string | null;
  readonly code: string;
  readonly categoryId: number;
  readonly sellingPrice: number;
  readonly pointsPerUnit: number;
  readonly minStockPerWarehouse: number;
}

/** `GET /api/product-categories`. */
export interface ProductCategory {
  readonly id: number;
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  /** False = not offered for new products. */
  readonly isActive: boolean;
  /** Stopped products too; above zero it can't be deleted. */
  readonly productCount: number;
}

/** What a stock card line opens; `kind` is mapped to a route here (D78). */
export interface StockCardDocument {
  readonly kind: string;
  readonly id: number;
}

/** One movement on the stock card (contract M4 §2.5). */
export interface StockCardLine {
  readonly id: number;
  readonly occurredAt: string;
  readonly type: string;
  readonly typeLabel: string;
  readonly documentNumber: string;
  readonly document: StockCardDocument | null;
  readonly in: number | null;
  readonly out: number | null;
  readonly balance: number;
  readonly unitCost: number | null;
  readonly by: string | null;
}

/** `GET /api/stock/card`. */
export interface StockCard {
  readonly openingBalance: number;
  readonly closingBalance: number;
  readonly lines: PagedResult<StockCardLine>;
}

/** Server answers shown under a field instead of on top. */
export const ProductErrors = {
  codeTaken: 'Product.CodeTaken',
  codeInvalid: 'Product.InvalidCode',
  codeLocked: 'Product.CodeLocked',
  nameTaken: 'Product.NameTaken',
  categoryMissing: 'ProductCategory.NotFound',
  categoryStopped: 'ProductCategory.Inactive',
  categoryNameTaken: 'ProductCategory.NameTaken',
} as const;
