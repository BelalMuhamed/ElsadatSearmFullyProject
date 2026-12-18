import { Signal, computed, inject, linkedSignal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, CanActivateFn, Params, Router } from '@angular/router';
import { ApiClient } from '../../core/api/api-client';
import { ApiError, PagedResult } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { DEFAULT_PAGE_SIZE, PAGE_SIZES } from '../ui/table/table.models';

/** What a list screen tells `createListQuery`. */
export interface ListQueryOptions<T = unknown, R = unknown> {
  /** The API path of the paged list, e.g. `sales/invoices`. */
  readonly path: string;
  /** The query keys this list filters by, e.g. `['search', 'status', 'customerId']`. */
  readonly filters: readonly string[];
  /** Where the page sits in the answer, when it isn't the answer itself (the stock matrix's `rows`). */
  readonly pageOf?: (result: R) => PagedResult<T>;
}

/**
 * A server list's state (D58): the filters, page and page size live in the URL query
 * (`/sales/invoices?status=confirmed&page=3`), so refresh, «رجوع» from a detail page and a shared
 * link all show the same result. Reading the URL loads the page through the API (`page`,
 * `pageSize` and the filters as query values, D23).
 *
 * While a new page loads the last one stays on screen (the table dims it).
 */
export interface ListQuery<T> {
  /** The rows of the current page (the last loaded page while the next one loads). */
  readonly items: Signal<readonly T[]>;
  /** All the rows that match the filters; null before the first answer. */
  readonly total: Signal<number | null>;
  readonly page: Signal<number>;
  readonly pageSize: Signal<number>;
  readonly loading: Signal<boolean>;
  readonly error: Signal<ApiError | null>;
  /** The filters in effect, without paging: what an export of «كل النتايج بالفلاتر دي» sends. */
  readonly filters: Signal<Readonly<Record<string, string>>>;
  /** One filter's value; '' when not set. */
  filter(key: string): string;
  /** Sets a filter (empty or null clears it) and goes back to page 1; resolves when the URL changed. */
  setFilter(key: string, value: string | null): Promise<boolean>;
  setPage(page: number): Promise<boolean>;
  /** Sets the page size (25 / 50 / 100) and goes back to page 1. */
  setPageSize(size: number): Promise<boolean>;
  /** Loads the same page again («حاول تاني», after a change). */
  reload(): void;
}

/** A `ListQuery` whose endpoint answers more than the page (`R`: the users list's tab counts). */
export interface ListQueryOf<T, R> extends ListQuery<T> {
  /** The whole last answer; null before the first one and after a failure. */
  readonly result: Signal<R | null>;
}

/**
 * Creates the state of a server list. Call it in a component's field initializer (it injects the
 * router and the API client):
 *
 * ```ts
 * protected readonly list = createListQuery<InvoiceRow>({ path: 'sales/invoices', filters: ['search', 'status'] });
 * ```
 */
export function createListQuery<T, R extends PagedResult<T> = PagedResult<T>>(options: ListQueryOptions): ListQueryOf<T, R>;
export function createListQuery<T, R>(options: ListQueryOptions<T, R> & Required<Pick<ListQueryOptions<T, R>, 'pageOf'>>): ListQueryOf<T, R>;
export function createListQuery<T, R>(options: ListQueryOptions<T, R>): ListQueryOf<T, R> {
  const router = inject(Router);
  const route = inject(ActivatedRoute);
  const api = inject(ApiClient);

  const query = toSignal(route.queryParamMap, { requireSync: true });

  const page = computed(() => positive(query().get('page')) ?? 1);
  const pageSize = computed(() => {
    const size = positive(query().get('pageSize'));
    return size !== null && PAGE_SIZES.includes(size) ? size : DEFAULT_PAGE_SIZE;
  });
  const filters = computed(
    () => {
      const values: Record<string, string> = {};
      for (const key of options.filters) {
        const value = query().get(key);
        if (value) {
          values[key] = value;
        }
      }
      return values as Readonly<Record<string, string>>;
    },
    { equal: sameValues },
  );

  const resource = rxResource({
    params: () => ({ ...filters(), page: page(), pageSize: pageSize() }),
    stream: ({ params }) => api.get<R>(options.path, params),
  });

  // Keep the last page on screen while the next one loads (the table reads `items` after every
  // answer, so the linked signal has it); an error clears it.
  const last = linkedSignal<R | undefined, R | null>({
    source: () => (resource.error() ? undefined : resource.value()),
    computation: (value, previous) => (resource.error() ? null : (value ?? previous?.value ?? null)),
  });

  // Only the overload without `pageOf` gets here without it, and there the answer is the page.
  const pageOf = options.pageOf ?? ((result: R) => result as unknown as PagedResult<T>);
  const shown = computed(() => {
    const result = last();
    return result ? pageOf(result) : null;
  });

  const navigate = (params: Params) =>
    router.navigate([], { relativeTo: route, queryParams: params, queryParamsHandling: 'merge', replaceUrl: true });

  return {
    result: last.asReadonly(),
    items: computed(() => shown()?.items ?? []),
    total: computed(() => shown()?.totalCount ?? null),
    page,
    pageSize,
    loading: resource.isLoading,
    error: computed(() => resourceError(resource.error())),
    filters,
    filter: (key) => filters()[key] ?? '',
    setFilter: (key, value) => navigate({ [key]: value || null, page: null }),
    setPage: (target) => navigate({ page: target > 1 ? target : null }),
    setPageSize: (size) => navigate({ pageSize: size === DEFAULT_PAGE_SIZE ? null : size, page: null }),
    reload: () => resource.reload(),
  };
}

/** A whole number above zero from the URL, or null. */
function positive(value: string | null): number | null {
  const parsed = Number(value);
  return value !== null && Number.isInteger(parsed) && parsed > 0 ? parsed : null;
}

function sameValues(a: Readonly<Record<string, string>>, b: Readonly<Record<string, string>>): boolean {
  const keys = Object.keys(a);
  return keys.length === Object.keys(b).length && keys.every((key) => a[key] === b[key]);
}

/**
 * A list's starting filters (screen 78 starts on the last 7 days): opening the page with no query
 * at all redirects to the same page with `defaults()`. Once there, clearing a filter keeps it
 * cleared (a query change doesn't run the guard again); the Sidebar link starts over.
 */
export function defaultFiltersGuard(defaults: () => Params): CanActivateFn {
  return (route, state) => {
    if (Object.keys(route.queryParams).length > 0) {
      return true;
    }
    const tree = inject(Router).parseUrl(state.url);
    tree.queryParams = defaults();
    return tree;
  };
}
