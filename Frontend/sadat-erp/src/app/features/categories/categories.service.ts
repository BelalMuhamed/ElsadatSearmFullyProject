import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { CategoryDetails, CategoryListItem, CategorySave } from './categories.models';

const path = 'permission-categories';

/** The API calls on the permission categories (contract M1 §2.5). */
@Injectable({ providedIn: 'root' })
export class CategoriesService {
  private readonly api = inject(ApiClient);

  list(): Observable<readonly CategoryListItem[]> {
    return this.api.get<readonly CategoryListItem[]>(path);
  }

  get(id: number): Observable<CategoryDetails> {
    return this.api.get<CategoryDetails>(`${path}/${id}`);
  }

  /** Answers the new category's id. */
  create(category: CategorySave): Observable<number> {
    return this.api.post<{ id: number }>(path, category).pipe(map(({ id }) => id));
  }

  /** Saves `category` over the version that was read. */
  update(id: number, category: CategorySave, rowVersion: string): Observable<unknown> {
    return this.api.put(`${path}/${id}`, { ...category, rowVersion });
  }

  remove(id: number): Observable<unknown> {
    return this.api.delete(`${path}/${id}`);
  }
}
