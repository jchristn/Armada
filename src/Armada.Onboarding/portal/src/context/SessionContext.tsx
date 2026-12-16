import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { getConfig, getSession } from '../api/client';
import type { PortalConfig, SessionInfo } from '../api/types';
import { errorMessage } from '../lib/format';

export interface SessionState {
  session: SessionInfo | null;
  config: PortalConfig | null;
  loading: boolean;
  error: string | null;
  /** Fetches `GET /session` again and stores the result. */
  refresh: () => Promise<SessionInfo | null>;
  /** Stores a SessionInfo returned by sign-in, verification or a profile change. */
  setSession: (session: SessionInfo) => void;
  /** Marks the person signed out locally (after a 401 or sign-out). */
  clearSession: () => void;
}

const SessionContext = createContext<SessionState | null>(null);

export function SessionProvider({ children }: { children: ReactNode }) {
  const [session, setSessionState] = useState<SessionInfo | null>(null);
  const [config, setConfig] = useState<PortalConfig | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const refresh = useCallback(async () => {
    try {
      const next = await getSession();
      setSessionState(next);
      setError(null);
      return next;
    } catch (err) {
      setError(errorMessage(err));
      return null;
    }
  }, []);

  useEffect(() => {
    let cancelled = false;
    Promise.allSettled([getSession(), getConfig()]).then(([sessionResult, configResult]) => {
      if (cancelled) return;
      if (sessionResult.status === 'fulfilled') setSessionState(sessionResult.value);
      else setError(errorMessage(sessionResult.reason));
      if (configResult.status === 'fulfilled') setConfig(configResult.value);
      setLoading(false);
    });
    return () => {
      cancelled = true;
    };
  }, []);

  const setSession = useCallback((next: SessionInfo) => setSessionState(next), []);
  const clearSession = useCallback(() => {
    setSessionState((prev) => ({ SignedIn: false, IsStaff: false, CsrfToken: prev?.CsrfToken ?? '' }));
  }, []);

  return (
    <SessionContext.Provider value={{ session, config, loading, error, refresh, setSession, clearSession }}>
      {children}
    </SessionContext.Provider>
  );
}

export function useSession(): SessionState {
  const ctx = useContext(SessionContext);
  if (!ctx) throw new Error('useSession must be used within SessionProvider');
  return ctx;
}

/** For tests: a provider with a fixed state. */
export function StaticSessionProvider({ value, children }: { value: Partial<SessionState>; children: ReactNode }) {
  const full: SessionState = {
    session: null,
    config: null,
    loading: false,
    error: null,
    refresh: async () => value.session ?? null,
    setSession: () => {},
    clearSession: () => {},
    ...value,
  };
  return <SessionContext.Provider value={full}>{children}</SessionContext.Provider>;
}
