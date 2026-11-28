/**
 * Pure helpers of the Logins tab and the login detail page: the list query from the filter bar, bounded-concurrency
 * per-row loading, the current-page sorts the backend cannot do (usage and expiry), the logins a deleted login's
 * captains can move to, the captains a login can bind, and the account-name mismatch warning after sign-in.
 */
import type { Captain, RuntimeLogin, RuntimeLoginQuery, RuntimeLoginSort, RuntimeLoginStatus } from '../types/models';
import { bindingUsedPercent, type LoginUsageHeadline } from './runtimeLogins';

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

/** Sort fields of the tab. The first three sort on the server; usage and expiry sort the current page only. */
export type LoginSortField = 'name' | 'createdUtc' | 'lastVerifiedUtc' | 'usage' | 'expiry';

export const SERVER_SORTS: Record<'name' | 'createdUtc' | 'lastVerifiedUtc', RuntimeLoginSort> = {
  name: 'Name',
  createdUtc: 'CreatedUtc',
  lastVerifiedUtc: 'LastVerifiedUtc',
};

export function isServerSort(field: LoginSortField): field is 'name' | 'createdUtc' | 'lastVerifiedUtc' {
  return field === 'name' || field === 'createdUtc' || field === 'lastVerifiedUtc';
}

/** The GET /api/v1/runtime-logins query for a page, the filters and the sort (page-only sorts keep the server default). */
export function loginListQuery(filters: LoginFilters, pageNumber: number, pageSize: number, sortField: LoginSortField, sortDir: 'asc' | 'desc'): RuntimeLoginQuery {
  const query: RuntimeLoginQuery = { pageNumber, pageSize };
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

/** Sort the current page by binding usage or expiry; unknown values go last either way. */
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

/** The host a captain launches on for login binding: its credential Harbor, else the Admiral host. */
export function captainLaunchHost(captain: Pick<Captain, 'usageCaptureHarborId'>): string {
  return captain.usageCaptureHarborId ?? '';
}

/** Whether a captain can bind a login: same runtime, same launch host, and not already bound to it. */
export function canBindCaptain(captain: Pick<Captain, 'runtime' | 'usageCaptureHarborId' | 'loginId'>, login: Pick<RuntimeLogin, 'id' | 'runtime' | 'harborId'>): boolean {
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
