/**
 * Pure helpers of the Logins tab and the login detail page: the list query from the filter bar, bounded-concurrency
 * loading, the summary strip (signed in, needs attention, closest to each limit), the
 * logins a deleted login's captains can move to, the captains a login can bind, and the account-name mismatch
 * warning after sign-in.
 */
import { pageAt } from 'armada-ai-client/paging';
import type {
  Captain, RuntimeLogin, RuntimeLoginAttentionReason, RuntimeLoginClosestToLimit, RuntimeLoginOverview, RuntimeLoginQuery, RuntimeLoginSort,
  RuntimeLoginStatus, RuntimeLoginSummary,
} from 'armada-ai-client/types/models';
import type { LoginAttention } from './runtimeLogins';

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

/**
 * Sort fields of the tab, all sorted on the server (1.6.0): Usage ranks by the higher of the five-hour and weekly
 * percent used and LoginExpiresUtc by expiry, unknown values last in both directions, over every matching login.
 */
export type LoginSortField = 'name' | 'createdUtc' | 'lastVerifiedUtc' | 'usage' | 'expiry';

export const SERVER_SORTS: Record<LoginSortField, RuntimeLoginSort> = {
  name: 'Name',
  createdUtc: 'CreatedUtc',
  lastVerifiedUtc: 'LastVerifiedUtc',
  usage: 'Usage',
  expiry: 'LoginExpiresUtc',
};

/** Page cap of the captain list read that counts each login's captains (pages of 1000, the route's maximum). */
export const ALL_LOGINS_MAX_PAGES = 10;

/**
 * The GET /api/v1/runtime-logins query for a page, the filters and the sort (every sort runs on the server).
 * Rows always carry their compact usage summary (includeUsage), so the tab needs no per-row usage request.
 */
export function loginListQuery(filters: LoginFilters, pageNumber: number, pageSize: number, sortField: LoginSortField, sortDir: 'asc' | 'desc'): RuntimeLoginQuery {
  const query: RuntimeLoginQuery = { ...pageAt(pageNumber, pageSize), includeUsage: true };
  if (filters.runtime) query.runtime = filters.runtime;
  if (filters.host === 'admiral') query.admiralHostOnly = true;
  else if (filters.host) query.harborId = filters.host;
  if (filters.status) query.status = filters.status;
  if (filters.name.trim()) query.name = filters.name.trim();
  if (filters.accountEmail.trim()) query.accountEmail = filters.accountEmail.trim();
  query.sortBy = SERVER_SORTS[sortField];
  query.order = sortDir === 'asc' ? 'CreatedAscending' : 'CreatedDescending';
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
 * The host filter of an existing captain's Login picker: the Harbor id when the captain is pinned to a Harbor, else
 * undefined (every host is listed). A captain that is not pinned (it launches on the Admiral host) may take a login on
 * any host: binding a Harbor's login moves the captain to that Harbor (the server sets its launch Harbor).
 */
export function captainLoginHostFilter(captain: Pick<Captain, 'launchHarborId' | 'launchesOnAdmiral'> | null | undefined): string | undefined {
  if (!captain || captain.launchesOnAdmiral === undefined || captain.launchesOnAdmiral) return undefined;
  return captain.launchHarborId ?? undefined;
}

/**
 * Whether a captain can bind a login: same runtime, not already bound to it, and the same launch host, except that a
 * captain on the Admiral host may bind a Harbor's login (it then launches on that Harbor).
 */
export function canBindCaptain(captain: Pick<Captain, 'runtime' | 'usageCaptureHarborId' | 'loginId' | 'launchHarborId' | 'launchesOnAdmiral'>, login: Pick<RuntimeLogin, 'id' | 'runtime' | 'harborId'>): boolean {
  const host = captainLaunchHost(captain);
  return captain.runtime === login.runtime && (host === (login.harborId ?? '') || (host === '' && !!login.harborId)) && captain.loginId !== login.id;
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

/** The login a summary card names: enough to link it and show its account. */
export type SummaryLogin = Pick<RuntimeLoginSummary, 'id' | 'name' | 'accountEmail'>;

/** One login that needs an operator, with the reason, for the Logins summary strip. */
export interface LoginNeedingAttention {
  login: SummaryLogin;
  reason: LoginAttention;
}

/** The login closest to one of its limits, with how much is left and when the window resets. */
export interface LoginClosestToLimit {
  login: SummaryLogin;
  leftPercent: number;
  resetsUtc: string | null;
}

/** What the Logins summary strip shows at a glance (the capacity strip pattern of Hydra's overview). */
export interface LoginsSummary {
  total: number;
  signedIn: number;
  /** Signed-out logins (the strip offers "Show signed-out logins" when there is more than one). */
  signedOut: number;
  /** Every login that needs attention; `attention` names at most the server's first 25. */
  attentionCount: number;
  /** Signed out, expired, unreachable, failing or expiring logins, most urgent first. */
  attention: LoginNeedingAttention[];
  closestWeekly: LoginClosestToLimit | null;
  closestFiveHour: LoginClosestToLimit | null;
}

const ATTENTION_REASONS: Record<RuntimeLoginAttentionReason, LoginAttention> = {
  SignedOut: 'signedOut', Expired: 'expired', Unreachable: 'unreachable', Error: 'error', RenewalFailing: 'renewalFailing', Expiring: 'expiring',
};

function closestOf(value: RuntimeLoginClosestToLimit | null | undefined): LoginClosestToLimit | null {
  return value ? { login: value.login, leftPercent: value.leftPercent, resetsUtc: value.resetsUtc ?? null } : null;
}

/**
 * The summary strip of the Logins tab from GET /api/v1/runtime-logins/summary, one small request (UX2-21): how many
 * are signed in, which need attention (most urgent first), and the active login closest to its weekly and to its
 * five-hour limit (the server never names a drained login). A reason this dashboard does not know is left out.
 */
export function loginsSummaryFromOverview(overview: RuntimeLoginOverview): LoginsSummary {
  const attention: LoginNeedingAttention[] = [];
  for (const item of overview.attention ?? []) {
    const reason = ATTENTION_REASONS[item.reason];
    if (reason) attention.push({ login: item.login, reason });
  }
  return {
    total: overview.total ?? 0,
    signedIn: overview.signedIn ?? 0,
    signedOut: (overview.byStatus ?? []).find((s) => s.status === 'SignedOut')?.count ?? 0,
    attentionCount: Math.max(overview.attentionCount ?? 0, attention.length),
    attention,
    closestWeekly: closestOf(overview.closestWeekly),
    closestFiveHour: closestOf(overview.closestFiveHour),
  };
}

const QUERY_STATUSES: readonly string[] = ['SignedIn', 'Unverified', 'SignedOut', 'Expired', 'Unreachable', 'Error'];

/** A login status the Logins tab accepts from the URL (`?status=SignedOut`), or '' for anything else. */
export function statusFromQuery(value: string | null | undefined): '' | RuntimeLoginStatus {
  return value && QUERY_STATUSES.includes(value) ? value as RuntimeLoginStatus : '';
}
