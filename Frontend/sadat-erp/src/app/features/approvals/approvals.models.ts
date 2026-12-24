import { Tone } from '../../shared/ui/tones';

/** The server's `ApprovalType`; each gets its rows with its module (D42). */
export const approvalType = {
  salesInvoiceCancel: 1,
  purchaseInvoiceCancel: 2,
  pointsToPlumber: 3,
  treasuryConfirmation: 4,
  leave: 5,
  loan: 6,
  permissionRequest: 7,
  passwordReset: 8,
  stockTransfer: 9,
  purchaseReturnCancel: 10,
} as const;

/** The server's `ApprovalStatus`, those a list shows. */
export const approvalStatus = { pending: 1, approved: 2, rejected: 3 } as const;

/** A tab: the server's `ApprovalGroup`, as it is in the URL. */
export type ApprovalGroup = 'InvoiceCancellations' | 'PointsTransfers' | 'TreasuryConfirmations' | 'LeavesAndLoans' | 'Access' | 'StockTransfers';

/** The tabs in the screen's order; `id` is the group's number in the answers. */
export const approvalGroups: readonly { readonly id: number; readonly value: ApprovalGroup; readonly label: string }[] = [
  { id: 1, value: 'InvoiceCancellations', label: $localize`:@@approvals.group.invoices:إلغاء فواتير` },
  { id: 2, value: 'PointsTransfers', label: $localize`:@@approvals.group.points:تحويل نقاط` },
  { id: 3, value: 'TreasuryConfirmations', label: $localize`:@@approvals.group.treasury:تأكيدات الخزنة` },
  { id: 4, value: 'LeavesAndLoans', label: $localize`:@@approvals.group.leaves:إجازات وقروض` },
  { id: 5, value: 'Access', label: $localize`:@@approvals.group.access:صلاحيات وكلمات مرور` },
  { id: 6, value: 'StockTransfers', label: $localize`:@@approvals.group.stock:تحويل بضاعة` },
];

/** How a type's rows look: the chip, and what its approve button says. */
export interface ApprovalTypeLook {
  readonly label: string;
  readonly tone: Tone;
  readonly approve: string;
}

const approve = $localize`:@@approvals.approve:موافقة`;
const cancelInvoice: ApprovalTypeLook = { label: $localize`:@@approvals.type.cancel:طلب إلغاء`, tone: 'warn', approve };

export const approvalTypeLooks: Readonly<Record<number, ApprovalTypeLook>> = {
  [approvalType.salesInvoiceCancel]: cancelInvoice,
  [approvalType.purchaseInvoiceCancel]: cancelInvoice,
  [approvalType.purchaseReturnCancel]: cancelInvoice,
  [approvalType.pointsToPlumber]: { label: $localize`:@@approvals.type.points:تحويل نقاط`, tone: 'pts', approve },
  [approvalType.treasuryConfirmation]: {
    label: $localize`:@@approvals.type.treasury:تأكيد خزنة`,
    tone: 'info',
    approve: $localize`:@@approvals.confirm:تأكيد`,
  },
  [approvalType.leave]: { label: $localize`:@@approvals.type.leave:إجازة`, tone: 'neu', approve },
  [approvalType.loan]: { label: $localize`:@@approvals.type.loan:قرض`, tone: 'neu', approve },
  [approvalType.permissionRequest]: {
    label: $localize`:@@approvals.type.permission:طلب صلاحية`,
    tone: 'neu',
    approve: $localize`:@@approvals.grant:اديله الصلاحية`,
  },
  [approvalType.passwordReset]: { label: $localize`:@@approvals.type.password:كلمة مرور`, tone: 'info', approve },
  [approvalType.stockTransfer]: {
    label: $localize`:@@approvals.group.stock:تحويل بضاعة`,
    tone: 'info',
    approve: $localize`:@@approvals.reviewTransfer:راجع ووافق`,
  },
};

/** A request (contract M1 §2.6.1). The decision's fields are null while it waits. */
export interface ApprovalItem {
  readonly id: number;
  readonly type: number;
  readonly group: number;
  /** The module's row it is about, e.g. the transfer request. */
  readonly subjectId: number | null;
  readonly title: string;
  readonly details: string | null;
  /** Why it can't be approved now. */
  readonly blockedReason: string | null;
  readonly reason: string;
  /** Null when the system opened it (a forgotten password). */
  readonly requestedById: string | null;
  readonly requestedByName: string | null;
  readonly requestedAt: string;
  /** Waiting for more than 24 hours. */
  readonly isOverdue: boolean;
  readonly link: { readonly kind: string; readonly id: string; readonly name: string } | null;
  readonly isSensitive: boolean;
  readonly status: number;
  readonly decidedByName: string | null;
  readonly decidedAt: string | null;
  readonly decisionReason: string | null;
}

/** `GET /api/approvals/summary`: every type I decide, zero when nothing waits. */
export interface ApprovalSummary {
  readonly total: number;
  readonly overdue: number;
  readonly byType: readonly { readonly type: number; readonly group: number; readonly count: number }[];
}

/** What happened to one request of a bulk approve. */
export interface BulkApproveResult {
  readonly id: number;
  readonly succeeded: boolean;
  readonly message: string | null;
}

/** The longest rejection reason the server takes. */
export const reasonMaxLength = 500;
