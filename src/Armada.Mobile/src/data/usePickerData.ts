import { useCallback, useEffect, useRef, useState } from 'react';
import { errorMessage } from './errors';

export interface PickerData {
  /** Why some choices are missing, or null. */
  error: string | null;
  loading: boolean;
  retry: () => void;
}

/**
 * Reads the lists a form's pickers offer. Each read stores its own result; one that fails leaves its picker empty, and
 * `error` says so (an empty picker alone looks like a server with nothing on it). `retry` reads all of them again.
 */
export function usePickerData(reads: () => Promise<unknown>[], fallbackError: string, deps: readonly unknown[] = []): PickerData {
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [attempt, setAttempt] = useState(0);
  const latest = useRef({ reads, fallbackError });
  useEffect(() => { latest.current = { reads, fallbackError }; });
  useEffect(() => {
    let current = true;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- a read starts here
    setLoading(true);
    void Promise.allSettled(latest.current.reads()).then((results) => {
      if (!current) return;
      const failed = results.find((result): result is PromiseRejectedResult => result.status === 'rejected');
      setError(failed ? errorMessage(failed.reason, latest.current.fallbackError) : null);
      setLoading(false);
    });
    return () => { current = false; };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- the caller names what a read depends on
  }, [attempt, ...deps]);
  const retry = useCallback(() => setAttempt((n) => n + 1), []);
  return { error, loading, retry };
}
