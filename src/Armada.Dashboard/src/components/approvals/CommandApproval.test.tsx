import { act, fireEvent, render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import CommandApproval from './CommandApproval';
import { decideCliPermissionRequest } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';
import type { CliPermissionRequest } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', () => ({
  decideCliPermissionRequest: vi.fn(),
  snoozeInboxItem: vi.fn(),
  getEmployee: vi.fn(() => Promise.reject(new Error('not read'))),
  apiErrorMessage: (err: unknown, fallback: string) => (err instanceof Error ? err.message : fallback),
}));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => (v ? 'recently' : ''),
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));

const NOW = Date.parse('2026-10-05T12:00:00Z');

function request(overrides: Partial<CliPermissionRequest> = {}): CliPermissionRequest {
  return {
    id: 'cpr_1',
    toolName: 'Bash',
    summaryText: 'git push origin main',
    inputText: '{"command":"git push origin main","description":"Push"}',
    suggestedRule: 'Bash(git push:*)',
    status: 'Pending',
    captainId: 'cpt_1',
    captainName: 'Ada',
    vesselId: 'vsl_1',
    vesselName: 'payments-api',
    missionId: 'msn_1',
    missionTitle: 'Add backoff',
    conversationId: 'ath_1',
    expiresUtc: new Date(NOW + 125000).toISOString(),
    createdUtc: new Date(NOW - 5000).toISOString(),
    canDecide: true,
    canRemember: true,
    ...overrides,
  };
}

function renderCard(req: CliPermissionRequest, onDecided = vi.fn()) {
  render(<MemoryRouter><CommandApproval request={req} onDecided={onDecided} /></MemoryRouter>);
  return onDecided;
}

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: false });
  vi.setSystemTime(NOW);
  vi.mocked(decideCliPermissionRequest).mockReset();
});

afterEach(() => {
  vi.useRealTimers();
});

describe('CommandApproval', () => {
  it('shows automatic approval as the timeout default without sending a decision from the browser', () => {
    renderCard(request({ timeoutDecision: 'Approve' }));
    expect(screen.getByText('Default: Approve')).toBeInTheDocument();
    act(() => vi.advanceTimersByTime(126000));
    expect(screen.getByText('Expiring now')).toBeInTheDocument();
    expect(decideCliPermissionRequest).not.toHaveBeenCalled();
  });

  it('shows the tool, command, captain, vessel, mission, expandable input, and a live countdown', () => {
    renderCard(request());
    const card = screen.getByRole('group', { name: 'Command: Bash' });
    expect(within(card).getByText('Approval needed')).toBeInTheDocument();
    expect(within(card).getByText('Bash')).toBeInTheDocument();
    expect(within(card).getByText('git push origin main')).toBeInTheDocument();
    expect(within(card).getByRole('link', { name: 'Ada' })).toHaveAttribute('href', '/captains/cpt_1');
    expect(within(card).getByRole('link', { name: 'payments-api' })).toHaveAttribute('href', '/vessels/vsl_1');
    expect(within(card).getByRole('link', { name: 'Add backoff' })).toHaveAttribute('href', '/missions/msn_1');
    expect(within(card).getByText('Input')).toBeInTheDocument();
    expect(within(card).getByText(/"description": "Push"/)).toBeInTheDocument();

    expect(within(card).getByText('Expires in 2:05')).toBeInTheDocument();
    act(() => { vi.advanceTimersByTime(3000); });
    expect(within(card).getByText('Expires in 2:02')).toBeInTheDocument();
  });

  it('offers the four answers when the user can decide and remember', () => {
    renderCard(request());
    expect(screen.getByRole('button', { name: 'Approve' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Approve and allow from now on' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Deny' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Snooze' })).toBeInTheDocument();
    expect(screen.queryByText('Waiting for somebody who may decide.')).not.toBeInTheDocument();
  });

  it('hides the lasting answer when the user cannot create rules', () => {
    renderCard(request({ canRemember: false }));
    expect(screen.getByRole('button', { name: 'Approve' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Approve and allow from now on' })).not.toBeInTheDocument();
  });

  it('offers every command of the conversation only when the user may set it to Bypass', () => {
    renderCard(request());
    fireEvent.click(screen.getByRole('button', { name: 'Approve and allow from now on' }));
    expect(screen.queryByRole('radio', { name: 'Every command in this conversation' })).not.toBeInTheDocument();
  });

  it('allows for the conversation after confirming the Bypass warning', async () => {
    const updated = request({ status: 'Allowed', canDecide: false, decisionSource: 'Approver' });
    vi.mocked(decideCliPermissionRequest).mockResolvedValue(updated);
    const onDecided = renderCard(request({ canAllowForConversation: true }));
    fireEvent.click(screen.getByRole('button', { name: 'Approve and allow from now on' }));
    const dialog = screen.getByRole('dialog');
    fireEvent.click(within(dialog).getByRole('radio', { name: 'Every command in this conversation' }));
    expect(within(dialog).getByText(/Bypass lets the captain run any command/)).toBeInTheDocument();
    expect(decideCliPermissionRequest).not.toHaveBeenCalled();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Approve and allow' }));
    await act(async () => { await Promise.resolve(); });
    expect(decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'AllowForConversation' });
    expect(onDecided).toHaveBeenCalledWith(updated);
  });

  it('says a call was allowed for the conversation', () => {
    renderCard(request({ status: 'Allowed', decisionSource: 'ConversationBypass', canDecide: false }));
    expect(screen.getByText('Allowed for this conversation.')).toBeInTheDocument();
  });

  it('collapses a decided card only when collapsible, and toggles from the header', () => {
    render(<MemoryRouter><CommandApproval request={request({ status: 'Allowed', decisionSource: 'Approver', canDecide: false })} collapsible /></MemoryRouter>);
    const header = screen.getByRole('button', { expanded: false });
    expect(screen.getByText('git push origin main')).toBeInTheDocument();
    expect(screen.queryByText('Ada')).not.toBeInTheDocument();
    fireEvent.click(header);
    expect(screen.getByText('Ada')).toBeInTheDocument();
    fireEvent.keyDown(header, { key: ' ' });
    expect(screen.queryByText('Ada')).not.toBeInTheDocument();
  });

  it('keeps a pending collapsible card expanded with no toggle', () => {
    render(<MemoryRouter><CommandApproval request={request()} collapsible /></MemoryRouter>);
    expect(screen.queryByRole('button', { expanded: false })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { expanded: true })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Approve' })).toBeInTheDocument();
  });

  it('says it waits for somebody else when the user cannot decide', () => {
    renderCard(request({ canDecide: false, canRemember: false }));
    expect(screen.getByText('Waiting for somebody who may decide.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Approve' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Deny' })).not.toBeInTheDocument();
  });

  it('allows once through the API and reports the updated request', async () => {
    const updated = request({ status: 'Allowed', canDecide: false, decisionSource: 'Approver' });
    vi.mocked(decideCliPermissionRequest).mockResolvedValue(updated);
    const onDecided = renderCard(request());
    fireEvent.click(screen.getByRole('button', { name: 'Approve' }));
    await act(async () => { await Promise.resolve(); });
    expect(decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'AllowOnce' });
    expect(onDecided).toHaveBeenCalledWith(updated);
  });

  it('allow and remember edits the suggested rule and picks a scope', async () => {
    vi.mocked(decideCliPermissionRequest).mockResolvedValue(request({ status: 'Allowed', canDecide: false }));
    renderCard(request());
    fireEvent.click(screen.getByRole('button', { name: 'Approve and allow from now on' }));
    const dialog = screen.getByRole('dialog', { name: 'Approve and allow from now on' });
    const pattern = within(dialog).getByLabelText('Rule pattern') as HTMLInputElement;
    expect(pattern.value).toBe('Bash(git push:*)');
    const scope = within(dialog).getByLabelText('Remember for') as HTMLSelectElement;
    expect(scope.value).toBe('Captain');
    expect(Array.from(scope.options).map((o) => o.value)).toEqual(['Captain', 'Vessel', 'Global']);

    fireEvent.change(pattern, { target: { value: 'Bash(git push origin:*)' } });
    fireEvent.change(scope, { target: { value: 'Vessel' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Approve and allow' }));
    await act(async () => { await Promise.resolve(); });
    expect(decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'AllowAndRemember', rulePattern: 'Bash(git push origin:*)', ruleScope: 'Vessel' });
  });

  it('offers the Vessel scope only when the request has a vessel', () => {
    renderCard(request({ vesselId: null, vesselName: null, missionId: null }));
    fireEvent.click(screen.getByRole('button', { name: 'Approve and allow from now on' }));
    const scope = within(screen.getByRole('dialog', { name: 'Approve and allow from now on' })).getByLabelText('Remember for') as HTMLSelectElement;
    expect(Array.from(scope.options).map((o) => o.value)).toEqual(['Captain', 'Global']);
  });

  it('denies with an optional message', async () => {
    vi.mocked(decideCliPermissionRequest).mockResolvedValue(request({ status: 'Denied', canDecide: false }));
    renderCard(request());
    fireEvent.click(screen.getByRole('button', { name: 'Deny' }));
    const dialog = screen.getByRole('dialog', { name: 'Deny this request?' });
    fireEvent.change(within(dialog).getByLabelText('Reason (optional)'), { target: { value: 'Open a PR instead.' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Deny' }));
    await act(async () => { await Promise.resolve(); });
    expect(decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'Deny', message: 'Open a PR instead.' });
  });

  it('shows the server error when a decision fails', async () => {
    vi.mocked(decideCliPermissionRequest).mockRejectedValue(new Error('The request is no longer pending.'));
    renderCard(request());
    fireEvent.click(screen.getByRole('button', { name: 'Approve' }));
    await act(async () => { await Promise.resolve(); await Promise.resolve(); });
    expect(screen.getByRole('alert')).toHaveTextContent('The request is no longer pending.');
  });

  it('shows the outcome, how it was decided, and the message after a decision', () => {
    renderCard(request({ status: 'Denied', decisionSource: 'Approver', decisionMessage: 'Not on main.', decidedUtc: new Date(NOW).toISOString(), canDecide: false }));
    expect(screen.getByText('Denied. The tool did not run.')).toBeInTheDocument();
    expect(screen.getByText('Decided by an approver.')).toBeInTheDocument();
    expect(screen.getByText('Message: Not on main.')).toBeInTheDocument();
    expect(screen.queryByText(/Expires in/)).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Approve' })).not.toBeInTheDocument();
  });
});
