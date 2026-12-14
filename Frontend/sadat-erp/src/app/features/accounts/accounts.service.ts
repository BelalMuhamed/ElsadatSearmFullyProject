import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import { Names } from '../../shared/forms/names';
import {
  AccountDetail,
  AccountLookupPurpose,
  AccountOption,
  AccountStatement,
  AccountTreeItem,
  CreatedAccount,
  NewAccount,
} from './accounts.models';

const accounts = 'accounts';

/** The API calls of «شجرة الحسابات», screen 39, its statement and the account pickers (contract M3 §2.1, §2.2, §2.4). */
@Injectable({ providedIn: 'root' })
export class AccountsService {
  private readonly api = inject(ApiClient);

  /** Every account, flat, in code order; with `search`, the matches and the accounts on their way. */
  tree(search?: string | null): Observable<readonly AccountTreeItem[]> {
    return this.api.get<readonly AccountTreeItem[]>(`${accounts}/tree`, { search: search || null });
  }

  detail(id: number): Observable<AccountDetail> {
    return this.api.get<AccountDetail>(`${accounts}/${id}`);
  }

  add(body: NewAccount): Observable<CreatedAccount> {
    return this.api.post<CreatedAccount>(accounts, body);
  }

  /** The names only: the code, parent and kind never change. */
  rename(id: number, body: Names): Observable<unknown> {
    return this.api.put(`${accounts}/${id}`, body);
  }

  /** Stops an account (no new entries on it, not offered in choices) or brings it back. */
  setActive(id: number, active: boolean): Observable<unknown> {
    return this.api.post(`${accounts}/${id}/${active ? 'activate' : 'deactivate'}`);
  }

  /**
   * The accounts to pick for `purpose` whose code or name holds `search` (50 at most);
   * `includeId` adds the one already chosen even when it is stopped.
   */
  lookup(purpose: AccountLookupPurpose, search: string | null, includeId?: number | null): Observable<readonly AccountOption[]> {
    return this.api.get<readonly AccountOption[]>('lookups/accounts', { purpose, search, includeId });
  }

  /** One page of an account's posted lines between `from` and `to` (the current month when left out). */
  statement(id: number, query: { readonly from?: string; readonly to?: string; readonly page: number; readonly pageSize: number }): Observable<AccountStatement> {
    return this.api.get<AccountStatement>(`${accounts}/${id}/statement`, query);
  }

  /** The statement as an A4 PDF (contract M3 §2.2). */
  printStatement(id: number, query: { readonly from?: string; readonly to?: string }): Observable<DownloadedFile> {
    return this.api.download(`${accounts}/${id}/statement/print`, query);
  }
}
