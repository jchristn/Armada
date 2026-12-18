import type { PageReply } from 'armada-ai-client/types/models';

/** Pure helpers for endless-scroll lists over the server's paginated enumerate endpoints. */

/** One page: the rows, the total, and the token that continues the list (none on the last page). */
export interface PageResult<T> extends Pick<PageReply, 'totalRecords' | 'continuationToken'> {
  objects: T[];
}

/**
 * Appends a page to what is already shown, skipping items already present (rows shift between pages while new records
 * arrive, so the same id can come back on the next page).
 */
export function mergePage<T>(existing: T[], page: T[], getId: (item: T) => string): T[] {
  const seen = new Set(existing.map(getId));
  const added = page.filter((item) => !seen.has(getId(item)));
  return added.length ? [...existing, ...added] : existing;
}
