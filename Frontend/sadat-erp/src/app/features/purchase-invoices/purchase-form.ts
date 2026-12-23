import { cleanNumber } from '../../shared/text/numbers';
import { ComboboxOption } from '../../shared/ui/combobox/combobox';
import { IsoDay } from '../../shared/ui/date/days';
import { DiscountType, ImportedPurchaseLine, PurchaseInvoiceDetails, PurchaseProduct, SavePurchaseInvoice } from './purchase-invoices.models';

/** One line as it is typed: the numbers stay text until they are sent. */
export interface PurchaseLineForm {
  /** Tells the rows apart: the same product may be on two lines (D170). */
  key: number;
  productId: number;
  code: string;
  name: string;
  isActive: boolean;
  quantity: string;
  unitPrice: string;
  discountType: DiscountType;
  /** Empty = none. */
  discount: string;
}

/** Screen 23's form. */
export interface PurchaseForm {
  supplier: ComboboxOption | null;
  supplierInvoiceNumber: string;
  supplierInvoiceDate: IsoDay | null;
  lines: PurchaseLineForm[];
  discountType: DiscountType;
  discount: string;
  vatRate: string;
  note: string;
}

let nextKey = 0;

export function emptyPurchase(vatRate: number | null): PurchaseForm {
  return {
    supplier: null,
    supplierInvoiceNumber: '',
    supplierInvoiceDate: null,
    lines: [],
    discountType: 'Percent',
    discount: '',
    vatRate: text(vatRate),
    note: '',
  };
}

/** A product just picked: one piece, its price still to be written from the paper. */
export function newLine(product: PurchaseProduct): PurchaseLineForm {
  return {
    key: nextKey++,
    productId: product.id,
    code: product.code,
    name: product.name,
    isActive: true,
    quantity: '1',
    unitPrice: '',
    discountType: 'Percent',
    discount: '',
  };
}

export function importedLine(line: ImportedPurchaseLine): PurchaseLineForm {
  return {
    key: nextKey++,
    productId: line.productId,
    code: line.productCode,
    name: line.productName,
    isActive: true,
    quantity: text(line.quantity),
    unitPrice: text(line.unitPrice),
    discountType: 'Percent',
    discount: text(line.discountPercent),
  };
}

/** A saved draft in the form. */
export function toPurchaseForm(invoice: PurchaseInvoiceDetails): PurchaseForm {
  return {
    supplier: { id: invoice.supplier.id, label: invoice.supplier.name },
    supplierInvoiceNumber: invoice.supplierInvoiceNumber ?? '',
    supplierInvoiceDate: invoice.supplierInvoiceDate,
    lines: invoice.lines.map((line) => ({
      key: nextKey++,
      productId: line.productId,
      code: line.productCode,
      name: line.productName,
      isActive: line.productIsActive,
      quantity: text(line.quantity),
      unitPrice: text(line.unitPrice),
      discountType: line.discountType ?? 'Percent',
      discount: text(line.discountValue),
    })),
    discountType: invoice.discountType ?? 'Percent',
    discount: text(invoice.discountValue),
    vatRate: text(invoice.vatRate),
    note: invoice.note ?? '',
  };
}

/** The form as the server takes it. Its lines keep the form's order, so `lines[2]` is the third row. */
export function toPurchaseRequest(form: PurchaseForm): SavePurchaseInvoice {
  return {
    supplierId: form.supplier ? Number(form.supplier.id) : null,
    supplierInvoiceNumber: form.supplierInvoiceNumber.trim() || null,
    supplierInvoiceDate: form.supplierInvoiceDate,
    ...discountOf(form),
    vatRate: number(form.vatRate),
    note: form.note.trim() || null,
    lines: form.lines.map((line) => ({
      productId: line.productId,
      quantity: number(line.quantity),
      unitPrice: number(line.unitPrice),
      ...discountOf(line),
    })),
  };
}

/** The same content: what a line is sent as, not how it was typed («٥» and «5») nor its key. */
export function samePurchase(a: PurchaseForm | null, b: PurchaseForm | null): boolean {
  return JSON.stringify(a && contentOf(a)) === JSON.stringify(b && contentOf(b));
}

/** What is typed, digits unified; an invalid number still counts as a change. */
function contentOf(form: PurchaseForm): unknown {
  const discount = (value: { discountType: DiscountType; discount: string }) => {
    const typed = cleanNumber(value.discount);
    return typed ? [value.discountType, typed] : null;
  };
  return [
    form.supplier?.id ?? null,
    form.supplierInvoiceNumber.trim(),
    form.supplierInvoiceDate,
    discount(form),
    cleanNumber(form.vatRate),
    form.note.trim(),
    form.lines.map((line) => [line.productId, cleanNumber(line.quantity), cleanNumber(line.unitPrice), discount(line)]),
  ];
}

/** A type and a value go together; nothing or zero = no discount. */
function discountOf(value: { readonly discountType: DiscountType; readonly discount: string }): {
  readonly discountType: DiscountType | null;
  readonly discountValue: number | null;
} {
  const amount = number(value.discount);
  return amount ? { discountType: value.discountType, discountValue: amount } : { discountType: null, discountValue: null };
}

/** A line error from the server (`lines[2].unitPrice`): the row and its field; null for anything else. */
export function purchaseLineError(key: string): { readonly line: number; readonly field: 'quantity' | 'unitPrice' | 'discount' } | null {
  const match = /^lines\[(\d+)\]\.(quantity|unitPrice|discountType|discountValue)$/.exec(key);
  if (!match) {
    return null;
  }
  const field = match[2];
  return { line: Number(match[1]), field: field === 'quantity' || field === 'unitPrice' ? field : 'discount' };
}

const text = (value: number | null) => (value === null ? '' : String(value));

function number(typed: string): number | null {
  const clean = cleanNumber(typed);
  return clean && !Number.isNaN(Number(clean)) ? Number(clean) : null;
}
