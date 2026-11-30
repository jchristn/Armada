import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import RuntimeLogins from './RuntimeLogins';
import { ApiError, getRuntimeLoginsSummary, getRuntimeLoginUsage, listCaptains, listHarbors, listRuntimeLoginCaptains, listRuntimeLogins, verifyRuntimeLogin } from '../api/client';
import { LIVE_REFRESH_DEBOUNCE_MS } from '../lib/useLiveRefresh';
import type { RuntimeLogin, RuntimeLoginOverview, RuntimeLoginSummary, WebSocketMessage } from '../types/models';

vi.mock('../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../api/client')>()),
  listRuntimeLogins: vi.fn(),
  getRuntimeLoginsSummary: vi.fn(),
  getRuntimeLoginUsage: vi.fn(),
  listRuntimeLoginCaptains: vi.fn(),
  listCaptains: vi.fn(),
  listHarbors: vi.fn(),
  verifyRuntimeLogin: vi.fn(),
  getDoctor: vi.fn(async () => []),
  discoverRuntimeLogins: vi.fn(async () => ({ discoveredUtc: '', candidates: [] })),
}));

vi.mock('../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../i18n/runtime');
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  const value = { t, locale: 'en', formatDateTime: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => (v ? `ago(${v})` : '') };
  return { useLocale: () => value };
});

const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));

const auth = { isAdmin: false, isTenantAdmin: true };
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));

const handlers = new Set<(message: WebSocketMessage) => void>();
vi.mock('../context/WebSocketContext', () => ({
  useWebSocket: () => ({ connected: true, reconnectCount: 0, send: vi.fn(), subscribe: (h: (m: WebSocketMessage) => void) => { handlers.add(h); return () => handlers.delete(h); } }),
}));

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: 'personal@example.com', status: 'SignedIn', active: true, createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
    lastVerifiedUtc: '2026-11-28T00:00:00Z', ...over,
  };
}

function page(objects: RuntimeLogin[]) {
  return { success: true, pageNumber: 1, pageSize: 25, totalPages: 1, totalRecords: objects.length, totalMs: 1, objects };
}

const usageSummary = {
  fiveHourUsedPercent: 38, fiveHourResetsUtc: '2026-11-28T15:00:00Z', weeklyUsedPercent: 10, weeklyResetsUtc: '2026-12-02T00:00:00Z',
  remainingPercent: 62, band: 'Comfortable' as const, observedUtc: '2026-11-28T10:00:00Z', stale: false, status: 'Ok' as const, snapshotCount: 1,
};

const usageSnap = {
  id: 'u', tenantId: null, hostId: null, harborId: null, runtime: 'ClaudeCode', provider: null, accountKey: null, captainIds: [], capturedUtc: '2026-11-28T10:00:00Z',
  status: 'Ok' as const, errorCode: null, stale: false, observedUtc: null, requestedIntervalSeconds: 300, effectiveIntervalSeconds: 300, capabilityReason: null,
  windows: [
    { name: 'five_hour', usedPercent: 38, used: null, limit: null, unit: null, windowMinutes: 300, resetsUtc: '2026-11-28T15:00:00Z', model: null, scope: null, coverageNote: null },
    { name: 'seven_day', usedPercent: 10, used: null, limit: null, unit: null, windowMinutes: 10080, resetsUtc: '2026-12-02T00:00:00Z', model: null, scope: null, coverageNote: null },
  ],
};

function brief(over: Partial<RuntimeLoginSummary> = {}): RuntimeLoginSummary {
  return { id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostName: 'Admiral', mode: 'ConfigDirectory', accountEmail: 'personal@example.com', status: 'SignedIn', active: true, ...over };
}

function overview(over: Partial<RuntimeLoginOverview> = {}): RuntimeLoginOverview {
  return {
    total: 0, active: 0, signedIn: 0, byStatus: [], byRuntime: [], byHost: [], attentionCount: 0, attention: [],
    closestWeekly: null, closestFiveHour: null, expiryWarningDays: 7, computedUtc: '2026-11-28T00:00:00Z', ...over,
  };
}

function renderTab() {
  return render(
    <MemoryRouter initialEntries={['/captains?tab=logins']}>
      <Routes>
        <Route path="/captains" element={<RuntimeLogins />} />
        <Route path="/captains/logins/:id" element={<p>Detail page</p>} />
      </Routes>
    </MemoryRouter>,
  );
}

beforeEach(() => {
  vi.clearAllMocks();
  localStorage.clear();
  auth.isTenantAdmin = true;
  vi.mocked(listHarbors).mockResolvedValue([{ id: 'hbr_1', name: 'studio-mac' } as never]);
  vi.mocked(getRuntimeLoginUsage).mockResolvedValue({ loginId: 'rlg_1', captainIds: [], snapshots: [usageSnap], evaluatedUtc: '' });
  vi.mocked(getRuntimeLoginsSummary).mockResolvedValue(overview());
  vi.mocked(listRuntimeLoginCaptains).mockResolvedValue({ ...page([]), totalRecords: 2 } as never);
  vi.mocked(listCaptains).mockResolvedValue({ ...page([]), objects: [{ id: 'cpt_1', loginId: 'rlg_1' }, { id: 'cpt_2', loginId: 'rlg_1' }, { id: 'cpt_3', loginId: 'rlg_2' }, { id: 'cpt_4', loginId: 'rlg_2' }, { id: 'cpt_5', loginId: null }] } as never);
});

describe('Logins tab', () => {
  it('shows each login with its account first, status, host, usage and captain count', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login({ usage: usageSummary }), login({ id: 'rlg_2', name: 'Work', accountEmail: 'work@example.net', harborId: 'hbr_1', status: 'SignedOut', usage: usageSummary })]));
    renderTab();
    const table = await screen.findByRole('table', { name: 'Logins' });
    expect(await within(table).findByText('personal@example.com')).toHaveClass('login-identity-account');
    expect(within(table).getByText('work@example.net')).toBeInTheDocument();
    expect(screen.getByText('Signed out', { selector: '.login-status' })).toBeInTheDocument();
    expect(screen.getAllByText('studio-mac').length).toBeGreaterThan(0);
    expect(await screen.findAllByText('62% left')).toHaveLength(2);
    await waitFor(() => expect(screen.getAllByText('2')).toHaveLength(2));
    expect(listRuntimeLogins).toHaveBeenCalledWith({ pageNumber: 1, pageSize: 25, includeUsage: true, sortBy: 'Name', order: 'CreatedAscending' });
    // Usage comes with the list and captain counts from one captain list: no request per row.
    expect(getRuntimeLoginUsage).not.toHaveBeenCalled();
    expect(listRuntimeLoginCaptains).not.toHaveBeenCalled();
    expect(listCaptains).toHaveBeenCalledTimes(1);
  });

  it('sorts by usage on the server, one page per request', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    renderTab();
    await within(await screen.findByRole('table', { name: 'Logins' })).findByText('personal@example.com');
    fireEvent.click(screen.getByRole('button', { name: /Usage left/ }));
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ pageNumber: 1, pageSize: 25, sortBy: 'Usage', order: 'CreatedAscending', includeUsage: true })));
    fireEvent.click(screen.getByRole('button', { name: /Expires/ }));
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'LoginExpiresUtc' })));
  });

  it('sorts from the phone picker, which stands in for the headers the cards hide (UX3-5)', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    renderTab();
    await within(await screen.findByRole('table', { name: 'Logins' })).findByText('personal@example.com');
    const picker = screen.getByTestId('logins-phone-sort');
    expect(picker).toHaveValue('name');
    fireEvent.change(picker, { target: { value: 'usage' } });
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ pageNumber: 1, sortBy: 'Usage', order: 'CreatedAscending' })));
    fireEvent.change(picker, { target: { value: 'expiry' } });
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'LoginExpiresUtc', order: 'CreatedAscending' })));
  });

  it('shows the empty state with Add and Discover for admins', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([]));
    renderTab();
    expect(await screen.findByText('No logins yet: captains use the host default login. Add a login or discover existing ones.')).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: '+ Add login' }).length).toBe(2);
    fireEvent.click(screen.getByRole('button', { name: 'Discover existing logins' }));
    expect(await screen.findByRole('dialog')).toBeInTheDocument();
    expect(screen.getByText(/Which harness is the account for on/)).toBeInTheDocument();
  });

  it('shows loading, then an error with retry that sends the same request', async () => {
    let fail = true;
    vi.mocked(listRuntimeLogins).mockImplementation(async () => {
      if (fail) throw new ApiError('boom', 500, null);
      return page([login()]);
    });
    renderTab();
    expect(screen.getByText('Loading logins...')).toBeInTheDocument();
    expect(await screen.findByText('boom')).toBeInTheDocument();
    fail = false;
    fireEvent.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByText('personal@example.com')).toBeInTheDocument();
    // The table's retry repeats the table's request; the summary strip has its own small request (UX2-21).
    const tableCalls = vi.mocked(listRuntimeLogins).mock.calls;
    expect(tableCalls).toHaveLength(2);
    expect(tableCalls[0]).toEqual(tableCalls[1]);
    expect(getRuntimeLoginsSummary).toHaveBeenCalledTimes(1);
  });

  it('explains a host operations error in operator words', async () => {
    vi.mocked(listRuntimeLogins).mockRejectedValue(new ApiError('x', 503, { code: 'RuntimeLoginOperationsUnavailable' }));
    renderTab();
    expect(await screen.findByText(/cannot run login operations on hosts/)).toBeInTheDocument();
  });

  it('hides every write action from a viewer', async () => {
    auth.isTenantAdmin = false;
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    renderTab();
    await screen.findByText('personal@example.com');
    expect(screen.queryByRole('button', { name: '+ Add login' })).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Actions' }));
    const menu = await screen.findByRole('menu');
    const labels = within(menu).getAllByRole('menuitem').map((i) => i.textContent);
    expect(labels).toEqual(['View', 'View JSON']);
  });

  it('a viewer row click opens the login page', async () => {
    auth.isTenantAdmin = false;
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    renderTab();
    fireEvent.click(await screen.findByText('Signed in', { selector: '.login-status' }));
    expect(await screen.findByText('Detail page')).toBeInTheDocument();
  });

  it('offers the admin actions and verifies a login', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ status: 'SignedIn' }));
    renderTab();
    await screen.findByText('personal@example.com');
    fireEvent.click(screen.getByRole('button', { name: 'Actions' }));
    const menu = await screen.findByRole('menu');
    expect(within(menu).getAllByRole('menuitem').map((i) => i.textContent)).toEqual(['View', 'Edit', 'Verify', 'Sign-in help', 'Drain', 'View JSON', 'Delete']);
    fireEvent.click(within(menu).getByRole('menuitem', { name: 'Verify' }));
    await waitFor(() => expect(verifyRuntimeLogin).toHaveBeenCalledWith('rlg_1'));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('success', 'personal@example.com: Signed in'));
  });

  it('answers the daily questions above the table: signed in, needs attention, closest to each limit', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([
      login({ usage: usageSummary }),
      login({ id: 'rlg_2', name: 'Work', accountEmail: 'work@example.net', status: 'SignedOut', usage: { ...usageSummary, weeklyUsedPercent: 96, fiveHourUsedPercent: 20 } }),
    ]));
    const work = brief({ id: 'rlg_2', name: 'Work', accountEmail: 'work@example.net', status: 'SignedOut' });
    vi.mocked(getRuntimeLoginsSummary).mockResolvedValue(overview({
      total: 2, active: 2, signedIn: 1, byStatus: [{ status: 'SignedIn', count: 1 }, { status: 'SignedOut', count: 1 }],
      attentionCount: 1, attention: [{ login: work, reason: 'SignedOut' }],
      closestWeekly: { login: work, leftPercent: 4, resetsUtc: '2026-12-02T00:00:00Z' },
      closestFiveHour: { login: brief(), leftPercent: 62, resetsUtc: '2026-11-28T15:00:00Z' },
    }));
    renderTab();
    const signedIn = await screen.findByTestId('logins-summary-signed-in');
    expect(signedIn).toHaveTextContent('1 of 2');
    const attention = screen.getByTestId('logins-summary-attention');
    expect(within(attention).getByRole('link', { name: 'work@example.net' })).toHaveAttribute('href', '/captains/logins/rlg_2');
    expect(attention).toHaveTextContent('Signed out: sign in again on its host');
    const weekly = screen.getByTestId('logins-summary-weekly');
    expect(within(weekly).getByRole('link', { name: 'work@example.net' })).toBeInTheDocument();
    expect(weekly).toHaveTextContent('4% of the weekly limit left');
    expect(screen.getByTestId('logins-summary-five-hour')).toHaveTextContent('62% of the 5-hour limit left');
    // The fix sits next to the signed-out status: one click to the login page.
    const table = screen.getByRole('table', { name: 'Logins' });
    expect(within(table).getByRole('link', { name: 'Sign in again' })).toHaveAttribute('href', '/captains/logins/rlg_2');
  });

  it('offers Sign in again next to a sign-in that expires soon, not only after it has ended', async () => {
    const soon = new Date(Date.now() + 2 * 86400000).toISOString();
    const later = new Date(Date.now() + 25 * 86400000).toISOString();
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([
      login({ id: 'rlg_soon', name: 'Soon', accountEmail: 'soon@example.com', loginExpiresUtc: soon }),
      login({ id: 'rlg_later', name: 'Later', accountEmail: 'later@example.com', loginExpiresUtc: later }),
    ]));
    renderTab();
    const table = await screen.findByRole('table', { name: 'Logins' });
    await within(table).findByText('soon@example.com');
    expect(within(table).getByText('Sign-in expires soon')).toBeInTheDocument();
    const links = within(table).getAllByRole('link', { name: 'Sign in again' });
    expect(links).toHaveLength(1);
    expect(links[0]).toHaveAttribute('href', '/captains/logins/rlg_soon');
  });

  it('opens already filtered by the status in the URL', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    render(
      <MemoryRouter initialEntries={['/captains?tab=logins&status=SignedOut']}>
        <Routes><Route path="/captains" element={<RuntimeLogins />} /></Routes>
      </MemoryRouter>,
    );
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenCalledWith(expect.objectContaining({ status: 'SignedOut', pageNumber: 1 })));
    expect(screen.getByRole('combobox', { name: 'Status' })).toHaveValue('SignedOut');
  });

  it('sends the select filters to the server at once and the name filter after a pause', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    renderTab();
    await within(await screen.findByRole('table', { name: 'Logins' })).findByText('personal@example.com');
    fireEvent.change(screen.getByRole('combobox', { name: 'Status' }), { target: { value: 'SignedOut' } });
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ status: 'SignedOut', pageNumber: 1 })));
    fireEvent.change(screen.getByRole('combobox', { name: 'Host' }), { target: { value: 'admiral' } });
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ admiralHostOnly: true })));
    fireEvent.change(screen.getByRole('combobox', { name: 'Harness' }), { target: { value: 'Codex' } });
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ runtime: 'Codex' })));
    fireEvent.change(screen.getByRole('textbox', { name: 'Name contains' }), { target: { value: 'work' } });
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ name: 'work' })), { timeout: 2000 });
  });

  it('reloads when a login.changed event arrives', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]));
    renderTab();
    await screen.findByText('personal@example.com');
    const before = vi.mocked(listRuntimeLogins).mock.calls.length;
    vi.useFakeTimers();
    try {
      act(() => { for (const h of handlers) h({ type: 'login.changed', data: { loginId: 'rlg_1' } }); });
      await act(async () => { vi.advanceTimersByTime(LIVE_REFRESH_DEBOUNCE_MS + 10); });
    } finally {
      vi.useRealTimers();
    }
    await waitFor(() => expect(vi.mocked(listRuntimeLogins).mock.calls.length).toBeGreaterThan(before));
  });

  it('shows no usage yet and a failed captain count without breaking the row', async () => {
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login({ usage: { snapshotCount: 0, stale: true, band: 'Unknown' } })]));
    vi.mocked(listCaptains).mockRejectedValue(new Error('down'));
    renderTab();
    expect(await screen.findByText('No usage yet')).toBeInTheDocument();
    expect(screen.getByText('personal@example.com')).toBeInTheDocument();
    expect(await screen.findByTitle('Captain counts could not be loaded.')).toBeInTheDocument();
  });
});
