import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { Names } from '../../shared/forms/names';
import { Department } from './departments.models';

const departments = 'departments';

/** The API calls of «الموارد البشرية ← الأقسام» (contract M2 §2.4, D100). */
@Injectable({ providedIn: 'root' })
export class DepartmentsService {
  private readonly api = inject(ApiClient);

  /** Every department, stopped ones too. */
  list(): Observable<readonly Department[]> {
    return this.api.get<readonly Department[]>(departments);
  }

  /** Answers the new department's id. */
  add(body: Names): Observable<number> {
    return this.api.post<{ id: number }>(departments, body).pipe(map(({ id }) => id));
  }

  update(id: number, body: Names): Observable<unknown> {
    return this.api.put(`${departments}/${id}`, body);
  }

  /** Stops a department (not offered in new choices) or brings it back. */
  setActive(id: number, active: boolean): Observable<unknown> {
    return this.api.post(`${departments}/${id}/${active ? 'activate' : 'deactivate'}`);
  }

  remove(id: number): Observable<unknown> {
    return this.api.delete(`${departments}/${id}`);
  }
}
