import { describe, expect, it } from 'vitest';
import type { RuntimeLogin } from '../types/models';
import {
  accountMismatch, canBindCaptain, captainLaunchHost, emptyLoginFilters, isEmailLike, loginListQuery, mapWithConcurrency, replacementLogins, sortPageRows,
} from './loginsTab';
import { loginUsageHeadline, type LoginUsageHeadline } from './runtimeLogins';
import { dashboardBreadcrumbs, normalizeDashboardBreadcrumbs } from './dashboardNavigation';

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: 'personal@example.com', status: 'SignedIn', active: true, createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
    ...over,
  };
}

describe('login list query', () => {
  it('sends nothing but paging and the default sort with no filters', () => {
    expect(loginListQuery(emptyLoginFilters(), 1, 25, 'name', 'asc')).toEqual({ pageNumber: 1, pageSize: 25, includeUsage: true, sortBy: 'Name', order: 'CreatedAscending' });
  });

  it('maps every filter, the Admiral host and a Harbor', () => {
    const filters = { runtime: 'Codex', host: 'admiral', status: 'SignedOut' as const, name: ' work ', accountEmail: ' codex-a@example.com ' };
    expect(loginListQuery(filters, 2, 10, 'lastVerifiedUtc', 'desc')).toEqual({
      includeUsage: true,
      pageNumber: 2, pageSize: 10, runtime: 'Codex', admiralHostOnly: true, status: 'SignedOut', name: 'work', accountEmail: 'codex-a@example.com',
      sortBy: 'LastVerifiedUtc', order: 'CreatedDescending',
    });
    expect(loginListQuery({ ...emptyLoginFilters(), host: 'hbr_1' }, 1, 25, 'createdUtc', 'desc')).toMatchObject({ harborId: 'hbr_1', sortBy: 'CreatedUtc' });
  });

  it('leaves the server sort alone for the page-only sorts', () => {
    const query = loginListQuery(emptyLoginFilters(), 1, 25, 'usage', 'asc');
    expect(query.sortBy).toBeUndefined();
    expect(query.order).toBeUndefined();
  });
});

describe('page helpers', () => {
  it('runs with bounded concurrency and keeps order', async () => {
    let inFlight = 0;
    let peak = 0;
    const result = await mapWithConcurrency([1, 2, 3, 4, 5, 6], 2, async (n) => {
      inFlight++;
      peak = Math.max(peak, inFlight);
      await new Promise((r) => setTimeout(r, 1));
      inFlight--;
      return n * 10;
    });
    expect(result).toEqual([10, 20, 30, 40, 50, 60]);
    expect(peak).toBe(2);
    expect(await mapWithConcurrency([], 4, async (n: number) => n)).toEqual([]);
  });

  it('sorts the page by usage and expiry with unknowns last', () => {
    const rows = [login({ id: 'a' }), login({ id: 'b', loginExpiresUtc: '2026-12-02T00:00:00Z' }), login({ id: 'c', loginExpiresUtc: '2026-12-01T00:00:00Z' })];
    const w = (p: number) => ({ name: 'five_hour', usedPercent: p, used: null, limit: null, unit: null, windowMinutes: 300, resetsUtc: null, model: null, scope: null, coverageNote: null });
    const usage = new Map<string, LoginUsageHeadline>([
      ['a', { ...loginUsageHeadline([]), fiveHour: w(80), status: 'Ok' }],
      ['c', { ...loginUsageHeadline([]), fiveHour: w(20), status: 'Ok' }],
    ]);
    expect(sortPageRows(rows, 'usage', 'asc', usage).map((r) => r.id)).toEqual(['c', 'a', 'b']);
    expect(sortPageRows(rows, 'usage', 'desc', usage).map((r) => r.id)).toEqual(['a', 'c', 'b']);
    expect(sortPageRows(rows, 'expiry', 'asc', usage).map((r) => r.id)).toEqual(['c', 'b', 'a']);
    expect(sortPageRows(rows, 'name', 'asc', usage)).toBe(rows);
  });

  it('offers replacements of the same runtime and host only', () => {
    const all = [login({ id: 'rlg_1' }), login({ id: 'rlg_2' }), login({ id: 'rlg_3', runtime: 'Codex' }), login({ id: 'rlg_4', harborId: 'hbr_1' })];
    expect(replacementLogins(all, all[0]).map((l) => l.id)).toEqual(['rlg_2']);
  });

  it('binds only captains of the same runtime and launch host', () => {
    const l = login();
    expect(canBindCaptain({ runtime: 'ClaudeCode', usageCaptureHarborId: null, loginId: null }, l)).toBe(true);
    expect(canBindCaptain({ runtime: 'ClaudeCode', usageCaptureHarborId: 'hbr_1', loginId: null }, l)).toBe(false);
    expect(canBindCaptain({ runtime: 'Codex', usageCaptureHarborId: null, loginId: null }, l)).toBe(false);
    expect(canBindCaptain({ runtime: 'ClaudeCode', usageCaptureHarborId: null, loginId: 'rlg_1' }, l)).toBe(false);
    expect(captainLaunchHost({ usageCaptureHarborId: undefined })).toBe('');
  });

  it('warns when the signed-in account differs from an email-like name', () => {
    expect(isEmailLike('personal@example.com')).toBe(true);
    expect(isEmailLike('Personal')).toBe(false);
    expect(accountMismatch({ name: 'personal@example.com', accountEmail: 'personal@example.com' })).toBe(false);
    expect(accountMismatch({ name: 'personal@example.com', accountEmail: 'work@example.net' })).toBe(true);
    expect(accountMismatch({ name: 'Personal', accountEmail: 'work@example.net' })).toBe(false);
    expect(accountMismatch({ name: 'personal@example.com', accountEmail: 'p***@example.com' })).toBe(false);
    expect(accountMismatch({ name: 'personal@example.com', accountEmail: 'w***@example.net' })).toBe(true);
    expect(accountMismatch({ name: 'personal@example.com', accountEmail: null })).toBe(false);
  });
});

describe('API Explorer catalog', () => {
  it('includes every runtime login route and the target preview', async () => {
    const catalog = (await import('./apiCatalog.generated.json?raw')).default as string;
    for (const path of ['/api/v1/runtime-logins', '/api/v1/runtime-logins/{id}/verify', '/api/v1/runtime-logins/{id}/sign-in', '/api/v1/runtime-logins/discover', '/api/v1/runtime-logins/adopt', '/api/v1/captain-selection/preview']) {
      expect(catalog).toContain(`"${path}"`);
    }
  });
});

describe('login breadcrumbs', () => {
  it('puts the Logins tab between Captains and the login', () => {
    expect(dashboardBreadcrumbs('/captains/logins/rlg_1')).toEqual([
      { label: 'Dashboard', to: '/' },
      { label: 'Captains', to: '/captains' },
      { label: 'Logins', to: '/captains?tab=logins' },
      { label: 'rlg_1' },
    ]);
    expect(dashboardBreadcrumbs('/captains', '?tab=logins').map((i) => i.label)).toEqual(['Dashboard', 'Captains', 'Logins']);
  });

  it('normalizes the page-supplied trail with the loaded account', () => {
    expect(normalizeDashboardBreadcrumbs([{ label: 'Logins', to: '/captains?tab=logins' }, { label: 'personal@example.com' }]).map((i) => i.label))
      .toEqual(['Dashboard', 'Captains', 'Logins', 'personal@example.com']);
  });
});
