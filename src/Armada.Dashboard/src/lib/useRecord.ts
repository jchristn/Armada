import { useCallback, useEffect, useState } from 'react';
import { ApiError, apiErrorMessage } from 'armada-ai-client';

export interface RecordState<T> {
  value: T | null;
  /** 'missing' when it does not exist or may not be seen, or the already-localized message of another failure. */
  problem: 'missing' | string | null;
  reload: () => Promise<void>;
}

/** Read one record for its page. `read` must keep its identity between renders (useCallback): a new one is another record. */
export function useRecord<T>(read: () => Promise<T>, failure: string): RecordState<T> {
  const [value, setValue] = useState<T | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const reload = useCallback(async () => {
    try {
      setValue(await read());
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, failure));
    }
  }, [read, failure]);
  useEffect(() => { setValue(null); void reload(); }, [reload]);
  return { value, problem, reload };
}
