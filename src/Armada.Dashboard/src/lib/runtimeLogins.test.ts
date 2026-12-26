import { describe, expect, it } from 'vitest';
import { ApiError } from 'armada-ai-client';
import type { RuntimeLogin, UsageSnapshotView, UsageWindow } from 'armada-ai-client/types/models';
import {
  addLoginFormError, bindingUsedPercent, buildAdoptRequest, buildCreateLoginRequest, candidateSuggestedName, captainLoginText, captainNameBesideLogin,
  emptyAddLoginForm, installedRuntimes, isHarnessRuntime, loginAttention, loginBlocksCaptains, loginHostLabel, loginIdentity,
  loginSecondary, loginStatusTone, loginsForCaptain, loginUsageHeadline, orderSignInCommands, remainingPercent, runtimeLabel,
  runtimeLoginErrorDetail, runtimeLoginErrorText,
} from './runtimeLogins';

const t = (s: string, p?: Record<string, string | number | null | undefined>) => s.replace(/\{\{(\w+)\}\}/g, (_, k) => String(p?.[k] ?? ''));

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: 'personal@example.com', status: 'SignedIn', active: true, createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
    ...over,
  };
}

function win(name: string, usedPercent: number | null, windowMinutes: number | null = null): UsageWindow {
  return { name, usedPercent, used: null, limit: null, unit: null, windowMinutes, resetsUtc: '2026-11-28T18:00:00Z', model: null, scope: null, coverageNote: null };
}

function snap(capturedUtc: string, windows: UsageWindow[], status: UsageSnapshotView['status'] = 'Ok', stale = false): UsageSnapshotView {
  return {
    id: capturedUtc, tenantId: null, hostId: null, harborId: null, runtime: 'ClaudeCode', provider: null, accountKey: null, captainIds: [],
    capturedUtc, status, errorCode: null, windows, stale, observedUtc: capturedUtc, requestedIntervalSeconds: 300, effectiveIntervalSeconds: 300, capabilityReason: null,
  };
}

describe('runtime login labels and status', () => {
  it('labels runtimes and knows the harnesses', () => {
    expect(runtimeLabel('ClaudeCode')).toBe('Claude Code');
    expect(runtimeLabel('Mystery')).toBe('Mystery');
    expect(runtimeLabel(null)).toBe('');
    expect(isHarnessRuntime('Codex')).toBe(true);
    expect(isHarnessRuntime('ApiEndpoint')).toBe(false);
  });

  it('maps status to a tone and says when captains are blocked', () => {
    expect(loginStatusTone('SignedIn')).toBe('ok');
    expect(loginStatusTone('SignedOut')).toBe('danger');
    expect(loginStatusTone('Unreachable')).toBe('warning');
    expect(loginStatusTone('Unverified')).toBe('neutral');
    expect(loginBlocksCaptains(login({ status: 'Expired' }))).toBe(true);
    expect(loginBlocksCaptains(login({ active: false }))).toBe(true);
    expect(loginBlocksCaptains(login())).toBe(false);
    expect(loginBlocksCaptains(null)).toBe(false);
  });

  it('finds the attention reason, including expiring soon and failing renewal', () => {
    const now = Date.parse('2026-11-28T00:00:00Z');
    expect(loginAttention(login({ status: 'SignedOut' }), now)).toBe('signedOut');
    expect(loginAttention(login({ status: 'Error' }), now)).toBe('error');
    expect(loginAttention(login({ loginExpiresUtc: '2026-12-01T00:00:00Z' }), now, 7)).toBe('expiring');
    expect(loginAttention(login({ loginExpiresUtc: '2027-01-01T00:00:00Z' }), now, 7)).toBeNull();
    expect(loginAttention(login({ renewalFailureStreak: 2 }), now)).toBe('renewalFailing');
    expect(loginAttention(login(), now)).toBeNull();
  });

  it('puts the account email first and the name second', () => {
    expect(loginIdentity(login())).toBe('personal@example.com');
    expect(loginSecondary(login())).toBe('Personal');
    expect(loginSecondary(login({ name: 'personal@example.com' }))).toBeNull();
    expect(loginIdentity(login({ accountEmail: null }))).toBe('Personal');
    expect(loginSecondary(login({ accountEmail: null }))).toBeNull();
  });

  it('drops the account from a captain name only beside a shown login', () => {
    const email = 'personal@example.com';
    expect(captainNameBesideLogin('Claude Code (personal@example.com)', email)).toBe('Claude Code');
    expect(captainNameBesideLogin('Claude Code (Personal@Example.com) ', email)).toBe('Claude Code');
    expect(captainNameBesideLogin('Claude Code (personal@example.com)', 'Personal')).toBe('Claude Code');
    expect(captainNameBesideLogin('Claude Code (Personal)', 'Personal')).toBe('Claude Code');
    expect(captainNameBesideLogin('Claude Code (Team (EU))', 'Team (EU)')).toBe('Claude Code');
    expect(captainNameBesideLogin('Claude Code (fast) (personal@example.com)', email)).toBe('Claude Code (fast)');
    for (const kept of ['Claude Code (fast)', 'Claude Code', 'Claude (personal@example.com) two', '(personal@example.com)', '']) {
      expect(captainNameBesideLogin(kept, email)).toBe(kept);
    }
    for (const none of [null, undefined, '', ' ']) {
      expect(captainNameBesideLogin('Claude Code (personal@example.com)', none)).toBe('Claude Code (personal@example.com)');
    }
  });

  it('labels hosts', () => {
    expect(loginHostLabel(null, [], t)).toBe('Admiral host');
    expect(loginHostLabel('hbr_1', [{ id: 'hbr_1', name: 'studio-mac' }], t)).toBe('studio-mac');
    expect(loginHostLabel('hbr_2', [], t)).toBe('hbr_2');
  });

  it('orders sign-in commands by the host platform', () => {
    const commands = [{ shell: 'Posix' as const, command: 'a' }, { shell: 'Cmd' as const, command: 'c' }, { shell: 'PowerShell' as const, command: 'p' }];
    expect(orderSignInCommands(commands, 'Windows').map((c) => c.shell)).toEqual(['PowerShell', 'Cmd', 'Posix']);
    expect(orderSignInCommands(commands, 'Linux').map((c) => c.shell)).toEqual(['Posix', 'PowerShell', 'Cmd']);
  });
});

describe('installed harnesses on a host', () => {
  it('reads a Harbor from its capabilities', () => {
    const states = installedRuntimes({ harbor: { capabilities: [{ name: 'ClaudeCode', available: true, detail: '/usr/bin/claude' }, { name: 'Codex', available: false, detail: 'not found' }] } });
    expect(states.find((s) => s.runtime === 'ClaudeCode')?.installed).toBe(true);
    expect(states.find((s) => s.runtime === 'Codex')?.installed).toBe(false);
    expect(states.find((s) => s.runtime === 'Gemini')?.installed).toBeNull();
  });

  it('reads the Admiral host from doctor checks and discovery', () => {
    const states = installedRuntimes({
      harbor: null,
      doctor: [{ name: 'Claude Code', status: 'Pass', message: 'found' }, { name: 'Codex', status: 'Warn', message: 'not found' }],
      candidates: [{ runtime: 'Antigravity', mode: 'HostDefault', status: 'SignedIn', probedUtc: '2026-11-28T00:00:00Z' }],
    });
    expect(states.find((s) => s.runtime === 'ClaudeCode')?.installed).toBe(true);
    expect(states.find((s) => s.runtime === 'Codex')?.installed).toBe(false);
    expect(states.find((s) => s.runtime === 'Antigravity')?.installed).toBe(true);
    expect(states.find((s) => s.runtime === 'Pi')?.installed).toBeNull();
  });
});

describe('usage headline per login', () => {
  it('is empty when nothing was captured', () => {
    expect(loginUsageHeadline([])).toMatchObject({ fiveHour: null, weekly: null, status: null });
    expect(loginUsageHeadline(null, 'ApiKey').apiKey).toBe(true);
  });

  it('takes the freshest usable snapshot and its five-hour and weekly windows', () => {
    const older = snap('2026-11-28T10:00:00Z', [win('five_hour', 10), win('seven_day', 20)]);
    const newer = snap('2026-11-28T11:00:00Z', [win('five_hour', 40), win('seven_day', 80), win('seven_day_opus', 99)]);
    const failed = snap('2026-11-28T12:00:00Z', [], 'Failed');
    const headline = loginUsageHeadline([older, failed, newer]);
    expect(headline.fiveHour?.usedPercent).toBe(40);
    expect(headline.weekly?.usedPercent).toBe(80);
    expect(headline.capturedUtc).toBe('2026-11-28T11:00:00Z');
    expect(bindingUsedPercent(headline)).toBe(80);
  });

  it('recognizes Codex windows by their minutes', () => {
    const headline = loginUsageHeadline([snap('2026-11-28T11:00:00Z', [win('primary', 5, 300), win('secondary', 50, 10080)])]);
    expect(headline.fiveHour?.usedPercent).toBe(5);
    expect(headline.weekly?.usedPercent).toBe(50);
  });

  it('computes remaining percent and treats unknown as null', () => {
    expect(remainingPercent(win('five_hour', 38))).toBe(62);
    expect(remainingPercent(win('five_hour', 120))).toBe(0);
    expect(remainingPercent(win('five_hour', null))).toBeNull();
    expect(remainingPercent(null)).toBeNull();
    expect(bindingUsedPercent(loginUsageHeadline([]))).toBeNull();
  });
});

describe('add login wizard requests', () => {
  it('validates the form', () => {
    const form = emptyAddLoginForm();
    expect(addLoginFormError(form)).toBe('Choose a harness.');
    expect(addLoginFormError({ ...form, runtime: 'ClaudeCode' })).toBe('Give the login a name.');
    expect(addLoginFormError({ ...form, runtime: 'ClaudeCode', name: 'x'.repeat(65) })).toBe('The name can be at most 64 characters.');
    expect(addLoginFormError({ ...form, runtime: 'ClaudeCode', name: 'A', method: 'apiKey' })).toBe('Paste the API key.');
    expect(addLoginFormError({ ...form, runtime: 'Cursor', name: 'A', method: 'apiKey', apiKey: 'k' })).toBe('This harness does not take an API key login.');
    expect(addLoginFormError({ ...form, runtime: 'Codex', name: 'A', method: 'directory' })).toBe('Enter the directory on the host.');
    expect(addLoginFormError({ ...form, runtime: 'Codex', name: 'A', maxConcurrentMissions: '65' })).toMatch(/1 to 64/);
    expect(addLoginFormError({ ...form, runtime: 'Codex', name: 'A', maxConcurrentMissions: '2' })).toBeNull();
  });

  it('builds the create request for each method', () => {
    const base = { ...emptyAddLoginForm(), runtime: 'ClaudeCode', name: ' Personal ' };
    expect(buildCreateLoginRequest(base)).toEqual({ name: 'Personal', runtime: 'ClaudeCode', mode: 'ConfigDirectory' });
    expect(buildCreateLoginRequest({ ...base, method: 'apiKey', apiKey: ' sk-test ', harborId: 'hbr_1' }))
      .toEqual({ name: 'Personal', runtime: 'ClaudeCode', mode: 'ApiKey', apiKey: 'sk-test', harborId: 'hbr_1' });
    expect(buildCreateLoginRequest({ ...base, method: 'directory', configDirectory: '~/.armada/logins/work', maxConcurrentMissions: '2', notes: ' n ' }))
      .toEqual({ name: 'Personal', runtime: 'ClaudeCode', mode: 'ConfigDirectory', configDirectory: '~/.armada/logins/work', maxConcurrentMissions: 2, notes: 'n' });
  });

  it('builds the adopt request and names candidates', () => {
    expect(buildAdoptRequest(' Work ', 'Codex', '', null)).toEqual({ name: 'Work', runtime: 'Codex', harborId: undefined, mode: 'HostDefault', configDirectory: undefined });
    expect(buildAdoptRequest('Work', 'Codex', 'hbr_1', { mode: 'ConfigDirectory', configDirectory: '~/.armada/logins/work' }))
      .toEqual({ name: 'Work', runtime: 'Codex', harborId: 'hbr_1', mode: 'ConfigDirectory', configDirectory: '~/.armada/logins/work' });
    expect(candidateSuggestedName({ runtime: 'Codex', mode: 'HostDefault', status: 'SignedIn', accountEmail: 'codex-a@example.com', probedUtc: '' }, t)).toBe('codex-a@example.com');
    expect(candidateSuggestedName({ runtime: 'Codex', mode: 'HostDefault', status: 'SignedIn', probedUtc: '' }, t)).toBe('Codex host default');
    expect(candidateSuggestedName({ runtime: 'Codex', mode: 'ConfigDirectory', status: 'SignedIn', probedUtc: '' }, t)).toBe('Codex login');
  });
});

describe('captains and errors', () => {
  it('lists the logins a captain may bind', () => {
    const logins = [
      login({ id: 'a', accountEmail: 'work@example.net' }),
      login({ id: 'b', accountEmail: 'foundation@example.org', active: false }),
      login({ id: 'c', runtime: 'Codex' }),
      login({ id: 'd', harborId: 'hbr_1' }),
      login({ id: 'e', accountEmail: 'personal@example.com' }),
    ];
    expect(loginsForCaptain(logins, 'ClaudeCode', null).map((l) => l.id)).toEqual(['e', 'a', 'b']);
    expect(loginsForCaptain(logins, 'ClaudeCode', 'hbr_1').map((l) => l.id)).toEqual(['d']);
  });

  it('describes a captain login', () => {
    expect(captainLoginText({ loginId: null, login: null }, t)).toBe('Host default login');
    expect(captainLoginText({ loginId: 'rlg_9', login: null }, t)).toBe('rlg_9');
    expect(captainLoginText({ loginId: 'rlg_1', login: { id: 'rlg_1', name: 'P', runtime: 'ClaudeCode', hostName: 'Admiral', mode: 'ConfigDirectory', accountEmail: 'personal@example.com', status: 'SignedOut', active: true } }, t))
      .toBe('personal@example.com (Signed out)');
  });

  it('reads login error details', () => {
    const err = new ApiError('in use', 409, { code: 'RuntimeLoginInUse', captainIds: ['cpt_1'] });
    expect(runtimeLoginErrorDetail(err)).toEqual({ code: 'RuntimeLoginInUse', loginId: null, reason: null, captainIds: ['cpt_1'], runningMissionIds: [] });
    expect(runtimeLoginErrorDetail(new Error('x'))).toBeNull();
    expect(runtimeLoginErrorDetail(new ApiError('x', 400, null))).toBeNull();
    expect(runtimeLoginErrorText('RuntimeLoginBusy')).toMatch(/Drain/);
    expect(runtimeLoginErrorText('Other')).toBeNull();
  });
});
