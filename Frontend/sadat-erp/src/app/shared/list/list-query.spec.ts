import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { PagedResult } from '../../core/api/api.models';
import { createListQuery } from './list-query';

interface Row {
  readonly id: number;
}

@Component({ template: '', changeDetection: ChangeDetectionStrategy.OnPush })
class ListHost {
  readonly list = createListQuery<Row>({ path: 'sales/invoices', filters: ['search', 'status'] });
}

const pageOf = (items: Row[], page: number, totalCount: number): { isSuccess: true; data: PagedResult<Row> } => ({
  isSuccess: true,
  data: { items, page, pageSize: 25, totalCount, totalPages: Math.ceil(totalCount / 25) },
});

describe('createListQuery (D58)', () => {
  async function open(url: string) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'sales/invoices', component: ListHost }]),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    const harness = await RouterTestingHarness.create();
    const host = await harness.navigateByUrl(url, ListHost);
    const http = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    return { harness, list: host.list, http, router };
  }

  it('reads the filters and the page from the URL and loads that page', async () => {
    const { harness, list, http } = await open('/sales/invoices?status=confirmed&page=2&other=x');
    harness.detectChanges();

    const request = http.expectOne((r) => r.url === '/api/sales/invoices');
    expect(request.request.params.get('status')).toBe('confirmed');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('25');
    expect(request.request.params.has('other')).toBe(false);
    expect(list.loading()).toBe(true);

    request.flush(pageOf([{ id: 1 }, { id: 2 }], 2, 142));
    await harness.fixture.whenStable();
    expect(list.items()).toEqual([{ id: 1 }, { id: 2 }]);
    expect(list.total()).toBe(142);
    expect(list.page()).toBe(2);
    expect(list.filter('status')).toBe('confirmed');
    expect(list.filters()).toEqual({ status: 'confirmed' });
  });

  it('a filter change goes back to page 1 in the URL; the last page stays while the next loads', async () => {
    const { harness, list, http, router } = await open('/sales/invoices?page=3');
    harness.detectChanges();
    http.expectOne(() => true).flush(pageOf([{ id: 9 }], 3, 80));
    await harness.fixture.whenStable();
    expect(list.items()).toEqual([{ id: 9 }]); // on screen (the table reads it)

    await list.setFilter('search', 'INV-1038');
    TestBed.tick();
    expect(router.url).toBe('/sales/invoices?search=INV-1038');
    const next = http.expectOne((r) => r.params.get('search') === 'INV-1038');
    expect(next.request.params.get('page')).toBe('1');
    expect(list.items()).toEqual([{ id: 9 }]);

    next.flush(pageOf([], 1, 0));
    await harness.fixture.whenStable();
    expect(list.items()).toEqual([]);
    expect(list.total()).toBe(0);
  });

  it('page size: only 25 / 50 / 100; the default stays out of the URL', async () => {
    const { harness, list, http, router } = await open('/sales/invoices?pageSize=5000');
    harness.detectChanges();
    expect(list.pageSize()).toBe(25);
    http.expectOne(() => true).flush(pageOf([], 1, 0));
    await harness.fixture.whenStable();

    await list.setPageSize(50);
    TestBed.tick();
    expect(router.url).toBe('/sales/invoices?pageSize=50');
    http.expectOne((r) => r.params.get('pageSize') === '50').flush(pageOf([], 1, 0));
    await harness.fixture.whenStable();

    await list.setPage(2);
    TestBed.tick();
    expect(router.url).toBe('/sales/invoices?pageSize=50&page=2');
    http.expectOne((r) => r.params.get('page') === '2').flush(pageOf([], 2, 60));
  });

  it('a failure arrives as the ApiError; reload asks again', async () => {
    const { harness, list, http } = await open('/sales/invoices');
    harness.detectChanges();
    http
      .expectOne(() => true)
      .flush({ isSuccess: false, code: 'Common.ServiceUnavailable', message: 'السيرفر مش متاح', traceId: 't-1' }, { status: 503, statusText: 'x' });
    await harness.fixture.whenStable();

    expect(list.error()?.status).toBe(503);
    expect(list.error()?.traceId).toBe('t-1');
    expect(list.items()).toEqual([]);

    list.reload();
    TestBed.tick();
    http.expectOne(() => true).flush(pageOf([{ id: 1 }], 1, 1));
    await harness.fixture.whenStable();
    expect(list.error()).toBeNull();
    expect(list.items()).toEqual([{ id: 1 }]);
  });
});
