import { PurchaseInvoiceActions, PurchaseInvoiceDetails, PurchaseInvoiceLine } from './purchase-invoices.models';

/** Test data of the invoice pages' specs; no screen imports it. */

export const allowed: PurchaseInvoiceActions = {
  canEdit: true,
  editBlockedReason: null,
  canDelete: true,
  deleteBlockedReason: null,
  canConfirm: true,
  confirmBlockedReason: null,
  canCancel: false,
  cancelBlockedReason: 'الفاتورة دي مش مؤكدة',
  canRequestCancel: false,
  requestCancelBlockedReason: 'الفاتورة دي مش مؤكدة',
};

export function purchaseLine(id: number, productId: number, quantity: number, more: Partial<PurchaseInvoiceLine> = {}): PurchaseInvoiceLine {
  return {
    id,
    productId,
    productCode: `MX-${productId}`,
    productName: `منتج ${productId}`,
    productIsActive: true,
    quantity,
    unitPrice: 310,
    discountType: null,
    discountValue: null,
    discountAmount: 0,
    lineTotal: quantity * 310,
    receipts: [],
    ...more,
  };
}

/** A draft of two products. */
export function purchaseDraft(more: Partial<PurchaseInvoiceDetails> = {}): PurchaseInvoiceDetails {
  return {
    id: 40,
    number: null,
    supplier: { id: 3, name: 'مصنع الشرق', phone: '0223456789', isActive: true },
    supplierInvoiceNumber: '7712',
    supplierInvoiceDate: '2026-12-10',
    date: '2026-12-10',
    status: 'Draft',
    discountType: null,
    discountValue: null,
    vatRate: 14,
    linesTotal: 34100,
    discountAmount: 0,
    vatAmount: 4774,
    totalAmount: 38874,
    note: null,
    cancelReason: null,
    cancelPending: null,
    lines: [purchaseLine(71, 11, 100), purchaseLine(72, 12, 10)],
    entries: [],
    timeline: [{ event: 'Created', at: '2026-12-10T08:00:00Z', by: 'منى', note: null }],
    actions: allowed,
    rowVersion: 'AAAA',
    ...more,
  };
}
