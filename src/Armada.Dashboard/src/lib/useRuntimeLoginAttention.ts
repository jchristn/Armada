import { useCallback, useEffect, useState } from 'react';
import { getHealth, listRuntimeLogins } from '../api/client';
import { loginAttention } from './runtimeLogins';
import { loginAttentionFromHealth, type LoginAttentionCounts } from './dashboardStatus';

/** Logins read for the fallback count when the health route does not report runtime logins. */
export const LOGIN_ATTENTION_FALLBACK_PAGE = 100;

/** Counts logins needing attention from a page of logins (the fallback when health has no RuntimeLogins block). */
export function countLoginAttention(logins: Parameters<typeof loginAttention>[0][], nowMs: number = Date.now()): LoginAttentionCounts {
  const next: LoginAttentionCounts = { signedOut: 0, expired: 0, expiring: 0, unreachable: 0 };
  for (const login of logins) {
    const reason = loginAttention(login, nowMs);
    if (reason === 'signedOut') next.signedOut++;
    else if (reason === 'expired') next.expired++;
    else if (reason === 'unreachable') next.unreachable++;
    else if (reason === 'expiring') next.expiring++;
  }
  return next;
}

/**
 * Counts of logins that need attention for Home: from the health route's RuntimeLogins block, or, on a server that
 * does not report it, counted from the first page of logins. Reloads whenever `refreshSignal` changes (Home bumps
 * it on each reload, which already follows every WebSocket event). Null while
 * unknown or when the server has no runtime logins; a failure never blocks the rest of Home.
 */
export function useRuntimeLoginAttention(refreshSignal = 0): LoginAttentionCounts | null {
  const [counts, setCounts] = useState<LoginAttentionCounts | null>(null);
  const load = useCallback(async () => {
    try {
      const health = await getHealth().catch(() => null);
      const fromHealth = loginAttentionFromHealth(health);
      if (fromHealth) { setCounts(fromHealth); return; }
      const page = await listRuntimeLogins({ pageNumber: 1, pageSize: LOGIN_ATTENTION_FALLBACK_PAGE });
      setCounts(countLoginAttention(page?.objects ?? []));
    } catch {
      setCounts(null);
    }
  }, []);
  useEffect(() => { void load(); }, [load, refreshSignal]);
  return counts;
}
