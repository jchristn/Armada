import { useEffect, useState } from 'react';
import { listRuntimeLoginCaptains, listRuntimeLogins } from 'armada-ai-client';
import type { RuntimeLogin } from 'armada-ai-client/types/models';

/** Most logins read for the usage grouping; a tenant with more groups the first ones and leaves the rest by account. */
export const USAGE_LOGIN_LIMIT = 50;
/** Most bound captains read per login. */
export const USAGE_LOGIN_CAPTAIN_LIMIT = 100;

export interface CaptainLoginMap {
  /** Captain id to the login it runs as. Host default captains are absent. */
  byCaptain: Map<string, RuntimeLogin>;
  /** Login id to login, for the logins read. */
  byId: Map<string, RuntimeLogin>;
  ready: boolean;
}

/**
 * Which runtime login each captain runs as, for grouping account usage by login. Reads one page of logins, then each
 * login's bound captains; with no logins it makes one request. Failures leave the map empty (usage still shows by
 * account), so an older server without runtime logins keeps working.
 */
export function useCaptainLogins(revision = 0): CaptainLoginMap {
  const [state, setState] = useState<CaptainLoginMap>({ byCaptain: new Map(), byId: new Map(), ready: false });
  useEffect(() => {
    let cancelled = false;
    (async () => {
      const byCaptain = new Map<string, RuntimeLogin>();
      const byId = new Map<string, RuntimeLogin>();
      try {
        const logins = await listRuntimeLogins({ maxResults: USAGE_LOGIN_LIMIT, sortBy: 'Name' });
        for (const login of logins?.objects ?? []) byId.set(login.id, login);
        const pages = await Promise.all((logins?.objects ?? []).map((login) =>
          listRuntimeLoginCaptains(login.id, { maxResults: USAGE_LOGIN_CAPTAIN_LIMIT }).then((p) => ({ login, captains: p?.objects ?? [] })).catch(() => ({ login, captains: [] }))));
        for (const { login, captains } of pages) for (const captain of captains) byCaptain.set(captain.id, login);
      } catch {
        // No runtime logins on this server, or not readable: usage stays grouped by account.
      }
      if (!cancelled) setState({ byCaptain, byId, ready: true });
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

/**
 * The login a usage row was captured under. A 1.6.0 server sends loginId on every row (null for the host default
 * login), so usage never follows a captain to a login it was rebound to later. An older server sends no loginId; then
 * the row falls back to the logins of its member captains.
 */
export function loginsOfUsage(view: { loginId?: string | null; captainIds?: string[] | null }, map: Pick<CaptainLoginMap, 'byCaptain' | 'byId'>): RuntimeLogin[] {
  if (!('loginId' in view) || view.loginId === undefined) return loginsOfCaptains(view.captainIds, map.byCaptain);
  if (!view.loginId) return [];
  const login = map.byId.get(view.loginId);
  return login ? [login] : [];
}
