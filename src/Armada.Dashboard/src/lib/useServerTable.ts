import { useCallback, useEffect, useRef, useState } from 'react';
import { apiErrorMessage } from 'armada-ai-client';
import type { EnumerationResult, PageParams } from 'armada-ai-client/types/models';
import { usePersistedPageSize } from './usePersistedPageSize';

/**
 * A list whose pages the server makes. `read` must keep its identity between renders (useCallback): a new one is a new
 * filter, and starts at page 1. `tableKey` remembers the page size.
 */
export function useServerTable<T>(read: (page: PageParams) => Promise<EnumerationResult<T>>, tableKey: string, failure: string, initialPageSize = 25) {
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = usePersistedPageSize(tableKey, initialPageSize);
  const [rows, setRows] = useState<T[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState('');
  const latest = useRef(0);
  const failureRef = useRef(failure);
  failureRef.current = failure;

  const filter = useRef(read);
  if (filter.current !== read) {
    filter.current = read;
    if (pageNumber !== 1) setPageNumber(1);
  }

  const reload = useCallback(async () => {
    const request = ++latest.current;
    setLoading(true);
    try {
      const page = await read({ maxResults: pageSize, skip: (pageNumber - 1) * pageSize });
      if (request !== latest.current) return;
      const count = page.totalRecords ?? page.objects.length;
      // The last rows of the last page can disappear while it is open.
      if (page.objects.length === 0 && pageNumber > 1 && count > 0) setPageNumber(Math.max(1, Math.ceil(count / pageSize)));
      setRows(page.objects);
      setTotal(count);
      setError('');
    } catch (err: unknown) {
      if (request === latest.current) setError(apiErrorMessage(err, failureRef.current));
    } finally {
      if (request === latest.current) { setLoading(false); setLoaded(true); }
    }
  }, [read, pageNumber, pageSize]);

  useEffect(() => { void reload(); }, [reload]);

  return {
    rows, total, error, reload, loaded,
    /** True until the first page is there, so that a refresh does not flash. */
    loading: loading && !loaded,
    pagination: {
      pageNumber, pageSize, totalPages: Math.max(1, Math.ceil(total / pageSize)), totalRecords: total,
      onPageChange: setPageNumber,
      onPageSizeChange: (size: number) => { setPageSize(size); setPageNumber(1); },
    },
  };
}
