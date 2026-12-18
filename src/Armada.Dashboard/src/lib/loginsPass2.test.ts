import { describe, expect, it } from 'vitest';
import type { RuntimeLogin, RuntimeLoginOverview, RuntimeLoginSummary } from 'armada-ai-client/types/models';
import { loginsSummaryFromOverview, statusFromQuery } from './loginsTab';
import { ApiError, NetworkError, TimeoutError } from 'armada-ai-client';
import { localizedSignInNotes, loginAttention, loginFailureText, loginHostLabel } from './runtimeLogins';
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

function brief(id: string, status: RuntimeLoginSummary['status'] = 'SignedIn'): RuntimeLoginSummary {
  return { id, name: id, runtime: 'ClaudeCode', harborId: null, hostName: 'Admiral', mode: 'ConfigDirectory', accountEmail: id + '@example.com', status, active: true };
}

function overview(over: Partial<RuntimeLoginOverview> = {}): RuntimeLoginOverview {
  return {
    total: 0, active: 0, signedIn: 0, byStatus: [], byRuntime: [], byHost: [], attentionCount: 0, attention: [],
    closestWeekly: null, closestFiveHour: null, expiryWarningDays: 7, computedUtc: '2026-11-28T00:00:00Z', ...over,
  };
}

describe('Logins summary strip (one summary request, UX2-21)', () => {
  it('reads the counts and the login closest to each limit from the summary route', () => {
    const summary = loginsSummaryFromOverview(overview({
      total: 4, active: 3, signedIn: 3, byStatus: [{ status: 'SignedIn', count: 3 }, { status: 'SignedOut', count: 1 }],
      closestWeekly: { login: brief('a'), leftPercent: 60, resetsUtc: '2026-12-02T00:00:00Z' },
      closestFiveHour: { login: brief('b'), leftPercent: 10 },
    }));
    expect(summary.total).toBe(4);
    expect(summary.signedIn).toBe(3);
    expect(summary.signedOut).toBe(1);
    expect(summary.closestWeekly).toMatchObject({ leftPercent: 60, resetsUtc: '2026-12-02T00:00:00Z' });
    expect(summary.closestWeekly?.login.id).toBe('a');
    expect(summary.closestFiveHour?.login.id).toBe('b');
    expect(summary.closestFiveHour?.resetsUtc).toBeNull();
  });

  it('maps the attention reasons in the server order, keeps the full count, and reports no usage as null', () => {
    const summary = loginsSummaryFromOverview(overview({
      total: 30, attentionCount: 30,
      attention: [
        { login: brief('out', 'SignedOut'), reason: 'SignedOut' },
        { login: brief('exp', 'Expired'), reason: 'Expired' },
        { login: brief('soon'), reason: 'Expiring', loginExpiresUtc: '2026-11-30T00:00:00Z' },
      ],
    }));
    expect(summary.attention.map((a) => [a.login.id, a.reason])).toEqual([['out', 'signedOut'], ['exp', 'expired'], ['soon', 'expiring']]);
    expect(summary.attentionCount).toBe(30);
    expect(summary.closestWeekly).toBeNull();
  });

  it('the attention rule the server applies matches the shared one', () => {
    const now = Date.parse('2026-11-28T00:00:00Z');
    expect(loginAttention(login({ status: 'SignedOut' }), now)).toBe('signedOut');
    expect(loginAttention(login({ loginExpiresUtc: '2026-11-30T00:00:00Z' }), now)).toBe('expiring');
    expect(loginAttention(login({ renewalFailureStreak: 2 }), now)).toBe('renewalFailing');
    expect(loginAttention(login({ usage: usage(10, 40) }), now)).toBeNull();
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

  it('translates each note from its catalog template and parameters, else shows the English text', () => {
    const catalog: Record<string, string> = { 'Sign in as {{account}} in the browser, then verify the login.': 'Melden Sie sich im Browser als {{account}} an und prüfen Sie dann die Anmeldung.' };
    const tr = (key: string, params?: Record<string, string | number | null | undefined>) => t(catalog[key] ?? key, params);
    const notes = localizedSignInNotes({
      notes: ['Sign in as work@example.net in the browser, then verify the login.', 'A note with no template.'],
      noteDetails: [
        { key: 'runtimeLogins.signIn.signInAs', template: 'Sign in as {{account}} in the browser, then verify the login.', parameters: { account: 'work@example.net' }, text: 'Sign in as work@example.net in the browser, then verify the login.' },
        { key: null, template: null, parameters: null, text: 'A note with no template.' },
      ],
    }, tr);
    expect(notes).toEqual(['Melden Sie sich im Browser als work@example.net an und prüfen Sie dann die Anmeldung.', 'A note with no template.']);
    // An older server sends only the English notes.
    expect(localizedSignInNotes({ notes: ['Only English.'] }, tr)).toEqual(['Only English.']);
  });
});

describe('failure text (UX2-18)', () => {
  it('says what to do next when the server sends no reason, and keeps a reason it sends', () => {
    expect(loginFailureText(new ApiError('500: ', 500, null), 'Save failed.', t))
      .toBe('Save failed. The Admiral answered 500 without a reason. Check the Admiral log, then try again.');
    expect(loginFailureText(new NetworkError('Failed to fetch', null), 'Save failed.', t))
      .toBe('Save failed. Check the connection to the Admiral, then try again.');
    expect(loginFailureText(new TimeoutError(), 'Save failed.', t))
      .toBe('Save failed. Check the connection to the Admiral, then try again.');
    expect(loginFailureText(new ApiError('Name is required.', 400, null), 'Save failed.', t)).toBe('Name is required.');
    expect(loginFailureText(new ApiError('x', 409, { code: 'RuntimeLoginBusy' }), 'Save failed.', t))
      .toBe('Missions are running on this login. Drain it, wait for them to finish, then try again.');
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
