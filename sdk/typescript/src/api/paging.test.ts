import { describe, expect, it, vi } from 'vitest';
import { fetchAllPages, listAll, MAX_PAGE_SIZE, pageAt, pageCount, readPages, servedPageSize } from './paging.ts';
import type { EnumerationResult, PageParams } from '../types/models.ts';

interface Row { id: string }

function rows(from: number, count: number): Row[] {
  return Array.from({ length: count }, (_, i) => ({ id: `r_${from + i}` }));
}

/** A fake list route over `total` rows that returns at most `cap` at once and continues from a token, like the server. */
function route(total: number, cap: number) {
  return vi.fn(async (params?: PageParams & { filters?: Record<string, string> }): Promise<EnumerationResult<Row>> => {
    const maxResults = Math.min(Math.max(1, params?.maxResults ?? 10), cap);
    const start = params?.continuationToken ? Number(params.continuationToken) : params?.skip ?? 0;
    const end = Math.min(start + maxResults, total);
    return {
      success: true, maxResults, totalRecords: total, totalMs: 1, objects: rows(start, Math.max(0, end - start)),
      continuationToken: end < total ? String(end) : null,
    };
  });
}

describe('pageAt and pageCount', () => {
  it('turn a page number into records to pass over, and a total into pages', () => {
    expect(pageAt(1, 25)).toEqual({ maxResults: 25 });
    expect(pageAt(4, 25)).toEqual({ maxResults: 25, skip: 75 });
    expect(pageCount(76, 25)).toBe(4);
    expect(pageCount(75, 25)).toBe(3);
  });

  it('gives a list that is empty or not loaded one page', () => {
    expect([pageCount(0, 25), pageCount(null, 25), pageCount(undefined, 25)]).toEqual([1, 1, 1]);
    expect(pageAt(0, 25)).toEqual({ maxResults: 25 });
  });

  it('skips no row of a list whose maximum is lower than the grid page size', async () => {
    const list = route(120, 50);
    const size = servedPageSize(await list(pageAt(1, 100)), 100);
    expect(size).toBe(50);
    expect(pageCount(120, size)).toBe(3);
    const pages = await Promise.all([1, 2, 3].map((page) => list(pageAt(page, size))));
    expect(pages.flatMap((page) => page.objects)).toEqual(rows(0, 120));
  });
});

describe('servedPageSize', () => {
  it('keeps the size asked for when the reply names none or a larger one', () => {
    expect([servedPageSize(null, 25), servedPageSize({}, 25), servedPageSize({ maxResults: 100 }, 25)]).toEqual([25, 25, 25]);
  });
});

describe('listAll', () => {
  it('follows continuation tokens to the end (2500 records in three requests)', async () => {
    const list = route(2500, 1000);
    const result = await listAll(list);
    expect(result.objects).toHaveLength(2500);
    expect(result.totalRecords).toBe(2500);
    expect(result.continuationToken).toBeUndefined();
    expect(list.mock.calls).toEqual([
      [{ maxResults: MAX_PAGE_SIZE }],
      [{ maxResults: MAX_PAGE_SIZE, continuationToken: '1000' }],
      [{ maxResults: MAX_PAGE_SIZE, continuationToken: '2000' }],
    ]);
    expect(new Set(result.objects.map((r) => r.id)).size).toBe(2500);
  });

  it('misses nothing on a route that returns 500 at most', async () => {
    const list = route(1200, 500);
    const result = await listAll(list);
    expect(result.objects).toHaveLength(1200);
    expect(list).toHaveBeenCalledTimes(3);
    expect(result.objects[1199].id).toBe('r_1199');
  });

  it('sends the filters again with every token', async () => {
    const list = route(3, 2);
    await listAll(list, { filters: { fleetId: 'flt_1' } });
    expect(list).toHaveBeenNthCalledWith(1, { filters: { fleetId: 'flt_1' }, maxResults: MAX_PAGE_SIZE });
    expect(list).toHaveBeenNthCalledWith(2, { filters: { fleetId: 'flt_1' }, maxResults: MAX_PAGE_SIZE, continuationToken: '2' });
  });

  it('makes one request when everything fits in the first page', async () => {
    const list = route(7, 1000);
    const result = await listAll(list);
    expect(list).toHaveBeenCalledTimes(1);
    expect(result.objects).toHaveLength(7);
    expect(result.totalRecords).toBe(7);
  });

  it('handles an empty route', async () => {
    const list = route(0, 1000);
    const result = await listAll(list);
    expect(list).toHaveBeenCalledTimes(1);
    expect(result.objects).toEqual([]);
    expect(result.totalRecords).toBe(0);
  });
});

describe('fetchAllPages', () => {
  it('stops at the safety limit instead of looping forever', async () => {
    const list = route(1_000_000, 1000);
    const result = await fetchAllPages(list, { maxResults: 2, maxPages: 5 });
    expect(list).toHaveBeenCalledTimes(5);
    expect(result.objects).toHaveLength(10);
    expect(result.totalRecords).toBe(1_000_000);
  });

  it('stops when the server sends a token again', async () => {
    const page = vi.fn(async (): Promise<EnumerationResult<Row>> => (
      { success: true, continuationToken: 'same', totalRecords: 50, totalMs: 0, objects: rows(0, 2) }
    ));
    const result = await fetchAllPages(page, { maxResults: 2 });
    expect(page).toHaveBeenCalledTimes(2);
    expect(result.objects).toHaveLength(2);
  });

  it('counts what it read when the route reports no total', async () => {
    const page = vi.fn(async ({ continuationToken }: PageParams): Promise<EnumerationResult<Row>> => (
      (continuationToken ? { objects: rows(3, 1) } : { objects: rows(0, 3), continuationToken: 'next' }) as unknown as EnumerationResult<Row>
    ));
    const result = await fetchAllPages(page);
    expect(page).toHaveBeenCalledTimes(2);
    expect(result.objects).toHaveLength(4);
    expect(result.totalRecords).toBe(4);
  });

  it('propagates a failed page so callers can show their error state', async () => {
    const page = vi.fn(async ({ continuationToken }: PageParams): Promise<EnumerationResult<Row>> => {
      if (continuationToken) throw new Error('boom');
      return { success: true, continuationToken: 'next', totalRecords: 4, totalMs: 0, objects: rows(0, 2) };
    });
    await expect(fetchAllPages(page)).rejects.toThrow('boom');
  });
});

describe('readPages', () => {
  it('returns the replies in order, and the last one keeps its token when the reading stopped early', async () => {
    const replies = await readPages(route(10, 1000), { maxResults: 3, maxPages: 2 });
    expect(replies.map((reply) => reply.objects.length)).toEqual([3, 3]);
    expect(replies[1].continuationToken).toBe('6');
  });
});
