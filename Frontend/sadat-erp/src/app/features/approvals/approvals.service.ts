import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { ApprovalSummary, BulkApproveResult } from './approvals.models';

/** The approvals center's calls (contract M1 §2.6.1); the list itself goes through `createListQuery`. */
@Injectable({ providedIn: 'root' })
export class ApprovalsService {
  private readonly api = inject(ApiClient);

  summary(): Observable<ApprovalSummary> {
    return this.api.get<ApprovalSummary>('approvals/summary');
  }

  approve(id: number): Observable<unknown> {
    return this.api.post(`approvals/${id}/approve`);
  }

  reject(id: number, reason: string): Observable<unknown> {
    return this.api.post(`approvals/${id}/reject`, { reason });
  }

  /** Several requests of one type; each succeeds or fails on its own (D41). */
  approveBulk(type: number, ids: readonly number[]): Observable<readonly BulkApproveResult[]> {
    return this.api.post<readonly BulkApproveResult[]>('approvals/approve-bulk', { type, ids });
  }
}
