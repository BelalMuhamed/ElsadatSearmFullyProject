import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '../api/api-client';

/** One permission: an action on a screen (contract M1 §2.4). */
export interface CatalogPermission {
  readonly id: number;
  /** `View`, `Create`… — a key of `permissionActionLabels`. */
  readonly action: string;
  readonly code: string;
  /** One of the dangerous ones (▲). */
  readonly isSensitive: boolean;
  /** Held by everyone and never removed. */
  readonly isBaseline: boolean;
}

export interface CatalogScreen {
  readonly code: string;
  readonly name: string;
  readonly permissions: readonly CatalogPermission[];
}

export interface CatalogModule {
  readonly code: string;
  readonly name: string;
  readonly screens: readonly CatalogScreen[];
}

/** Everything that can be allowed in the system (`GET /api/permission-catalog`), in the interface language. */
export interface PermissionCatalog {
  /** The columns of the permission grid, in order. */
  readonly actions: readonly string[];
  readonly modules: readonly CatalogModule[];
}

/** The word for each action. */
export const permissionActionLabels: Readonly<Record<string, string>> = {
  View: $localize`:@@permission.view:عرض`,
  Create: $localize`:@@permission.create:إضافة`,
  Update: $localize`:@@permission.update:تعديل`,
  Delete: $localize`:@@permission.delete:حذف`,
  Confirm: $localize`:@@permission.confirm:تأكيد`,
  Approve: $localize`:@@permission.approve:موافقة`,
  Export: $localize`:@@permission.export:تصدير`,
  Print: $localize`:@@permission.print:طباعة`,
  Post: $localize`:@@permission.post:ترحيل`,
  Reverse: $localize`:@@permission.reverse:عكس`,
};

/** The word for an action; a new one the frontend doesn't know yet shows as the server wrote it. */
export function permissionActionLabel(action: string): string {
  return permissionActionLabels[action] ?? action;
}

/** «فواتير البيع · حذف» for each permission code, for texts that name permissions. */
export function permissionNames(catalog: PermissionCatalog): ReadonlyMap<string, string> {
  return new Map(
    catalog.modules.flatMap((module) =>
      module.screens.flatMap((screen) =>
        screen.permissions.map((permission) => [permission.code, `${screen.name} · ${permissionActionLabel(permission.action)}`] as const),
      ),
    ),
  );
}

@Injectable({ providedIn: 'root' })
export class PermissionCatalogService {
  private readonly api = inject(ApiClient);

  load(): Observable<PermissionCatalog> {
    return this.api.get<PermissionCatalog>('permission-catalog');
  }
}
