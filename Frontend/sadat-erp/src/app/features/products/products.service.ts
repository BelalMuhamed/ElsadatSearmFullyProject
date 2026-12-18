import { Injectable, inject } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { ApiClient, DownloadedFile, QueryParams } from '../../core/api/api-client';
import { Names } from '../../shared/forms/names';
import { ImportPreview, ImportResult } from '../../shared/import';
import { ProductImages } from '../../shared/products/product-images';
import { ProductCategory, ProductDetails, SaveProduct, StockCard } from './products.models';

const products = 'products';
const categories = 'product-categories';

/** The API calls of screens 31 and 32 (contract M4 §2.1, §2.2, §2.5). */
@Injectable({ providedIn: 'root' })
export class ProductsService {
  private readonly api = inject(ApiClient);
  private readonly images = inject(ProductImages);

  get(id: number): Observable<ProductDetails> {
    return this.api.get<ProductDetails>(`${products}/${id}`);
  }

  /** Answers the new product's id. */
  add(body: SaveProduct): Observable<number> {
    return this.api.post<{ id: number }>(products, body).pipe(map(({ id }) => id));
  }

  /** Answers the product's id, like `add`. */
  update(id: number, body: SaveProduct): Observable<number> {
    return this.api.put(`${products}/${id}`, body).pipe(map(() => id));
  }

  /** Stops a product (it leaves the new choices) or brings it back. */
  setActive(id: number, active: boolean): Observable<unknown> {
    return this.api.post(`${products}/${id}/${active ? 'activate' : 'deactivate'}`);
  }

  setImage(id: number, image: File): Observable<unknown> {
    return this.api.put(`${products}/${id}/image`, upload(image)).pipe(tap(() => this.images.changed(id)));
  }

  removeImage(id: number): Observable<unknown> {
    return this.api.delete(`${products}/${id}/image`).pipe(tap(() => this.images.changed(id)));
  }

  // ---- Categories ------------------------------------------------------------------------------

  /** Every category, stopped ones too, by name. */
  categories(): Observable<readonly ProductCategory[]> {
    return this.api.get<readonly ProductCategory[]>(categories);
  }

  addCategory(names: Names): Observable<unknown> {
    return this.api.post(categories, names);
  }

  updateCategory(id: number, names: Names): Observable<unknown> {
    return this.api.put(`${categories}/${id}`, names);
  }

  setCategoryActive(id: number, active: boolean): Observable<unknown> {
    return this.api.post(`${categories}/${id}/${active ? 'activate' : 'deactivate'}`);
  }

  removeCategory(id: number): Observable<unknown> {
    return this.api.delete(`${categories}/${id}`);
  }

  // ---- Stock card ------------------------------------------------------------------------------

  card(query: QueryParams): Observable<StockCard> {
    return this.api.get<StockCard>('stock/card', query);
  }

  printCard(query: QueryParams): Observable<DownloadedFile> {
    return this.api.download('stock/card/print', query);
  }

  // ---- Import (adds only; a category must exist, D131) -------------------------------------------

  importTemplate(): Observable<DownloadedFile> {
    return this.api.download(`${products}/import/template`);
  }

  /** Reads the file; nothing is saved (D61). */
  importPreview(file: File): Observable<ImportPreview> {
    return this.api.post<ImportPreview>(`${products}/import/preview`, upload(file));
  }

  /** Adds the file's valid rows (D62). */
  importFile(file: File): Observable<ImportResult> {
    return this.api.post<ImportResult>(`${products}/import`, upload(file));
  }

  /** The file's rows with errors, each with why. */
  importErrors(file: File): Observable<DownloadedFile> {
    return this.api.downloadPost(`${products}/import/errors`, upload(file));
  }
}

function upload(file: File): FormData {
  const body = new FormData();
  body.append('file', file, file.name);
  return body;
}
