import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import AccountLimitsTable from './AccountLimitsTable';
import { getUsageLatest } from 'armada-ai-client';
import type { EnumerationResult, UsageSnapshotView } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', () => ({ getUsageLatest: vi.fn() }));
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

function view(overrides: Partial<UsageSnapshotView> = {}): UsageSnapshotView {
  return {
    id: 'usn_1', tenantId: 'default', hostId: 'hbr_laptop', harborId: 'hbr_laptop', runtime: 'ClaudeCode', provider: 'anthropic',
    accountKey: 'acct_1234567890abcdef', captainIds: ['cpt_a', 'cpt_b'], capturedUtc: '2026-10-01T13:00:00Z', status: 'Ok', errorCode: null,
    windows: [{ name: '5h', usedPercent: 82, used: null, limit: null, unit: null, windowMinutes: 300, resetsUtc: null, model: null, scope: null, coverageNote: null }],
    stale: false, observedUtc: '2026-10-01T13:00:00Z', requestedIntervalSeconds: 300, effectiveIntervalSeconds: 600, capabilityReason: null, ...overrides,
  };
}

function page(objects: UsageSnapshotView[]): EnumerationResult<UsageSnapshotView> {
  return { success: true, totalRecords: objects.length, objects, totalMs: 1 };
}

function renderTable(props: { provider?: string; accountKey?: string; hostId?: string } = {}) {
  return render(<MemoryRouter><AccountLimitsTable {...props} /></MemoryRouter>);
}

describe('AccountLimitsTable', () => {
  beforeEach(() => { vi.mocked(getUsageLatest).mockReset(); localStorage.clear(); });

  it('names member captains when the server knows them and keeps the ID for a deleted one', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([view({ captainNames: ['Ada', null] })]));
    renderTable();
    await waitFor(() => expect(screen.getByRole('link', { name: 'Ada' })).toHaveAttribute('href', '/captains/cpt_a?section=usage'));
    expect(screen.getByRole('link', { name: 'cpt_b' })).toHaveAttribute('href', '/captains/cpt_b?section=usage');
  });

  it('lists one row per account with member captains linking to their usage section', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([view()]));
    renderTable({ provider: 'anthropic', hostId: 'hbr_laptop' });
    await waitFor(() => expect(screen.getByRole('link', { name: 'cpt_a' })).toHaveAttribute('href', '/captains/cpt_a?section=usage'));
    expect(screen.getByRole('link', { name: 'cpt_b' })).toHaveAttribute('href', '/captains/cpt_b?section=usage');
    expect(getUsageLatest).toHaveBeenCalledWith({ provider: 'anthropic', accountKey: undefined, hostId: 'hbr_laptop', maxResults: 25, sortBy: 'updated', sortDirection: 'descending' });
    const table = screen.getByRole('table', { name: 'Limits grouped by account and host' });
    expect(within(table).getAllByRole('columnheader').map((header) => header.querySelector('.th-sort-label')?.textContent ?? header.textContent?.replace(/[⇅↕↑↓▲▼]/g, '').trim())).toEqual(['Captain', 'Host ID', 'Runtime', 'Limits', 'Updated', 'Resets']);
    expect(screen.getByRole('progressbar', { name: '5-hour limit usage' })).toHaveAttribute('aria-valuenow', '82');
    expect(screen.queryByText('600s')).toBeNull();
    const trigger = screen.getByRole('button', { name: /^Columns/ });
    await act(async () => { fireEvent.click(trigger); });
    fireEvent.click(within(screen.getByRole('menu', { name: 'Choose visible columns' })).getByRole('menuitemcheckbox', { name: /Interval/ }));
    expect(screen.getByText('600s').closest('td')).toHaveAttribute('title', 'Every 600s (requested 300s)');
    expect(screen.queryByText('acct_1234567890abcdef')).not.toBeInTheDocument();
  });

  it('shows Armada reservation estimates beside, never inside, observed usage', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([view({
      reservationEstimates: [{ windowName: '5h', windowMinutes: 300, model: null, activePercent: 4, unsettledPercent: 2 }], reservationUncertain: true,
    })]));
    renderTable();
    expect(await screen.findByText('Estimated Armada reservations: 4% running, 2% awaiting settlement (not provider usage)')).toBeInTheDocument();
    expect(screen.getByRole('progressbar', { name: '5-hour limit usage' })).toHaveAttribute('aria-valuenow', '82');
    expect(screen.getByText(/Captain selection treats it as uncertain until a fresh capture/)).toBeInTheDocument();
  });

  it('omits the estimate line when nothing is reserved', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([view({ reservationEstimates: [] })]));
    renderTable();
    await screen.findByRole('progressbar', { name: '5-hour limit usage' });
    expect(screen.queryByText(/Estimated Armada reservations/)).not.toBeInTheDocument();
  });

  it('copies the captain and host IDs from their cells', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } });
    vi.mocked(getUsageLatest).mockResolvedValue(page([view()]));
    renderTable();
    const captainCell = (await screen.findByRole('link', { name: 'cpt_a' })).closest('li')!;
    fireEvent.click(within(captainCell).getByRole('button', { name: 'Copy to clipboard' }));
    await waitFor(() => expect(writeText).toHaveBeenCalledWith('cpt_a'));
    const hostCell = screen.getByText('hbr_laptop').closest('td')!;
    fireEvent.click(within(hostCell).getByRole('button', { name: 'Copy to clipboard' }));
    await waitFor(() => expect(writeText).toHaveBeenCalledWith('hbr_laptop'));
  });

  it('keeps unsupported and auth-missing accounts distinct from fresh ones', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([
      view({ id: 'usn_u', status: 'Unsupported', windows: [], capabilityReason: 'No verified interface for this runtime.' }),
      view({ id: 'usn_m', status: 'AuthMissing', windows: [] }),
    ]));
    renderTable();
    await screen.findByText('No verified interface for this runtime.');
    expect(screen.getByText('Sign-in needed')).toBeInTheDocument();
    expect(screen.getByText('No verified interface for this runtime.')).toBeInTheDocument();
    expect(screen.queryByText('Fresh')).not.toBeInTheDocument();
  });

  it('names the agy version to install, also beside limits read before', async () => {
    const reason = 'agy on this host has no usable usage command; install agy 1.5.22 or later (agy update), then capture again';
    const old = { runtime: 'Antigravity' as const, status: 'Unsupported' as const, errorCode: 'RuntimeVersionUnsupported', capabilityReason: reason };
    vi.mocked(getUsageLatest).mockResolvedValue(page([view({ id: 'usn_never', accountId: 'a1', windows: [], ...old }), view({ id: 'usn_before', accountId: 'a2', ...old })]));
    renderTable();
    expect(await screen.findAllByText(reason)).toHaveLength(2);
    expect(screen.queryByText('Not available for this runtime')).not.toBeInTheDocument();
  });

  it('explains how to enable capture when empty and never shows zero usage', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([]));
    const { container } = renderTable();
    await waitFor(() => expect(screen.getByText('No account usage has been captured yet')).toBeInTheDocument());
    expect(screen.getByText(/Turn on usage capture in Settings/)).toBeInTheDocument();
    expect(container.textContent).not.toMatch(/\b0%/);
    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument();
  });

  it('shows a retryable error and reloads on Retry', async () => {
    vi.mocked(getUsageLatest).mockRejectedValueOnce(new Error('latest failed')).mockResolvedValueOnce(page([view()]));
    renderTable();
    await waitFor(() => expect(screen.getByText('latest failed')).toBeInTheDocument());
    fireEvent.click(screen.getByRole('button', { name: 'Retry' }));
    const table = await screen.findByRole('table', { name: 'Limits grouped by account and host' });
    expect(within(table).getByRole('link', { name: 'cpt_a' })).toBeInTheDocument();
    expect(getUsageLatest).toHaveBeenCalledTimes(2);
  });
  it('uses shared refresh, auto-refresh, sorting and table layout controls', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([view()]));
    renderTable();
    const table = await screen.findByRole('table');
    expect(table).toHaveClass('request-history-table');
    expect(table.closest('.request-history-table-wrap')).not.toBeNull();
    expect(screen.getByRole('combobox', { name: /Auto.refresh/i })).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Runtime' }));
    await waitFor(() => expect(getUsageLatest).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'runtime', sortDirection: 'ascending' })));
    const calls = vi.mocked(getUsageLatest).mock.calls.length;
    fireEvent.click(screen.getByRole('button', { name: 'Refresh' }));
    await waitFor(() => expect(getUsageLatest).toHaveBeenCalledTimes(calls + 1));
  });

  it('shows the soonest window reset in its own sortable column and hides Interval by default', async () => {
    const soon = new Date(Date.now() + 2 * 3600_000).toISOString();
    const later = new Date(Date.now() + 5 * 86400_000).toISOString();
    vi.mocked(getUsageLatest).mockResolvedValue(page([
      view({ id: 'usn_r', windows: [
        { name: '7d', usedPercent: 10, used: null, limit: null, unit: null, windowMinutes: 10080, resetsUtc: later, model: null, scope: null, coverageNote: null },
        { name: '5h', usedPercent: 82, used: null, limit: null, unit: null, windowMinutes: 300, resetsUtc: soon, model: null, scope: null, coverageNote: null },
      ] }),
    ]));
    renderTable();
    const table = await screen.findByRole('table');
    expect(within(table).queryByRole('button', { name: 'Interval' })).toBeNull();
    const resetCell = within(table).getByText('(5h)').closest('td')!;
    expect(resetCell).toHaveAttribute('title', expect.stringContaining('5h:'));
    fireEvent.click(screen.getByRole('button', { name: 'Resets' }));
    await waitFor(() => expect(getUsageLatest).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'resets', sortDirection: 'ascending' })));
    fireEvent.click(screen.getByRole('button', { name: 'Resets' }));
    await waitFor(() => expect(getUsageLatest).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'resets', sortDirection: 'descending' })));
  });

  it('sorts Limits by the allowance left: ascending asks the server for the most used account first', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([view()]));
    renderTable();
    await screen.findByRole('table');
    const button = () => screen.getByRole('button', { name: 'Limits' });
    const header = () => button().closest('th')!;
    expect(header()).toHaveAttribute('aria-sort', 'none');

    fireEvent.click(button());
    await waitFor(() => expect(getUsageLatest).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'limits', sortDirection: 'descending' })));
    expect(header()).toHaveAttribute('aria-sort', 'ascending');
    expect(header().querySelector('.th-sort-icon')).toHaveTextContent('\u25B2');
    expect(button()).toHaveAttribute('title', 'Sorts by how much of the tightest limit is left. Ascending shows the account with the least left first. Sorted ascending; click to sort descending.');

    fireEvent.click(button());
    await waitFor(() => expect(getUsageLatest).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'limits', sortDirection: 'ascending' })));
    expect(header()).toHaveAttribute('aria-sort', 'descending');
    expect(header().querySelector('.th-sort-icon')).toHaveTextContent('\u25BC');
    expect(button()).toHaveAttribute('title', expect.stringContaining('Sorted descending; click to sort ascending.'));
  });

  it('says when no window reports a reset time', async () => {
    vi.mocked(getUsageLatest).mockResolvedValue(page([view()]));
    renderTable();
    await screen.findByRole('table');
    expect(screen.getByText('Not reported')).toBeInTheDocument();
  });

  it('hides Interval once for a column choice saved before it left the defaults', async () => {
    localStorage.setItem('armada_columns_usage-account-limits', JSON.stringify({ hidden: [] }));
    vi.mocked(getUsageLatest).mockResolvedValue(page([view()]));
    renderTable();
    const table = await screen.findByRole('table');
    expect(within(table).queryByRole('button', { name: 'Interval' })).toBeNull();
    expect(screen.queryByText('600s')).toBeNull();
    expect(within(table).getByRole('button', { name: 'Resets' })).toBeInTheDocument();
  });

  it('names the model group of each Antigravity limit, and of the soonest reset', async () => {
    const soon = new Date(Date.now() + 2 * 3600_000).toISOString();
    const limit = (name: string, windowMinutes: number, resetsUtc: string | null) => ({ name, usedPercent: 20, used: null, limit: null, unit: 'percent', windowMinutes, resetsUtc, model: null, scope: null, coverageNote: null });
    vi.mocked(getUsageLatest).mockResolvedValue(page([view({ id: 'usn_g', runtime: 'Antigravity', windows: [limit('gemini-weekly', 10080, null), limit('gemini-5h', 300, soon), limit('3p-weekly', 10080, null), limit('3p-5h', 300, null)] })]));
    renderTable();
    const table = await screen.findByRole('table');
    for (const name of ['Weekly (Gemini Models)', '5-hour limit (Gemini Models)', 'Weekly (Claude and GPT models)', '5-hour limit (Claude and GPT models)']) {
      expect(within(table).getByRole('progressbar', { name: `${name} usage` })).toBeInTheDocument();
    }
    expect(within(table).getByText('(5-hour limit (Gemini Models))')).toBeInTheDocument();
  });
});
