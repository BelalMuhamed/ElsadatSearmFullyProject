import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { PagedResult } from '../../core/api/api.models';
import { PermissionHistoryItem, UserPermissions, UserPermissionsUpdate } from './user-permissions.models';
import { PermissionCategoryItem } from './users.models';

/** The API calls on one user and the lists around them (contract M1 §2.3, §2.5). */
@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly api = inject(ApiClient);

  /** The permission categories, for the filter and the category box (D89). */
  categories(): Observable<readonly PermissionCategoryItem[]> {
    return this.api.get<readonly PermissionCategoryItem[]>('permission-categories');
  }

  permissions(id: string): Observable<UserPermissions> {
    return this.api.get<UserPermissions>(`users/${id}/permissions`);
  }

  /** Replaces the user's exceptions; answers the user's permissions after it. */
  savePermissions(id: string, update: UserPermissionsUpdate): Observable<UserPermissions> {
    return this.api.put<UserPermissions>(`users/${id}/permissions`, update);
  }

  /** Moves the user to another category (D88); answers their permissions after it. */
  changeCategory(id: string, categoryId: number): Observable<UserPermissions> {
    return this.api.put<UserPermissions>(`users/${id}/category`, { categoryId });
  }

  permissionHistory(id: string, page: number, pageSize: number): Observable<PagedResult<PermissionHistoryItem>> {
    return this.api.get<PagedResult<PermissionHistoryItem>>(`users/${id}/permissions/history`, { page, pageSize });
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
