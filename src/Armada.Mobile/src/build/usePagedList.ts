import { useCallback, useEffect, useRef, useState } from 'react';
import type { EnumerationResult, PageParams } from 'armada-ai-client/types/models';
import { useSocket } from '../socket/SocketContext';
import { errorMessage, matchesLive, type LiveMatcher } from './useLiveResource';

/** Page size the lists request (the dashboard's default table page size). */
export const PAGE_SIZE = 25;

export interface PagedList<T> {
  items: T[];
  totalRecords: number;
  error: string | null;
  loading: boolean;
  refreshing: boolean;
  loadingMore: boolean;
  hasMore: boolean;
  /** Next page (FlatList onEndReached). No-op while loading or at the end. */
  loadMore: () => void;
  /** Pull to refresh: reloads from the first page. */
  refresh: () => Promise<void>;
  /** Reload the pages loaded so far in the background (live updates, after a mutation). */
  reload: () => Promise<void>;
}

export interface PagedListOptions {
  live?: LiveMatcher;
  pageSize?: number;
  enabled?: boolean;
}

/**
 * Endless scrolling over a server enumeration (maxResults / continuationToken): the first page loads when `deps`
 * change, `loadMore` follows its token to append the next one, and live reloads (matching socket messages, reconnects) refetch as many
 * rows as are already shown so the list keeps its length and scroll position.
 */
export function usePagedList<T>(
  loadPage: (page: PageParams) => Promise<EnumerationResult<T>>,
  deps: unknown[],
  options: PagedListOptions = {},
): PagedList<T> {
  const { live, pageSize = PAGE_SIZE, enabled = true } = options;
  const { subscribe, reconnectCount } = useSocket();
  const [items, setItems] = useState<T[]>([]);
  const [totalRecords, setTotalRecords] = useState(0);
  const [nextToken, setNextToken] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(enabled);
  const [refreshing, setRefreshing] = useState(false);
  const [loadingMore, setLoadingMore] = useState(false);
  const loadRef = useRef(loadPage);
  const liveRef = useRef(live);
  const pagesRef = useRef(0);
  useEffect(() => {
    loadRef.current = loadPage;
    liveRef.current = live;
  });
  const generation = useRef(0);
  const busy = useRef(false);

  /** Load pages 1..count (as one request of count * pageSize rows when count > 1). */
  const loadFirst = useCallback(async (count: number) => {
    const gen = generation.current;
    busy.current = true;
    try {
      const pages = Math.max(1, count);
      const result = await loadRef.current({ maxResults: pageSize * pages });
      if (gen !== generation.current) return;
      setItems(result.objects ?? []);
      setTotalRecords(result.totalRecords ?? (result.objects ?? []).length);
      // The reply can hold fewer rows than asked for (the list shrank, or the server's largest page is smaller).
      pagesRef.current = Math.min(pages, Math.max(1, Math.ceil((result.objects ?? []).length / pageSize)));
      setNextToken(result.continuationToken ?? null);
      setError(null);
    } catch (e) {
      if (gen === generation.current) setError(errorMessage(e));
    } finally {
      if (gen === generation.current) {
        busy.current = false;
        setLoading(false);
      }
    }
  }, [pageSize]);

  useEffect(() => {
    generation.current += 1;
    busy.current = false;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- a fetch keyed on deps; it sets loading state first
    if (!enabled) { setLoading(false); return; }
    setLoading(true);
    setItems([]);
    pagesRef.current = 0;
    setNextToken(null);
    setError(null);
    void loadFirst(1);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- deps are the caller's (like useEffect)
  }, [enabled, loadFirst, ...deps]);

  const reload = useCallback(() => loadFirst(pagesRef.current || 1), [loadFirst]);

  const loadMore = useCallback(() => {
    if (busy.current || !nextToken || pagesRef.current === 0) return;
    const gen = generation.current;
    const next = pagesRef.current + 1;
    busy.current = true;
    setLoadingMore(true);
    void (async () => {
      try {
        const result = await loadRef.current({ maxResults: pageSize, continuationToken: nextToken });
        if (gen !== generation.current) return;
        setItems((prev) => [...prev, ...(result.objects ?? [])]);
        setTotalRecords(result.totalRecords ?? 0);
        setNextToken(result.continuationToken ?? null);
        pagesRef.current = next;
      } catch (e) {
        if (gen === generation.current) setError(errorMessage(e));
      } finally {
        if (gen === generation.current) {
          busy.current = false;
          setLoadingMore(false);
        }
      }
    })();
  }, [pageSize, nextToken]);

  const firstReconnect = useRef(reconnectCount);
  useEffect(() => {
    if (reconnectCount === firstReconnect.current || !enabled) return;
    void reload();
  }, [reconnectCount, enabled, reload]);

  useEffect(() => {
    if (!enabled) return undefined;
    return subscribe((msg) => { if (matchesLive(liveRef.current, msg) && !busy.current) void reload(); });
  }, [subscribe, enabled, reload]);

  const refresh = useCallback(async () => {
    setRefreshing(true);
    try { await loadFirst(1); } finally { setRefreshing(false); }
  }, [loadFirst]);

  return { items, totalRecords, error, loading, refreshing, loadingMore, hasMore: !!nextToken, loadMore, refresh, reload };
}
