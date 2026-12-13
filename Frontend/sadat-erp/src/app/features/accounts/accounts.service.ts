import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { Names } from '../../shared/forms/names';
import { AccountDetail, AccountTreeItem, CreatedAccount, NewAccount } from './accounts.models';

const accounts = 'accounts';

/** The API calls of «شجرة الحسابات», screen 39 (contract M3 §2.1). */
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
}
