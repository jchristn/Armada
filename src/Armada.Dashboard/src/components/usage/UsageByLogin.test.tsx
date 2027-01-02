import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import AccountLimitsTable from './AccountLimitsTable';
import CaptainUsageCell from './CaptainUsageCell';
import { loginsOfCaptains, loginsOfUsage } from './useCaptainLogins';
import { getUsageLatest, listRuntimeLoginCaptains, listRuntimeLogins } from 'armada-ai-client';
import type { Captain, EnumerationResult, RuntimeLogin, UsageSnapshotView } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', () => ({ getUsageLatest: vi.fn(), listRuntimeLogins: vi.fn(), listRuntimeLoginCaptains: vi.fn() }));
vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  const value = {
    locale: 'en',
    t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
    formatDateTime: (v: string | null | undefined) => v ?? '',
    formatRelativeTime: (v: string | null | undefined) => (v ? 'recently' : ''),
  };
  return { useLocale: () => value };
});
vi.mock('../../context/WebSocketContext', () => ({ useUsageRevision: () => 0 }));

function page<T>(objects: T[]): EnumerationResult<T> {
  return { success: true, totalRecords: objects.length, objects, totalMs: 1 };
}
const login = (id: string, accountEmail: string): RuntimeLogin => ({
  id, name: id, runtime: 'ClaudeCode', hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false, accountEmail, status: 'SignedIn', active: true,
  createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
});
function view(id: string, captainIds: string[]): UsageSnapshotView {
  return {
    id, tenantId: 'default', hostId: 'admiral', harborId: null, runtime: 'ClaudeCode', provider: 'anthropic', accountKey: `acct_${id}`, captainIds,
    capturedUtc: '2026-11-28T10:00:00Z', status: 'Ok', errorCode: null,
    windows: [{ name: 'five_hour', usedPercent: 40, used: null, limit: null, unit: null, windowMinutes: 300, resetsUtc: null, model: null, scope: null, coverageNote: null }],
    stale: false, observedUtc: '2026-11-28T10:00:00Z', requestedIntervalSeconds: 300, effectiveIntervalSeconds: 300, capabilityReason: null,
  };
}

describe('usage grouped by runtime login', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.mocked(getUsageLatest).mockReset().mockResolvedValue(page([view('u1', ['cpt_w']), view('u2', ['cpt_none']), view('u3', ['cpt_p'])]));
    vi.mocked(listRuntimeLogins).mockReset().mockResolvedValue(page([login('rlg_w', 'work@example.net'), login('rlg_p', 'personal@example.com')]));
    vi.mocked(listRuntimeLoginCaptains).mockReset().mockImplementation(async (id: string) => page([{ id: id === 'rlg_w' ? 'cpt_w' : 'cpt_p' } as Captain]));
  });

  it('labels each account with the login its captains run as and groups the page by login', async () => {
    render(<MemoryRouter><AccountLimitsTable /></MemoryRouter>);
    const table = await screen.findByRole('table', { name: 'Limits grouped by account and host' });
    expect(await within(table).findByRole('link', { name: 'work@example.net' })).toHaveAttribute('href', '/captains/logins/rlg_w');
    expect(within(table).getByRole('link', { name: 'personal@example.com' })).toBeInTheDocument();
    expect(within(table).getByText('Host default login')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('checkbox', { name: 'Group by login' }));
    await waitFor(() => {
      const order = within(table).getAllByRole('row').slice(1).map((row) => row.querySelector('[data-col="login"]')?.textContent);
      expect(order).toEqual(['personal@example.com', 'work@example.net', 'Host default login']);
    });
  });

  it('hides the login column and the grouping when the server has no logins', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([]));
    render(<MemoryRouter><AccountLimitsTable /></MemoryRouter>);
    await screen.findAllByRole('progressbar');
    expect(screen.queryByRole('checkbox', { name: 'Group by login' })).toBeNull();
    expect(screen.queryByRole('columnheader', { name: /Login/ })).toBeNull();
  });

  it('keeps usage working when the login routes fail', async () => {
    vi.mocked(listRuntimeLogins).mockRejectedValue(new Error('404'));
    render(<MemoryRouter><AccountLimitsTable /></MemoryRouter>);
    expect(await screen.findAllByRole('progressbar')).toHaveLength(3);
  });

  it('finds the distinct logins of a row', () => {
    const map = new Map([['a', login('rlg_1', 'personal@example.com')], ['b', login('rlg_1', 'personal@example.com')], ['c', login('rlg_2', 'work@example.net')]]);
    expect(loginsOfCaptains(['a', 'b', 'c', 'd'], map).map((l) => l.id)).toEqual(['rlg_1', 'rlg_2']);
    expect(loginsOfCaptains(null, map)).toEqual([]);
  });

  it('attributes a row to the login it was captured under, not to a captain rebound later (UX2-T19)', () => {
    const work = login('rlg_1', 'work@example.net');
    const second = login('rlg_2', 'second@example.com');
    const map = { byCaptain: new Map([['cpt_a', second]]), byId: new Map([['rlg_1', work], ['rlg_2', second]]) };
    expect(loginsOfUsage({ loginId: 'rlg_1', captainIds: ['cpt_a'] }, map).map((l) => l.id)).toEqual(['rlg_1']);
    expect(loginsOfUsage({ loginId: null, captainIds: ['cpt_a'] }, map)).toEqual([]);
    expect(loginsOfUsage({ captainIds: ['cpt_a'] }, map).map((l) => l.id)).toEqual(['rlg_2']);
  });

  it('adds the login to the captains table usage cell tooltip', () => {
    const captain = { id: 'cpt_w', name: 'w', runtime: 'ClaudeCode', usageCaptureActive: true, login: { id: 'rlg_w', name: 'Work', runtime: 'ClaudeCode', hostName: 'Admiral', mode: 'ConfigDirectory', accountEmail: 'work@example.net', status: 'SignedIn', active: true } } as unknown as Captain;
    render(<MemoryRouter><CaptainUsageCell captain={captain} views={[view('u1', ['cpt_w'])]} status="ready" /></MemoryRouter>);
    expect(screen.getByRole('link')).toHaveAttribute('title', expect.stringContaining('Login: work@example.net.'));
  });

  it('judges an Antigravity captain by the limits of its own model group', () => {
    const limit = (name: string, usedPercent: number) => ({ name, usedPercent, used: null, limit: null, unit: 'percent', windowMinutes: 10080, resetsUtc: null, model: null, scope: null, coverageNote: null });
    const views = [{ ...view('u1', ['cpt_w']), runtime: 'Antigravity', windows: [limit('gemini-weekly', 30), limit('3p-weekly', 100)] } as UsageSnapshotView];
    const cell = (model: string | null) => <MemoryRouter><CaptainUsageCell captain={{ id: 'cpt_w', name: 'w', runtime: 'Antigravity', model, usageCaptureActive: true } as unknown as Captain} views={views} status="ready" /></MemoryRouter>;
    const { rerender } = render(cell('gemini-4-neon-high'));
    expect(screen.getByRole('link')).toHaveTextContent('70% left · Weekly (Gemini Models)');
    rerender(cell('claude-opus-5-5-high'));
    expect(screen.getByRole('link')).toHaveTextContent('0% left · Weekly (Claude and GPT models)');
    rerender(cell(null));
    expect(screen.getByRole('link')).toHaveTextContent('0% left · Weekly (Claude and GPT models)');
  });
});
