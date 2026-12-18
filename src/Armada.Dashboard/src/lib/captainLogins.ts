/**
 * Login choices for a captain (1.6.0): the logins of the captain's runtime grouped by host, so the Login picker can
 * show "Admiral host" and each Harbor as a group. Pure; the picker and its tests share it.
 */
import type { Harbor, RuntimeLogin } from 'armada-ai-client/types/models';
import { loginHostLabel, loginsForCaptain } from './runtimeLogins';

type Translate = (message: string, params?: Record<string, string | number | null | undefined>) => string;

/** One host group of the Login picker. */
export interface CaptainLoginGroup {
  /** Empty for the Admiral host, else the Harbor id. */
  harborId: string;
  label: string;
  logins: RuntimeLogin[];
}

/**
 * The logins a captain of `runtime` may bind, grouped by host. With `harborId` set (the captain is pinned to a host)
 * only that host's group is returned; otherwise every host with a login of the runtime, Admiral host first.
 */
export function captainLoginGroups(
  logins: RuntimeLogin[],
  runtime: string,
  harbors: Pick<Harbor, 'id' | 'name'>[],
  t: Translate,
  harborId?: string | null,
): CaptainLoginGroup[] {
  const hosts = harborId !== undefined && harborId !== null
    ? [harborId]
    : Array.from(new Set(logins.filter((l) => l.runtime === runtime).map((l) => l.harborId ?? '')));
  hosts.sort((a, b) => (a === '' ? -1 : b === '' ? 1 : loginHostLabel(a, harbors, t).localeCompare(loginHostLabel(b, harbors, t))));
  return hosts
    .map((host) => ({ harborId: host, label: loginHostLabel(host || null, harbors, t), logins: loginsForCaptain(logins, runtime, host || null) }))
    .filter((group) => group.logins.length > 0);
}

/**
 * Logins of the captain's runtime on hosts other than `harborId` (empty for the Admiral host), so the picker can show
 * them disabled with their host instead of hiding them: a captain can bind only a login on the host it launches on.
 * Empty when the captain is not pinned to a host (every host is already listed).
 */
export function otherHostLogins(logins: RuntimeLogin[], runtime: string, harborId?: string | null): RuntimeLogin[] {
  if (harborId === undefined || harborId === null) return [];
  return logins
    .filter((l) => l.runtime === runtime && (l.harborId ?? '') !== harborId)
    .sort((a, b) => (a.harborId ?? '').localeCompare(b.harborId ?? '') || a.name.localeCompare(b.name));
}
