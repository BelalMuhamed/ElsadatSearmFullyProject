import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import { CreatedTransfer, QuantityLine, TransferBody, TransferDetails, TransferProduct, TransferRequestDetails } from './transfers.models';

const transfers = 'stock-transfers';

/** The API calls of screen 33 and the requests for other keepers' goods (contract M4 §2.6, D146). */
@Injectable({ providedIn: 'root' })
export class TransfersService {
  private readonly api = inject(ApiClient);

  get(id: number): Observable<TransferDetails> {
    return this.api.get<TransferDetails>(`${transfers}/${id}`);
  }

  /** Moves the goods at once; refused out of a warehouse someone else keeps. */
  create(body: TransferBody & { readonly note: string | null }): Observable<CreatedTransfer> {
    return this.api.post<CreatedTransfer>(transfers, body);
  }

  /** The printed slip (A4). */
  slip(id: number): Observable<DownloadedFile> {
    return this.api.download(`${transfers}/${id}/print`);
  }

  /** The products the warehouse holds; `includeId` answers that one too, even with nothing left. */
  products(warehouseId: number, search: string, includeId: number | null = null): Observable<readonly TransferProduct[]> {
    return this.api.get<readonly TransferProduct[]>('lookups/products', { purpose: 'Transfer', warehouseId, search, includeId });
  }

  // ---- Requests (D146–D148) ----------------------------------------------------------------------

  ask(body: TransferBody & { readonly reason: string }): Observable<number> {
    return this.api.post<number>(`${transfers}/requests`, body);
  }

  request(id: number): Observable<TransferRequestDetails> {
    return this.api.get<TransferRequestDetails>(`${transfers}/requests/${id}`);
  }

  /** Approves with these quantities, every product of the request with its own. */
  approve(id: number, lines: readonly QuantityLine[]): Observable<CreatedTransfer> {
    return this.api.post<CreatedTransfer>(`${transfers}/requests/${id}/approve`, { lines });
  }

  withdraw(approvalId: number): Observable<unknown> {
    return this.api.post(`approvals/${approvalId}/withdraw`);
  }
}
