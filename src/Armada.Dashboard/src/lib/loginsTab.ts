/**
 * Pure helpers of the Logins tab and the login detail page: the list query from the filter bar, bounded-concurrency
 * loading, the sorts the backend cannot do (usage and expiry, applied to every matching login before paging), the
 * logins a deleted login's captains can move to, the captains a login can bind, and the account-name mismatch
 * warning after sign-in.
 */
import type { Captain, RuntimeLogin, RuntimeLoginQuery, RuntimeLoginSort, RuntimeLoginStatus } from '../types/models';
import { bindingUsedPercent, loginAttention, remainingPercent, type LoginAttention, type LoginUsageHeadline } from './runtimeLogins';

/** The filter bar. `host` is '' (any), 'admiral' (the Admiral host) or a Harbor id. */
export interface LoginFilters {
  runtime: string;
  host: string;
  status: '' | RuntimeLoginStatus;
  name: string;
  accountEmail: string;
}

export function emptyLoginFilters(): LoginFilters {
  return { runtime: '', host: '', status: '', name: '', accountEmail: '' };
}

/** Sort fields of the tab. The first three sort on the server; usage and expiry sort every matching login here. */
export type LoginSortField = 'name' | 'createdUtc' | 'lastVerifiedUtc' | 'usage' | 'expiry';

export const SERVER_SORTS: Record<'name' | 'createdUtc' | 'lastVerifiedUtc', RuntimeLoginSort> = {
  name: 'Name',
  createdUtc: 'CreatedUtc',
  lastVerifiedUtc: 'LastVerifiedUtc',
};

export function isServerSort(field: LoginSortField): field is 'name' | 'createdUtc' | 'lastVerifiedUtc' {
  return field === 'name' || field === 'createdUtc' || field === 'lastVerifiedUtc';
}

/** Page size and page cap of the fetch-all pass that usage and expiry sorting needs (the route allows 1000 a page). */
export const ALL_LOGINS_PAGE_SIZE = 1000;
export const ALL_LOGINS_MAX_PAGES = 10;

/**
 * The GET /api/v1/runtime-logins query for a page, the filters and the sort (client sorts keep the server default).
 * Rows always carry their compact usage summary (includeUsage), so the tab needs no per-row usage request.
 */
export function loginListQuery(filters: LoginFilters, pageNumber: number, pageSize: number, sortField: LoginSortField, sortDir: 'asc' | 'desc'): RuntimeLoginQuery {
  const query: RuntimeLoginQuery = { pageNumber, pageSize, includeUsage: true };
  if (filters.runtime) query.runtime = filters.runtime;
  if (filters.host === 'admiral') query.admiralHostOnly = true;
  else if (filters.host) query.harborId = filters.host;
  if (filters.status) query.status = filters.status;
  if (filters.name.trim()) query.name = filters.name.trim();
  if (filters.accountEmail.trim()) query.accountEmail = filters.accountEmail.trim();
  if (isServerSort(sortField)) {
    query.sortBy = SERVER_SORTS[sortField];
    query.order = sortDir === 'asc' ? 'CreatedAscending' : 'CreatedDescending';
  }
  return query;
}

/** Runs `fn` over `items` with at most `limit` in flight, so a page of rows never fans out unbounded requests. */
export async function mapWithConcurrency<T, R>(items: readonly T[], limit: number, fn: (item: T) => Promise<R>): Promise<R[]> {
  const results: R[] = new Array(items.length);
  let next = 0;
  async function worker() {
    while (next < items.length) {
      const index = next++;
      results[index] = await fn(items[index]);
    }
  }
  const workers = Array.from({ length: Math.max(1, Math.min(limit, items.length)) }, () => worker());
  await Promise.all(workers);
  return results;
}

/** How many captains each login has, from one captain list (replaces a bound-captains request per row). */
export function countCaptainsByLogin(captains: readonly Pick<Captain, 'loginId'>[]): Map<string, number> {
  const counts = new Map<string, number>();
  for (const c of captains) if (c.loginId) counts.set(c.loginId, (counts.get(c.loginId) ?? 0) + 1);
  return counts;
}

/** One page of rows sorted here: sort them all, then take the page. */
export function pageOfSorted<T>(rows: readonly T[], pageNumber: number, pageSize: number): T[] {
  const start = Math.max(0, (pageNumber - 1) * pageSize);
  return rows.slice(start, start + pageSize);
}

/** Sort rows by binding usage or expiry; unknown values go last either way. */
export function sortPageRows(rows: RuntimeLogin[], field: LoginSortField, dir: 'asc' | 'desc', usage: Map<string, LoginUsageHeadline>): RuntimeLogin[] {
  if (isServerSort(field)) return rows;
  const value = (login: RuntimeLogin): number | null => {
    if (field === 'usage') {
      const headline = usage.get(login.id);
      return headline ? bindingUsedPercent(headline) : null;
    }
    const ms = login.loginExpiresUtc ? Date.parse(login.loginExpiresUtc) : NaN;
    return Number.isFinite(ms) ? ms : null;
  };
  return [...rows].sort((a, b) => {
    const va = value(a);
    const vb = value(b);
    if (va === null && vb === null) return 0;
    if (va === null) return 1;
    if (vb === null) return -1;
    return dir === 'asc' ? va - vb : vb - va;
  });
}

/** Logins a deleted login's captains can move to: same runtime and host, not the login itself. */
export function replacementLogins(all: RuntimeLogin[], login: RuntimeLogin): RuntimeLogin[] {
  return all.filter((l) => l.id !== login.id && l.runtime === login.runtime && (l.harborId ?? '') === (login.harborId ?? ''));
}

/**
 * The host a captain launches on for login binding ('' for the Admiral host): the server's LaunchHarborId and
 * LaunchesOnAdmiral (1.6.0), else its credential Harbor.
 */
export function captainLaunchHost(captain: Pick<Captain, 'usageCaptureHarborId' | 'launchHarborId' | 'launchesOnAdmiral'>): string {
  if (captain.launchesOnAdmiral === true) return '';
  if (captain.launchHarborId) return captain.launchHarborId;
  return captain.usageCaptureHarborId ?? '';
}

/**
 * The host filter of an existing captain's Login picker: '' (Admiral host) or a Harbor id when the server reports
 * where the captain launches, else undefined (an older server: every host is listed and the server checks the host).
 */
export function captainLoginHostFilter(captain: Pick<Captain, 'launchHarborId' | 'launchesOnAdmiral'> | null | undefined): string | undefined {
  if (!captain || captain.launchesOnAdmiral === undefined) return undefined;
  return captain.launchesOnAdmiral ? '' : captain.launchHarborId ?? undefined;
}

/** Whether a captain can bind a login: same runtime, same launch host, and not already bound to it. */
export function canBindCaptain(captain: Pick<Captain, 'runtime' | 'usageCaptureHarborId' | 'loginId' | 'launchHarborId' | 'launchesOnAdmiral'>, login: Pick<RuntimeLogin, 'id' | 'runtime' | 'harborId'>): boolean {
  return captain.runtime === login.runtime && captainLaunchHost(captain) === (login.harborId ?? '') && captain.loginId !== login.id;
}

/** Looks like an email address (the login name can double as the account hint). */
export function isEmailLike(value: string | null | undefined): boolean {
  return !!value && /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim());
}

/**
 * When the login is named after an email and the harness reported a different account, the operator signed in to
 * the wrong account in the browser. Masked emails (p***@example.com) are compared by first letter and domain.
 */
export function accountMismatch(login: Pick<RuntimeLogin, 'name' | 'accountEmail'>): boolean {
  if (!isEmailLike(login.name) || !login.accountEmail) return false;
  const name = login.name.trim().toLowerCase();
  const email = login.accountEmail.trim().toLowerCase();
  if (email.includes('***')) {
    const [local, domain] = email.split('@');
    return !(name.startsWith(local.replace(/\*+$/, '')) && name.endsWith('@' + domain));
  }
  return name !== email;
}

/** One login that needs an operator, with the reason, for the Logins summary strip. */
export interface LoginNeedingAttention {
  login: RuntimeLogin;
  reason: LoginAttention;
}

/** The login closest to one of its limits, with how much is left and when the window resets. */
export interface LoginClosestToLimit {
  login: RuntimeLogin;
  leftPercent: number;
  resetsUtc: string | null;
}

/** What the Logins summary strip shows at a glance (the capacity strip pattern of Hydra's overview). */
export interface LoginsSummary {
  total: number;
  signedIn: number;
  /** Signed out, expired, unreachable, failing or expiring logins, most urgent first. */
  attention: LoginNeedingAttention[];
  closestWeekly: LoginClosestToLimit | null;
  closestFiveHour: LoginClosestToLimit | null;
}

const ATTENTION_ORDER: Record<LoginAttention, number> = { signedOut: 0, expired: 1, unreachable: 2, error: 3, renewalFailing: 4, expiring: 5 };

function closestToLimit(rows: readonly RuntimeLogin[], usage: Map<string, LoginUsageHeadline>, pick: (h: LoginUsageHeadline) => LoginUsageHeadline['weekly']): LoginClosestToLimit | null {
  let best: LoginClosestToLimit | null = null;
  for (const login of rows) {
    if (!login.active) continue;
    const headline = usage.get(login.id);
    const window = headline ? pick(headline) : null;
    const left = remainingPercent(window);
    if (left === null) continue;
    if (!best || left < best.leftPercent) best = { login, leftPercent: left, resetsUtc: window?.resetsUtc ?? null };
  }
  return best;
}

/**
 * The summary strip of the Logins tab: how many are signed in, which need attention (most urgent first), and the
 * active login closest to its weekly and to its five-hour limit. Drained logins are never the closest.
 */
export function summarizeLogins(rows: readonly RuntimeLogin[], usage: Map<string, LoginUsageHeadline>, nowMs: number = Date.now()): LoginsSummary {
  const attention: LoginNeedingAttention[] = [];
  for (const login of rows) {
    const reason = loginAttention(login, nowMs);
    if (reason) attention.push({ login, reason });
  }
  attention.sort((a, b) => ATTENTION_ORDER[a.reason] - ATTENTION_ORDER[b.reason]);
  return {
    total: rows.length,
    signedIn: rows.filter((l) => l.status === 'SignedIn').length,
    attention,
    closestWeekly: closestToLimit(rows, usage, (h) => h.weekly),
    closestFiveHour: closestToLimit(rows, usage, (h) => h.fiveHour),
  };
}

const QUERY_STATUSES: readonly string[] = ['SignedIn', 'Unverified', 'SignedOut', 'Expired', 'Unreachable', 'Error'];

/** A login status the Logins tab accepts from the URL (`?status=SignedOut`), or '' for anything else. */
export function statusFromQuery(value: string | null | undefined): '' | RuntimeLoginStatus {
  return value && QUERY_STATUSES.includes(value) ? value as RuntimeLoginStatus : '';
}
