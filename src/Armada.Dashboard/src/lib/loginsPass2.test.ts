import { describe, expect, it } from 'vitest';
import type { RuntimeLogin } from '../types/models';
import { statusFromQuery, summarizeLogins } from './loginsTab';
import { localizedSignInNotes, loginHostLabel, usageSummaryHeadline, type LoginUsageHeadline } from './runtimeLogins';
import { runtimeLoginAlerts } from './dashboardStatus';
import { selectionStrategyKey } from './usageSelection';
import { USAGE_SELECTION_STRATEGY_KEYS } from './usageSelectionForm';
import { STRATEGY_TEXT } from './captainTarget';

/** UX pass 2 (ML-15): the summary strip, the status link from Home, host names, localized notes and one set of terms. */

const t = (text: string, params?: Record<string, string | number | null | undefined>) =>
  text.replace(/\{\{(\w+)\}\}/g, (_, k: string) => String(params?.[k] ?? ''));

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: 'personal@example.com', status: 'SignedIn', active: true, createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
    ...over,
  };
}

function usage(fiveHour: number | null, weekly: number | null) {
  return { fiveHourUsedPercent: fiveHour, weeklyUsedPercent: weekly, weeklyResetsUtc: '2026-12-02T00:00:00Z', fiveHourResetsUtc: '2026-11-28T15:00:00Z', status: 'Ok' as const, snapshotCount: 1 };
}

function headlines(rows: RuntimeLogin[]): Map<string, LoginUsageHeadline> {
  return new Map(rows.map((l) => [l.id, usageSummaryHeadline(l.usage, l.mode)]));
}

describe('Logins summary strip', () => {
  const now = Date.parse('2026-11-28T00:00:00Z');

  it('counts signed-in logins and finds the active login closest to each limit', () => {
    const rows = [
      login({ id: 'a', accountEmail: 'a@example.com', usage: usage(10, 40) }),
      login({ id: 'b', accountEmail: 'b@example.com', usage: usage(90, 20) }),
      login({ id: 'c', accountEmail: 'c@example.com', usage: usage(99, 99), active: false }),
      login({ id: 'd', accountEmail: 'd@example.com', status: 'SignedOut' }),
    ];
    const summary = summarizeLogins(rows, headlines(rows), now);
    expect(summary.total).toBe(4);
    expect(summary.signedIn).toBe(3);
    // The drained login is never "closest": it takes no work.
    expect(summary.closestWeekly).toMatchObject({ leftPercent: 60 });
    expect(summary.closestWeekly?.login.id).toBe('a');
    expect(summary.closestFiveHour?.login.id).toBe('b');
    expect(summary.closestFiveHour?.leftPercent).toBe(10);
  });

  it('lists the logins that need attention, most urgent first, and reports no usage as null', () => {
    const rows = [
      login({ id: 'soon', loginExpiresUtc: '2026-11-30T00:00:00Z' }),
      login({ id: 'out', status: 'SignedOut' }),
      login({ id: 'exp', status: 'Expired' }),
    ];
    const summary = summarizeLogins(rows, headlines(rows), now);
    expect(summary.attention.map((a) => [a.login.id, a.reason])).toEqual([['out', 'signedOut'], ['exp', 'expired'], ['soon', 'expiring']]);
    expect(summary.closestWeekly).toBeNull();
  });

  it('accepts only known statuses from the URL', () => {
    expect(statusFromQuery('SignedOut')).toBe('SignedOut');
    expect(statusFromQuery('Bogus')).toBe('');
    expect(statusFromQuery(null)).toBe('');
  });
});

describe('Home sign-in alert', () => {
  it('opens the Logins tab filtered to the status the logins share', () => {
    expect(runtimeLoginAlerts({ signedOut: 2, expired: 0, expiring: 0, unreachable: 0 }, t)[0].link).toBe('/captains?tab=logins&status=SignedOut');
    expect(runtimeLoginAlerts({ signedOut: 0, expired: 1, expiring: 0, unreachable: 0 }, t)[0].link).toBe('/captains?tab=logins&status=Expired');
    expect(runtimeLoginAlerts({ signedOut: 1, expired: 1, expiring: 0, unreachable: 0 }, t)[0].link).toBe('/captains?tab=logins');
  });
});

describe('host names and sign-in notes', () => {
  it('uses the server host name when the Harbor list does not have it, and Admiral host for the Admiral', () => {
    expect(loginHostLabel('hbr_9', [], t, 'build-box')).toBe('build-box');
    expect(loginHostLabel('hbr_9', [{ id: 'hbr_9', name: 'studio-mac' }], t, 'build-box')).toBe('studio-mac');
    expect(loginHostLabel(null, [], t, 'Admiral')).toBe('Admiral host');
    expect(loginHostLabel('hbr_9', [], t)).toBe('hbr_9');
  });

  it('translates a note by its key when the catalog knows it, else keeps the English note', () => {
    const catalog: Record<string, string> = { 'runtimeLogin.note.signInAs': 'Melden Sie sich als {{account}} an.' };
    const tr = (key: string, params?: Record<string, string | number | null | undefined>) => (catalog[key] ? t(catalog[key], params) : key);
    const notes = localizedSignInNotes({
      notes: ['Sign in as work@example.net.', 'Second note.', 'Third note.'],
      noteKeys: ['runtimeLogin.note.signInAs', null, 'runtimeLogin.note.unknown'],
      noteValues: [{ account: 'work@example.net' }, {}, {}],
    }, tr);
    expect(notes).toEqual(['Melden Sie sich als work@example.net an.', 'Second note.', 'Third note.']);
    expect(localizedSignInNotes({ notes: ['Only English.'] }, tr)).toEqual(['Only English.']);
  });
});

describe('strategy terms', () => {
  it('says Lowest usage and Drain one login first on every surface', () => {
    for (const map of [selectionStrategyKey, USAGE_SELECTION_STRATEGY_KEYS, STRATEGY_TEXT]) {
      expect(map.MostRemainingAllowance).toBe('Lowest usage');
      expect(map.MostUsedAllowance).toBe('Drain one login first');
      expect(map.FirstAvailable).toBe('First available');
    }
  });
});
