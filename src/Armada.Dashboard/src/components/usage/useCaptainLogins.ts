import { useEffect, useState } from 'react';
import { listRuntimeLoginCaptains, listRuntimeLogins } from '../../api/client';
import type { RuntimeLogin } from '../../types/models';

/** Most logins read for the usage grouping; a tenant with more groups the first ones and leaves the rest by account. */
export const USAGE_LOGIN_LIMIT = 50;
/** Most bound captains read per login. */
export const USAGE_LOGIN_CAPTAIN_LIMIT = 100;

export interface CaptainLoginMap {
  /** Captain id to the login it runs as. Host default captains are absent. */
  byCaptain: Map<string, RuntimeLogin>;
  ready: boolean;
}

/**
 * Which runtime login each captain runs as, for grouping account usage by login. Reads one page of logins, then each
 * login's bound captains; with no logins it makes one request. Failures leave the map empty (usage still shows by
 * account), so an older server without runtime logins keeps working.
 */
export function useCaptainLogins(revision = 0): CaptainLoginMap {
  const [state, setState] = useState<CaptainLoginMap>({ byCaptain: new Map(), ready: false });
  useEffect(() => {
    let cancelled = false;
    (async () => {
      const byCaptain = new Map<string, RuntimeLogin>();
      try {
        const logins = await listRuntimeLogins({ pageNumber: 1, pageSize: USAGE_LOGIN_LIMIT, sortBy: 'Name' });
        const pages = await Promise.all((logins?.objects ?? []).map((login) =>
          listRuntimeLoginCaptains(login.id, 1, USAGE_LOGIN_CAPTAIN_LIMIT).then((p) => ({ login, captains: p?.objects ?? [] })).catch(() => ({ login, captains: [] }))));
        for (const { login, captains } of pages) for (const captain of captains) byCaptain.set(captain.id, login);
      } catch {
        // No runtime logins on this server, or not readable: usage stays grouped by account.
      }
      if (!cancelled) setState({ byCaptain, ready: true });
    })();
    return () => { cancelled = true; };
  }, [revision]);
  return state;
}

/** The distinct logins of a usage row's member captains, in member order. */
export function loginsOfCaptains(captainIds: string[] | null | undefined, byCaptain: Map<string, RuntimeLogin>): RuntimeLogin[] {
  const seen = new Map<string, RuntimeLogin>();
  for (const id of captainIds ?? []) {
    const login = byCaptain.get(id);
    if (login && !seen.has(login.id)) seen.set(login.id, login);
  }
  return [...seen.values()];
}
