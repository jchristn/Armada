import { useEffect, useMemo, useState } from 'react';
import { getRuntimeLogin } from 'armada-ai-client';
import type { RuntimeLogin } from 'armada-ai-client/types/models';

/** At most this many logins are read for one view (a decision names a few; candidate pages are bounded). */
export const MAX_LOGIN_LOOKUPS = 25;

/**
 * Resolves runtime login ids to their records for display (identity, status), the mobile twin of the dashboard's
 * components/missions/useLoginLookup (components are not shared with the app). Each id is read once; a login the
 * caller cannot see, or that was deleted, maps to null so the view falls back to the id.
 */
export function useLoginLookup(ids: (string | null | undefined)[]): Map<string, RuntimeLogin | null> {
  const key = useMemo(() => [...new Set(ids.filter((id): id is string => !!id))].sort().slice(0, MAX_LOGIN_LOOKUPS).join('|'), [ids]);
  const [logins, setLogins] = useState<Map<string, RuntimeLogin | null>>(new Map());

  useEffect(() => {
    const wanted = key ? key.split('|') : [];
    const missing = wanted.filter((id) => !logins.has(id));
    if (missing.length === 0) return undefined;
    let cancelled = false;
    void Promise.all(missing.map((id) => getRuntimeLogin(id).then((l) => [id, l ?? null] as const).catch(() => [id, null] as const))).then((rows) => {
      if (cancelled) return;
      setLogins((current) => {
        const next = new Map(current);
        for (const [id, login] of rows) next.set(id, login);
        return next;
      });
    });
    return () => { cancelled = true; };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- logins is read, not a trigger: each id is fetched once
  }, [key]);

  return logins;
}
