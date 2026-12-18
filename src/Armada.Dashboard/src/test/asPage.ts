import type { EnumerationResult, PageParams } from 'armada-ai-client/types/models';

/**
 * Wrap a mocked array-helper result as the one-page EnumerationResult the paged helpers return, so tests that mock the
 * array helper keep driving pages that now read the enumerate helper. A value that is already a page passes through.
 */
export function asPage<T>(value: T[] | EnumerationResult<T> | null | undefined): EnumerationResult<T> {
  if (value && !Array.isArray(value) && 'objects' in value) return value;
  const objects = (value as T[] | null | undefined) ?? [];
  return { success: true, totalRecords: objects.length, totalMs: 0, objects };
}

/** The page a mocked list call asked for, by the records it passes over or by a token from {@link nextToken}. */
export function pageOf(query: PageParams | null | undefined): number {
  if (query?.continuationToken) return Number(query.continuationToken.replace('page_', ''));
  return Math.floor((query?.skip ?? 0) / (query?.maxResults ?? 10)) + 1;
}

/** The token a mocked reply carries for the page after this one; undefined on the last page, which ends the list. */
export function nextToken(pageNumber: number, pages: number): string | undefined {
  return pageNumber < pages ? `page_${pageNumber + 1}` : undefined;
}
