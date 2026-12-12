import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { ChangeLogFilterChoices } from './change-log.models';

/** The change log's API besides the paged list, which `createListQuery` reads (contract M2 §2.6). */
@Injectable({ providedIn: 'root' })
export class ChangeLogService {
  private readonly api = inject(ApiClient);

  /** The people and screens to filter by. */
  filters(): Observable<ChangeLogFilterChoices> {
    return this.api.get<ChangeLogFilterChoices>('change-log/filters');
  }
}
