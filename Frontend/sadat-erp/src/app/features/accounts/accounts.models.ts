import { PagedResult } from '../../core/api/api.models';
import { Names } from '../../shared/forms/names';
import { IsoDay } from '../../shared/ui/date/days';

/** The five account types (`AccountTypes` on the server). */
export type AccountType = 'Assets' | 'Liabilities' | 'Equity' | 'Income' | 'Expenses';

/** Normal, treasury or bank (`AccountKind`, contract M3 §1.2). */
export type AccountKind = 'Normal' | 'Cash' | 'Bank';

/** The side an account grows on (contract M3 §1.5). */
export type AccountNature = 'Debit' | 'Credit';

/** One account in the flat tree (`GET /api/accounts/tree`, contract M3 §2.1); the screen nests them by `parentId`. */
export interface AccountTreeItem {
  readonly id: number;
  readonly parentId: number | null;
  /** Dotted, e.g. `1.1.4` (D9). */
  readonly code: string;
  /** In the interface language. */
  readonly name: string;
  readonly type: AccountType;
  /** 0 for the five roots. */
  readonly depth: number;
  readonly isLeaf: boolean;
  /** False = deactivated: shown faded, its balance still counts in its parent. */
  readonly isActive: boolean;
  /** Made by the system: shown with a lock. */
  readonly isSystem: boolean;
  readonly kind: AccountKind;
  /** Posted lines only, with every sub-account, in the account's natural direction. */
  readonly balance: number;
  /** False = shown only as the way to an account that matched the search. */
  readonly isMatch: boolean;
}

/** The party an account belongs to. */
export interface LinkedParty {
  readonly kind: 'Customer' | 'Supplier' | 'Representative';
  readonly id: string;
  readonly name: string;
}

/** An account's panel (`GET /api/accounts/{id}`); every `canX: false` comes with its reason. */
export interface AccountDetail extends Names {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly type: AccountType;
  readonly nature: AccountNature;
  readonly parentName: string | null;
  readonly kind: AccountKind;
  /** A sub-account added under it may be a treasury or a bank (D116). */
  readonly allowsCashOrBank: boolean;
  readonly isLeaf: boolean;
  readonly isActive: boolean;
  readonly isSystem: boolean;
  readonly balance: number;
  readonly childCount: number;
  /** Its sub-accounts are made with their customer, supplier or sales rep. */
  readonly childrenAreAutomatic: boolean;
  /** Why a system account is locked; null for a normal one. */
  readonly systemNote: string | null;
  readonly canAddChild: boolean;
  readonly addChildBlockedReason: string | null;
  readonly canDeactivate: boolean;
  readonly deactivateBlockedReason: string | null;
  readonly canActivate: boolean;
  readonly activateBlockedReason: string | null;
  readonly linkedParty: LinkedParty | null;
}

/** A new sub-account (`POST /api/accounts`); the code comes from the server. */
export interface NewAccount extends Names {
  readonly parentId: number;
  /** Only under «النقدية والبنوك» (D116); otherwise left out. */
  readonly kind?: AccountKind;
}

/** The account that was made. */
export interface CreatedAccount {
  readonly id: number;
  readonly code: string;
}

/** Server answers shown under the Arabic name instead of in a toast. */
export const AccountErrors = {
  nameTaken: 'Account.NameTaken',
} as const;

/** An account to pick (`GET /api/lookups/accounts`): active sub-accounts only, in code order, 50 at most. */
export interface AccountOption {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly kind: AccountKind;
  /** False: a parent that matched the search, shown locked above its accounts (D122). */
  readonly isPostable: boolean;
}

/** Which accounts a picker offers (`AccountLookupPurpose`). */
export type AccountLookupPurpose = 'Posting' | 'Payment' | 'Expense';

/** The account a statement is for. */
export interface StatementAccount {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly nature: AccountNature;
  /** False = a parent: the statement sums every account under it and each line names its own. */
  readonly isLeaf: boolean;
}

/** One posted line of a statement, with the running balance up to it (right on any page, C14). */
export interface StatementLine {
  readonly entryId: number;
  readonly entryNumber: string | null;
  readonly entryDate: IsoDay;
  readonly accountCode: string;
  readonly accountName: string;
  /** The line's own text, or the entry's. */
  readonly description: string | null;
  readonly sourceType: string | null;
  readonly sourceName: string | null;
  /** The document it opens (D78); `JournalEntry` for a manual entry. */
  readonly link: { readonly kind: string; readonly id: string };
  readonly debit: number;
  readonly credit: number;
  readonly balance: number;
}

/** «عرض الحركة» (`GET /api/accounts/{id}/statement`, contract M3 §2.2); balances in the account's natural direction. */
export interface AccountStatement {
  readonly account: StatementAccount;
  readonly from: IsoDay;
  readonly to: IsoDay;
  readonly openingBalance: number;
  readonly totalDebit: number;
  readonly totalCredit: number;
  readonly closingBalance: number;
  readonly lines: PagedResult<StatementLine>;
}
