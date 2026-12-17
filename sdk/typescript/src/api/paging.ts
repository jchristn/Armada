import type { EnumerationResult, PageParams, PageReply } from '../types/models.ts';

/**
 * Paging helpers for the list routes.
 *
 * A list call returns one page, `totalRecords`, and a `continuationToken` while more records follow. Every route lowers
 * `maxResults` to its own maximum, so a large number silently returns the first records only. Use `listAll` wherever a
 * screen needs the complete set: pickers, id-to-name maps, and any total or count computed on the client.
 *
 * A list that is read on and on follows the token. A grid that jumps to a page number turns it into `skip` with `pageAt`
 * and works out its page count with `pageCount`.
 *
 * Lives in its own module (not client.ts) so page tests that mock the client with a factory still get the real
 * helper, which then pages through the mocked list function it is given.
 */

export type { PageParams, PageReply } from '../types/models.ts';

/** Most records any list route returns at once. */
export const MAX_PAGE_SIZE = 1000;

/** Battery task results `getModelProbeRun` reads per page. */
export const BATTERY_RESULTS_PAGE_SIZE = 25;

/** Safety stop so a misbehaving route can never loop forever (200 pages of 1000 is 200,000 records). */
export const MAX_PAGES = 200;

/** Options for `listAll`, `fetchAllPages` and `readPages`. */
export interface ListAllOptions {
  /** Records to ask for in each request. Defaults to MAX_PAGE_SIZE. */
  maxResults?: number;
  /** Maximum number of pages to request before stopping. Defaults to MAX_PAGES. */
  maxPages?: number;
}

/** The request for page `pageNumber` (1-based) of a grid that shows `pageSize` rows. */
export function pageAt(pageNumber: number, pageSize: number): { maxResults: number; skip?: number } {
  const maxResults = Math.min(Math.max(1, pageSize), MAX_PAGE_SIZE);
  return pageNumber > 1 ? { maxResults, skip: (pageNumber - 1) * maxResults } : { maxResults };
}

/** Number of pages a grid of `pageSize` rows needs. An empty list, or one that is not loaded, has one page. */
export function pageCount(totalRecords: number | null | undefined, pageSize: number): number {
  return Math.max(1, Math.ceil((totalRecords || 0) / Math.min(Math.max(1, pageSize), MAX_PAGE_SIZE)));
}

/**
 * The page size the server used. Some lists return fewer records than MAX_PAGE_SIZE, and their reply says how many in
 * `maxResults`. A grid that offers larger pages takes this as its page size, or `pageAt` skips rows on the next page.
 */
export function servedPageSize(reply: Pick<PageReply, 'maxResults'> | null | undefined, pageSize: number): number {
  return Math.min(pageSize, reply?.maxResults || pageSize);
}

/**
 * Read a list to its end by following continuation tokens, and return the replies in order. At least one reply is
 * returned. Stops early at `maxPages`, or when the server sends a token it already sent; the last reply then still
 * carries a token.
 */
export async function readPages<R extends Pick<PageReply, 'continuationToken'> | null | undefined>(
  fetchPage: (page: PageParams) => Promise<R>,
  options?: ListAllOptions,
): Promise<R[]> {
  const maxResults = Math.max(1, options?.maxResults ?? MAX_PAGE_SIZE);
  const maxPages = Math.max(1, options?.maxPages ?? MAX_PAGES);
  const seen = new Set<string>();
  const replies = [await fetchPage({ maxResults })];
  while (replies.length < maxPages) {
    const continuationToken = replies[replies.length - 1]?.continuationToken;
    if (!continuationToken || seen.has(continuationToken)) break;
    seen.add(continuationToken);
    replies.push(await fetchPage({ maxResults, continuationToken }));
  }
  return replies;
}

function recordKey(item: unknown): string | null {
  if (item && typeof item === 'object' && 'id' in item) {
    const id = (item as { id?: unknown }).id;
    if (typeof id === 'string' && id) return id;
  }
  return null;
}

/**
 * Read every page and return one EnumerationResult whose `objects` is the complete set and whose `totalRecords` is the
 * server's total (or the collected count when the server did not report one). A record that moved to a later page
 * while the list was read is kept once.
 */
export async function fetchAllPages<T>(
  fetchPage: (page: PageParams) => Promise<EnumerationResult<T>>,
  options?: ListAllOptions,
): Promise<EnumerationResult<T>> {
  const pages = await readPages(fetchPage, options);
  const objects: T[] = [];
  const seen = new Set<string>();
  for (const item of pages.flatMap((page) => (Array.isArray(page?.objects) ? page.objects : []))) {
    const key = recordKey(item);
    if (key !== null) {
      if (seen.has(key)) continue;
      seen.add(key);
    }
    objects.push(item);
  }

  return {
    success: pages[0]?.success ?? true,
    totalRecords: Math.max(pages[pages.length - 1]?.totalRecords ?? 0, objects.length),
    objects,
    totalMs: pages.reduce((sum, page) => sum + (page?.totalMs ?? 0), 0),
  };
}

/**
 * Load every record from a paged list function, e.g. `listAll(listVessels)` or
 * `listAll(listDeployments, { releaseId })`.
 */
export function listAll<T, P extends PageParams>(
  list: (params: P) => Promise<EnumerationResult<T>>,
  params?: Omit<P, keyof PageParams>,
  options?: ListAllOptions,
): Promise<EnumerationResult<T>> {
  return fetchAllPages<T>((page) => list({ ...(params ?? {}), ...page } as P), options);
}
