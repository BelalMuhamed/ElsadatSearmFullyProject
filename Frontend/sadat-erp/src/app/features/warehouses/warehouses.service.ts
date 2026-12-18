import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import { ImportPreview } from '../../shared/import';
import {
  DeactivatePreview,
  DeactivatedWarehouse,
  KeeperLookup,
  OpeningStockResult,
  SaveWarehouse,
  Warehouse,
  WarehouseLookup,
} from './warehouses.models';

const warehouses = 'warehouses';

/** The API calls of screen 35 (contract M4 §2.3) and the warehouse pickers (§2.8). */
@Injectable({ providedIn: 'root' })
export class WarehousesService {
  private readonly api = inject(ApiClient);

  /** The default first, then by name. */
  list(includeInactive: boolean): Observable<readonly Warehouse[]> {
    return this.api.get<readonly Warehouse[]>(warehouses, { includeInactive });
  }

  add(body: SaveWarehouse): Observable<unknown> {
    return this.api.post(warehouses, body);
  }

  update(id: number, body: SaveWarehouse): Observable<unknown> {
    return this.api.put(`${warehouses}/${id}`, body);
  }

  deactivatePreview(id: number): Observable<DeactivatePreview> {
    return this.api.get<DeactivatePreview>(`${warehouses}/${id}/deactivate-preview`);
  }

  /** Moves everything to the target in one transfer, then deactivates it. */
  deactivate(id: number, targetWarehouseId: number | null): Observable<DeactivatedWarehouse> {
    return this.api.post<DeactivatedWarehouse>(`${warehouses}/${id}/deactivate`, { targetWarehouseId });
  }

  activate(id: number): Observable<unknown> {
    return this.api.post(`${warehouses}/${id}/activate`);
  }

  /** The slip of the transfer that emptied a warehouse. */
  transferSlip(transferId: number): Observable<DownloadedFile> {
    return this.api.download(`stock-transfers/${transferId}/print`);
  }

  // ---- Pickers ---------------------------------------------------------------------------------

  /** Every warehouse, the inactive ones too. */
  lookup(): Observable<readonly WarehouseLookup[]> {
    return this.api.get<readonly WarehouseLookup[]>('lookups/warehouses', { purpose: 'Any' });
  }

  keepers(search: string): Observable<readonly KeeperLookup[]> {
    return this.api.get<readonly KeeperLookup[]>('lookups/users', { purpose: 'Keeper', search });
  }

  // ---- Opening stock (D125) ----------------------------------------------------------------------

  openingTemplate(id: number): Observable<DownloadedFile> {
    return this.api.download(`${warehouses}/${id}/opening-stock/template`);
  }

  /** Reads the file; nothing is saved (D61). */
  openingPreview(id: number, file: File): Observable<ImportPreview> {
    return this.api.post<ImportPreview>(`${warehouses}/${id}/opening-stock/preview`, upload(file));
  }

  /** Adds the valid rows and one journal entry. */
  openingImport(id: number, file: File): Observable<OpeningStockResult> {
    return this.api.post<OpeningStockResult>(`${warehouses}/${id}/opening-stock`, upload(file));
  }

  openingErrors(id: number, file: File): Observable<DownloadedFile> {
    return this.api.downloadPost(`${warehouses}/${id}/opening-stock/errors`, upload(file));
  }
}

function upload(file: File): FormData {
  const body = new FormData();
  body.append('file', file, file.name);
  return body;
}
