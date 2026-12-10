import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { PermissionCategoryItem } from './users.models';

/** The API calls on one user and the lists around them (contract M1 §2.3, §2.5). */
@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly api = inject(ApiClient);

  /** The permission categories, for the filter and the category box (D89). */
  categories(): Observable<readonly PermissionCategoryItem[]> {
    return this.api.get<readonly PermissionCategoryItem[]>('permission-categories');
  }

  suspend(id: string, reason: string): Observable<unknown> {
    return this.api.post(`users/${id}/suspend`, { reason });
  }

  reactivate(id: string): Observable<unknown> {
    return this.api.post(`users/${id}/reactivate`);
  }

  revokeSessions(id: string): Observable<unknown> {
    return this.api.post(`users/${id}/revoke-sessions`);
  }

  /** A new temporary password; the only time anyone sees it (D66). */
  temporaryPassword(id: string): Observable<string> {
    return this.api.post<{ temporaryPassword: string }>(`users/${id}/temporary-password`).pipe(map((data) => data.temporaryPassword));
  }
}
