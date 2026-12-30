import userEvent from '@testing-library/user-event';
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import Inbox from './Inbox';
import { answerInboxItem, applyModelAlertAction, decideCliPermissionRequest, dismissInboxNotices, getInbox, getInboxItem, getMissionBlackBox, getMissionBlackBoxBrief, getSnoozedInbox, ignoreModelAlert, retryMissionLanding, snoozeInboxItem } from 'armada-ai-client';
import type { CliPermissionRequest, InboxItem, ModelAlert, WebSocketMessage } from 'armada-ai-client/types/models';
import type { BlackBoxEntry } from 'armada-ai-client/types/blackbox';

vi.mock('armada-ai-client', () => ({ ApiError: class ApiError extends Error { status = 0; }, getInboxItem: vi.fn(), dismissInboxNotices: vi.fn(() => Promise.resolve({})), getFreeze: vi.fn(() => Promise.reject(new Error('not read'))), enumerateGuardEvents: vi.fn(() => Promise.reject(new Error('not read'))), settleFreeze: vi.fn(() => Promise.resolve({})),  getEmployee: vi.fn(() => Promise.reject(new Error('not read'))), answerInboxItem: vi.fn(), snoozeInboxItem: vi.fn(() => Promise.resolve({ untilUtc: 'tomorrow' })), getInbox: vi.fn(), getSnoozedInbox: vi.fn(() => Promise.resolve([])), decideCliPermissionRequest: vi.fn(), retryMissionLanding: vi.fn(), getMissionBlackBoxBrief: vi.fn(), getMissionBlackBox: vi.fn(), applyModelAlertAction: vi.fn(), ignoreModelAlert: vi.fn(), apiErrorMessage: (_e: unknown, f: string) => f }));
const handlers = new Set<(msg: WebSocketMessage) => void>();
vi.mock('../context/WebSocketContext', () => ({
  useWebSocket: () => ({
    connected: true,
    reconnectCount: 0,
    subscribe: (handler: (msg: WebSocketMessage) => void) => { handlers.add(handler); return () => handlers.delete(handler); },
    send: vi.fn(),
  }),
}));
vi.mock('../context/LocaleContext', () => ({
  useLocale: () => ({
    t: (text: string, params?: Record<string, string>) =>
      Object.entries(params ?? {}).reduce((acc, [k, v]) => acc.split(`{{${k}}}`).join(String(v)), text),
    formatRelativeTime: (v: string) => v, formatDateTime: (v: string) => v,
  }),
}));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1' } }, isAdmin: false, isTenantAdmin: false }) }));
const notificationState: { notifications: Array<Record<string, unknown>>; unreadCount: number } = { notifications: [], unreadCount: 0 };
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({
  useNotifications: () => ({ ...notificationState, markRead: vi.fn(), markAllRead: vi.fn(), pushToast }),
  useOptionalNotifications: () => ({ ...notificationState, markRead: vi.fn(), markAllRead: vi.fn(), pushToast }),
}));

function item(kind: string, title: string, href: string, severity: 'Critical' | 'Warning' = 'Warning'): InboxItem {
  return { kind, severity, title, detail: 'detail', entityType: null, entityId: `${kind}_1`, href };
}

function Probe() {
  const location = useLocation();
  return <div data-testid="location">{location.pathname + location.search}</div>;
}

describe('Needs You approvals (F15)', () => {
  it('keeps a card that was answered on another device, with who answered what, until it is dismissed', async () => {
    vi.mocked(getInbox).mockResolvedValueOnce([{ ...item('stalled_captain', 'Keep the old table?', '/inbox'), id: 'esc_1', entityId: 'esc_1' }]).mockResolvedValue([]);
    const { ApiError } = await import('armada-ai-client');
    const refusal = Object.assign(new ApiError('Ada already answered this.', 409, null), { status: 409, data: { code: 'AlreadyAnswered', answer: 'Replace it', answeredByUserId: 'usr_2', answeredByName: 'Ada', answeredUtc: '2026-12-19T16:39:00Z' } });
    vi.mocked(getInboxItem).mockRejectedValue(refusal);
    render(<MemoryRouter initialEntries={['/inbox']}><Inbox /></MemoryRouter>);
    await screen.findByText('Keep the old table?');
    act(() => { handlers.forEach((h) => h({ type: 'escalation.changed', data: {} } as WebSocketMessage)); });
    const card = await screen.findByTestId('elsewhere-esc_1');
    expect(card).toHaveTextContent('Ada answered this: Replace it 2026-12-19T16:39:00Z');
    fireEvent.click(within(card).getByRole('button', { name: 'Dismiss' }));
    expect(screen.queryByTestId('elsewhere-esc_1')).not.toBeInTheDocument();
    vi.mocked(getInboxItem).mockReset();
  });

  it('opens the questions of a conversation at their card, and reads the list again when they close', async () => {
    const asked = { ...item('question', 'Mira asks: Which database?', '/conversations/ath_1'), id: 'cqs_1', entityId: 'cqs_1', tier: 'Decision' } as InboxItem;
    vi.mocked(getInbox).mockResolvedValueOnce([asked]).mockResolvedValue([]);
    vi.mocked(getInboxItem).mockResolvedValue(null as never);
    render(<MemoryRouter initialEntries={['/inbox']}><Routes><Route path="/inbox" element={<Inbox />} /><Route path="*" element={<Probe />} /></Routes></MemoryRouter>);
    const section = await screen.findByRole('region', { name: 'Waiting for your approval' });
    expect(within(section).getByRole('link', { name: 'Mira asks: Which database?' })).toHaveAttribute('href', '/conversations/ath_1?question=cqs_1');
    act(() => { handlers.forEach((h) => h({ type: 'question.closed', data: {} } as WebSocketMessage)); });
    expect(await screen.findByText('You are all caught up.')).toBeInTheDocument();
    vi.mocked(getInbox).mockResolvedValue([asked]);
    act(() => { handlers.forEach((h) => h({ type: 'question.asked', data: {} } as WebSocketMessage)); });
    fireEvent.click(await screen.findByRole('button', { name: 'Open the question' }));
    expect(screen.getByTestId('location')).toHaveTextContent('/conversations/ath_1?question=cqs_1');
    vi.mocked(getInboxItem).mockReset();
  });

  it('says what moved when a card left because its question went out of date', async () => {
    vi.mocked(getInbox).mockResolvedValueOnce([{ ...item('stalled_captain', 'Land "Fix login"?', '/inbox'), id: 'aap_1', entityId: 'aap_1' }]).mockResolvedValue([]);
    const { ApiError } = await import('armada-ai-client');
    vi.mocked(getInboxItem).mockRejectedValue(Object.assign(new ApiError('Out of date.', 409, null), { status: 409, data: { code: 'Stale', moved: 'The mission has run again since you were asked.', answeredUtc: '2026-12-19T16:39:00Z' } }));
    render(<MemoryRouter initialEntries={['/inbox']}><Inbox /></MemoryRouter>);
    await screen.findByText('Land "Fix login"?');
    act(() => { handlers.forEach((h) => h({ type: 'escalation.changed', data: {} } as WebSocketMessage)); });
    expect(await screen.findByTestId('elsewhere-aap_1')).toHaveTextContent('Out of date, so nothing was applied. The mission has run again since you were asked.');
    vi.mocked(getInboxItem).mockReset();
  });

  it('lists pending Ask proposals and deployment approvals under Waiting for your approval, with links', async () => {
    vi.mocked(getInboxItem).mockResolvedValue({ item: {} as InboxItem, proposal: { id: 'proposal_1', conversationId: 'ath_1', toolName: 'dispatch', summaryText: 'Dispatch voyage Fix login to vessel gateway', status: 'Pending', source: 'Captain' }, waitingPeerName: 'Partner Co' } as never);
    vi.mocked(getInbox).mockResolvedValue([
      item('failed', 'Failed: Append line', '/missions/msn_1', 'Critical'),
      item('proposal', 'Waiting for your approval: Dispatch voyage Fix login to vessel gateway', '/ask/ath_1'),
      { ...item('deployment_approval', 'Deployment awaiting approval: Production', '/deployments/dpl_1'), entityName: 'Production', environmentName: 'Production', deploymentTitle: 'Release 2.3 hotfix' },
    ]);

    render(
      <MemoryRouter initialEntries={['/inbox']}>
        <Routes>
          <Route path="*" element={<><Inbox /><Probe /></>} />
        </Routes>
      </MemoryRouter>,
    );

    const approvals = await screen.findByRole('region', { name: 'Waiting for your approval' });
    const card = await within(approvals).findByRole('group', { name: 'Request: Dispatch voyage Fix login to vessel gateway' });
    expect(within(card).getByText('Partner Co, an agent from outside. Its task goes on once this is answered.')).toBeInTheDocument();
    // Environment first, deployment title second: the same label as the TUI and the approval confirm dialog.
    expect(within(approvals).getByText('Deploy to Production: Release 2.3 hotfix')).toBeInTheDocument();
    expect(within(approvals).queryByText('Deployment awaiting approval: Production')).not.toBeInTheDocument();
    expect(within(approvals).queryByText('Failed: Append line')).not.toBeInTheDocument();

    const interventions = screen.getByRole('region', { name: 'Needs intervention' });
    expect(within(interventions).getByText('Failed: Append line')).toBeInTheDocument();

    expect(within(card).getByRole('button', { name: 'Snooze' })).toBeInTheDocument();
    fireEvent.click(within(card).getByRole('link', { name: 'Open conversation' }));
    expect(screen.getByTestId('location').textContent).toBe('/conversations/ath_1');
  });
});

describe('Needs You on a Monday with many things', () => {
  const failed = (n: number, since: string, severity: 'Critical' | 'Warning' = 'Warning'): InboxItem => ({ ...item('failed', `Failed: Job ${n}`, `/missions/msn_${n}`, severity), id: `msn_${n}`, entityId: `msn_${n}`, waitingSinceUtc: since, options: ['restart'], groupAnswer: true });

  it('puts what blocks work first, then what waits longest, and answers or puts aside several at once', async () => {
    vi.mocked(getInbox).mockResolvedValue([failed(1, '2026-12-14T08:00:00Z'), failed(2, '2026-12-12T08:00:00Z'), failed(3, '2026-12-13T08:00:00Z', 'Critical')]);
    vi.mocked(getSnoozedInbox).mockResolvedValue([failed(4, '2026-12-11T08:00:00Z')]);
    render(<MemoryRouter initialEntries={['/inbox']}><Inbox /></MemoryRouter>);
    const section = await screen.findByRole('region', { name: 'Needs intervention' });
    expect(within(section).getAllByRole('link').map((link) => link.textContent)).toEqual(['Failed: Job 3', 'Failed: Job 2', 'Failed: Job 1']);

    await userEvent.click(screen.getByRole('button', { name: 'Select several' }));
    await userEvent.click(screen.getByRole('checkbox', { name: 'Select Failed: Job 1' }));
    await userEvent.click(screen.getByRole('checkbox', { name: 'Select Failed: Job 2' }));
    const bar = screen.getByRole('group', { name: 'Select several' });
    expect(bar).toHaveTextContent('2 selected');
    expect(within(bar).getByRole('button', { name: 'Restart all' })).toBeInTheDocument();
    await userEvent.click(within(bar).getByRole('button', { name: 'Snooze' }));
    await userEvent.click(within(screen.getByRole('dialog')).getAllByRole('button').filter((button) => button.textContent !== 'Cancel' && button.closest('.approval-snooze'))[0]);
    await waitFor(() => expect(vi.mocked(snoozeInboxItem).mock.calls.map(([id]) => id).sort()).toEqual(['msn_1', 'msn_2']));

    await userEvent.click(await screen.findByText('Put aside (1)'));
    await userEvent.click(screen.getByRole('button', { name: 'Bring back: Failed: Job 4' }));
    expect(snoozeInboxItem).toHaveBeenLastCalledWith('msn_4', 0);
    vi.mocked(getSnoozedInbox).mockResolvedValue([]);
  });
});

describe('Needs You failed missions', () => {
  it('says in which repository and whose work a failed mission is, and opens the mission', async () => {
    vi.mocked(getInbox).mockResolvedValue([{ ...item('failed', 'Failed: Append line', '/missions/msn_9'), id: 'msn_9', entityId: 'msn_9', entityType: 'mission', vesselId: 'vsl_1', vesselName: 'payments-api', employeeId: 'emp_1', employeeName: 'Software Engineer', options: ['restart'] }]);
    render(<MemoryRouter initialEntries={['/inbox']}><Routes><Route path="*" element={<><Inbox /><Probe /></>} /></Routes></MemoryRouter>);
    const section = await screen.findByRole('region', { name: 'Needs intervention' });
    expect(within(section).getByRole('link', { name: 'payments-api' })).toHaveAttribute('href', '/vessels/vsl_1');
    expect(within(section).getByText('Software Engineer')).toBeInTheDocument();
    await userEvent.click(within(section).getByRole('button', { name: 'Open Mission' }));
    expect(screen.getByTestId('location').textContent).toBe('/missions/msn_9');
  });
});

describe('Needs You answered several at once', () => {
  it('says which item refused, why, and keeps it selected', async () => {
    const failed = (n: number): InboxItem => ({ ...item('failed', `Failed: Job ${n}`, `/missions/msn_${n}`), id: `msn_${n}`, entityId: `msn_${n}`, options: ['restart'], groupAnswer: true });
    vi.mocked(getInbox).mockResolvedValueOnce([failed(1), failed(2)]).mockResolvedValue([failed(2)]);
    vi.mocked(answerInboxItem).mockImplementation(async (id) => { if (id === 'msn_2') throw new Error('refused'); return {} as never; });
    render(<MemoryRouter initialEntries={['/inbox']}><Inbox /></MemoryRouter>);
    await userEvent.click(await screen.findByRole('button', { name: 'Select several' }));
    for (const n of [1, 2]) await userEvent.click(screen.getByRole('checkbox', { name: `Select Failed: Job ${n}` }));
    await userEvent.click(within(screen.getByRole('group', { name: 'Select several' })).getByRole('button', { name: 'Restart all' }));
    await userEvent.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Restart all' }));
    const alert = await screen.findByRole('alert');
    expect(alert).toHaveFocus();
    expect(alert).toHaveTextContent('Failed: Job 2: The answer was not saved. Try again.');
    expect(await screen.findByRole('checkbox', { name: 'Select Failed: Job 2' })).toBeChecked();
    await userEvent.click(within(alert).getByRole('button', { name: 'Dismiss' }));
    expect(screen.queryByRole('alert')).toBeNull();
  });
});

describe('Needs You opened from a number in a brief or from a push', () => {
  const open = (address: string) => render(<MemoryRouter initialEntries={[address]}><Routes><Route path="*" element={<><Inbox /><Probe /></>} /></Routes></MemoryRouter>);

  it('shows only the tier or the kind in the address, says so, and goes back to everything', async () => {
    vi.mocked(getInbox).mockResolvedValue([
      { ...item('failed', 'Failed: Append line', '/missions/msn_1', 'Critical'), tier: 'Problem' } as InboxItem,
      { ...item('background_job_failed', 'Background task failed', '/activity'), tier: 'Notice' } as InboxItem,
    ]);
    open('/inbox?tier=Problem');
    expect(await screen.findByText('Failed: Append line')).toBeInTheDocument();
    expect(screen.queryByText('Background task failed')).not.toBeInTheDocument();
    expect(screen.getByRole('note')).toHaveTextContent('Only: Problems');
    fireEvent.click(screen.getByRole('button', { name: 'Show all' }));
    expect(await screen.findByText('Background task failed')).toBeInTheDocument();
    expect(screen.getByTestId('location').textContent).toBe('/inbox');
  });

  it('does not say that all is done when only the filter is empty', async () => {
    vi.mocked(getInbox).mockResolvedValue([{ ...item('failed', 'Failed: Append line', '/missions/msn_1'), tier: 'Problem' } as InboxItem]);
    open('/inbox?tier=Decision');
    expect(await screen.findByText('Nothing matches this filter.')).toBeInTheDocument();
    expect(screen.queryByText('You are all caught up.')).not.toBeInTheDocument();
  });
});

describe('Needs You background failures', () => {
  it('offers a focusable intervention link to the existing workflow, preserving its scope', async () => {
    vi.mocked(getInbox).mockResolvedValue([
      item('background_job_failed', 'Background task failed: Captain usage capture (ClaudeCode)', '/activity?source=usage-overview&hostId=hbr_fixture'),
    ]);
    render(<MemoryRouter initialEntries={['/inbox']}><Routes><Route path="*" element={<><Inbox /><Probe /></>} /></Routes></MemoryRouter>);
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    const open = within(interventions).getByRole('button', { name: 'Open|verb' });
    open.focus();
    expect(open).toHaveFocus();
    fireEvent.click(open);
    expect(screen.getByTestId('location')).toHaveTextContent('/activity?source=usage-overview&hostId=hbr_fixture');
  });
});

describe('Needs You failures that are dismissed', () => {
  const task = (id: string, title: string) => ({ ...item('background_job_failed', title, '/activity'), id, entityId: id, tier: 'Problem' } as InboxItem);
  const mission = { ...item('failed', 'Failed: Append line', '/missions/msn_1'), id: 'msn_1', entityId: 'msn_1', tier: 'Problem' } as InboxItem;
  const merge = (id: string, title: string) => ({ ...item('merge_failed', title, `/merge-queue/${id}`, 'Critical'), id, entityId: id, entityType: 'merge_entry', tier: 'Problem' } as InboxItem);
  const outage = { ...item('merge_failed', 'Cannot reach the remote of gateway', '/merge-queue/mrg_9'), id: 'mrg_9', entityId: 'mrg_9', entityType: 'merge_entry', tier: 'Problem' } as InboxItem;
  const heldTag = { ...item('merge_failed', 'Release of gateway held', '/releases/rel_1', 'Critical'), id: 'rel_1', entityId: 'rel_1', entityType: 'release', tier: 'Problem' } as InboxItem;
  const review = { ...item('review', 'Review: Fix login', '/missions/msn_r'), id: 'msn_r', entityId: 'msn_r', tier: 'Decision' } as InboxItem;
  const stalled = { ...item('stalled_captain', 'Captain claude-1 stalled', '/captains/cpt_1'), id: 'cpt_1', entityId: 'cpt_1', tier: 'Problem' } as InboxItem;
  const blocked = { ...item('selection_blocked', 'No captain may take Fix login', '/missions/msn_b'), id: 'msn_b', entityId: 'msn_b', tier: 'Problem' } as InboxItem;

  it('takes one off the list by its id, and moves the focus on', async () => {
    vi.mocked(getInbox).mockResolvedValueOnce([task('job_1', 'Codex capture failed')]).mockResolvedValue([]);
    vi.mocked(dismissInboxNotices).mockResolvedValueOnce({ dismissed: ['job_1'], kept: [] });
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    const button = await screen.findByRole('button', { name: 'Dismiss' });
    expect(button).toHaveAttribute('title', expect.stringContaining('Nothing is deleted, cancelled or retried'));
    expect(screen.getByRole('button', { name: 'Open|verb' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Dismiss all failures' })).toBeNull();
    await userEvent.click(button);
    expect(dismissInboxNotices).toHaveBeenLastCalledWith({ ids: ['job_1'] });
    await waitFor(() => expect(screen.getByText('You are all caught up.')).toHaveFocus());
  });

  it('offers Dismiss beside Snooze on a failed merge, and says that it only hides the item', async () => {
    vi.mocked(getInbox).mockResolvedValueOnce([merge('mrg_1', 'Merge failed: Fix login')]).mockResolvedValue([]);
    vi.mocked(dismissInboxNotices).mockResolvedValueOnce({ dismissed: ['mrg_1'], kept: [] });
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    const button = await screen.findByRole('button', { name: 'Dismiss' });
    expect(button.title).toContain('Hide this failure from your own list');
    expect(button.title).toContain('it comes back if it fails again');
    expect(screen.getByRole('button', { name: 'Snooze' })).toBeInTheDocument();
    await userEvent.click(button);
    expect(dismissInboxNotices).toHaveBeenLastCalledWith({ ids: ['mrg_1'] });
    await waitFor(() => expect(screen.queryByText('Merge failed: Fix login')).toBeNull());
  });

  it('offers Dismiss on a failed mission, landing and deployment', async () => {
    vi.mocked(getInbox).mockResolvedValue([
      mission,
      { ...item('landing_failed', 'Landing failed: Add tests', '/missions/msn_2'), id: 'msn_2', entityId: 'msn_2', tier: 'Problem' } as InboxItem,
      { ...item('deployment_failed', 'Deployment failed: Production', '/deployments/dpl_1'), id: 'dpl_1', entityId: 'dpl_1', tier: 'Problem' } as InboxItem,
    ]);
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    await screen.findByText('Failed: Append line');
    expect(screen.getAllByRole('button', { name: 'Dismiss' })).toHaveLength(3);
  });

  it('has no Dismiss on decisions, live conditions, a remote outage or a held release tag', async () => {
    vi.mocked(getInbox).mockResolvedValue([review, stalled, blocked, outage, heldTag]);
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    expect(await screen.findByText('Release of gateway held')).toBeInTheDocument();
    expect(screen.getByText('Cannot reach the remote of gateway')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Dismiss/ })).toBeNull();
    expect(screen.getAllByRole('button', { name: 'Snooze' }).length).toBeGreaterThan(0);
  });

  it('dismisses every failure of Needs intervention by its id after a confirmation, and never a decision or a live condition', async () => {
    vi.mocked(getInbox).mockResolvedValue([task('job_1', 'Codex capture failed'), mission, merge('mrg_1', 'Merge failed: Fix login'), outage, heldTag, review, stalled]);
    vi.mocked(dismissInboxNotices).mockClear();
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    const bulk = await screen.findByRole('button', { name: 'Dismiss all failures' });
    expect(bulk.title).toContain('Nothing is deleted, cancelled or retried');
    await userEvent.click(bulk);
    const dialog = await screen.findByRole('alertdialog');
    expect(dialog).toHaveTextContent('Hide 3 failures from your own list? Some may not have been read yet.');
    expect(dismissInboxNotices).not.toHaveBeenCalled();
    await userEvent.click(within(dialog).getByRole('button', { name: 'Cancel' }));
    expect(screen.queryByRole('alertdialog')).toBeNull();
    expect(dismissInboxNotices).not.toHaveBeenCalled();
    await userEvent.click(screen.getByRole('button', { name: 'Dismiss all failures' }));
    await userEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Dismiss' }));
    expect(dismissInboxNotices).toHaveBeenCalledTimes(1);
    const ids = vi.mocked(dismissInboxNotices).mock.calls[0][0]?.ids ?? [];
    expect([...ids].sort()).toEqual(['job_1', 'mrg_1', 'msn_1']);
  });

  it('says which item the server kept', async () => {
    vi.mocked(getInbox).mockResolvedValue([merge('mrg_1', 'Merge failed: Fix login')]);
    vi.mocked(dismissInboxNotices).mockResolvedValueOnce({ dismissed: [], kept: ['mrg_1'] });
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    await userEvent.click(await screen.findByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByText('The server did not dismiss: Merge failed: Fix login')).toBeInTheDocument();
  });

  it('says which items the server kept after a bulk dismissal', async () => {
    vi.mocked(getInbox).mockResolvedValue([merge('mrg_1', 'Merge failed: Fix login'), task('job_1', 'Codex capture failed')]);
    vi.mocked(dismissInboxNotices).mockResolvedValueOnce({ dismissed: ['job_1'], kept: ['mrg_1'] });
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    await userEvent.click(await screen.findByRole('button', { name: 'Dismiss all failures' }));
    await userEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByText('The server did not dismiss: Merge failed: Fix login')).toBeInTheDocument();
  });
});

describe('Needs You wakes that hold a standing order', () => {
  it('answers resume and pause in place, with the keyboard, and says what each does', async () => {
    const held = { ...item('wake_attention', 'Director needs you: Keep main green', '/standing-orders/sor_1'), id: 'wak_1', entityId: 'wak_1' };
    vi.mocked(getInbox).mockResolvedValueOnce([held]).mockResolvedValue([]);
    vi.mocked(answerInboxItem).mockResolvedValue({} as never);
    render(<MemoryRouter initialEntries={['/inbox']}><Routes><Route path="*" element={<><Inbox /><Probe /></>} /></Routes></MemoryRouter>);
    const pause = await screen.findByRole('button', { name: 'Pause the order' });
    expect(pause).toHaveAttribute('title', 'The order stops waking until someone resumes it.');
    const resume = screen.getByRole('button', { name: 'Resume the order' });
    resume.focus();
    expect(resume).toHaveFocus();
    fireEvent.click(resume);
    await waitFor(() => expect(answerInboxItem).toHaveBeenCalledWith('wak_1', { option: 'resume' }));
    expect(screen.getByTestId('location')).toHaveTextContent('/inbox');
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Resume the order' })).not.toBeInTheDocument());
  });
});

describe('Needs You CLI tool permission requests', () => {
  const request: CliPermissionRequest = {
    id: 'cpr_1', toolName: 'Bash', summaryText: 'rm -rf build', inputText: '{"command":"rm -rf build"}', suggestedRule: 'Bash(rm -rf build)',
    status: 'Pending', captainId: 'cpt_1', captainName: 'Ada', conversationId: 'ath_9', expiresUtc: new Date(Date.now() + 120000).toISOString(),
    canDecide: true, canRemember: false,
  };
  const cliItem = (overrides: Partial<CliPermissionRequest> = {}): InboxItem => ({
    ...item('cli_permission', 'CLI permission: Bash rm -rf build', '/server?tab=cli-permissions&request=cpr_1'),
    entityId: 'cpr_1', cliPermission: { ...request, ...overrides }, expiresUtc: request.expiresUtc,
  });

  beforeEach(() => {
    handlers.clear();
    vi.mocked(getInbox).mockReset();
    vi.mocked(decideCliPermissionRequest).mockReset();
  });

  function renderInbox() {
    render(
      <MemoryRouter initialEntries={['/inbox']}>
        <Routes>
          <Route path="*" element={<><Inbox /><Probe /></>} />
        </Routes>
      </MemoryRouter>,
    );
  }

  it('lists a decidable request under approvals with the command, a countdown, and inline decisions', async () => {
    vi.mocked(getInbox).mockResolvedValueOnce([cliItem()]).mockResolvedValue([]);
    vi.mocked(decideCliPermissionRequest).mockResolvedValue({ ...request, status: 'Allowed', canDecide: false });
    renderInbox();

    const approvals = await screen.findByRole('region', { name: 'Waiting for your approval' });
    expect(within(approvals).getByRole('group', { name: 'Command: Bash' })).toBeInTheDocument();
    expect(within(approvals).getByText('rm -rf build')).toBeInTheDocument();
    expect(within(approvals).getByText(/^Expires in \d+:\d\d$/)).toBeInTheDocument();
    // CanRemember is false: nothing lasting is offered; the decisions are inline.
    expect(within(approvals).queryByRole('button', { name: 'Approve and allow from now on' })).not.toBeInTheDocument();

    fireEvent.click(within(approvals).getByRole('button', { name: 'Approve' }));
    await waitFor(() => expect(decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'AllowOnce' }));
    // Deciding inline does not navigate away.
    expect(screen.getByTestId('location').textContent).toBe('/inbox');
    await waitFor(() => expect(getInbox).toHaveBeenCalledTimes(2));
  });

  it('says who may decide when the user cannot decide it, and links to the conversation', async () => {
    vi.mocked(getInbox).mockResolvedValue([cliItem({ canDecide: false })]);
    renderInbox();
    const approvals = await screen.findByRole('region', { name: 'Waiting for your approval' });
    expect(within(approvals).queryByRole('button', { name: 'Approve' })).not.toBeInTheDocument();
    expect(within(approvals).getByText('Waiting for somebody who may decide.')).toBeInTheDocument();
    fireEvent.click(within(approvals).getByRole('link', { name: 'ath_9' }));
    expect(screen.getByTestId('location').textContent).toBe('/conversations/ath_9');
  });

  it('reloads when a cli_permission event arrives', async () => {
    vi.mocked(getInbox).mockResolvedValueOnce([]).mockResolvedValue([cliItem()]);
    renderInbox();
    await screen.findByText('You are all caught up.');
    await waitFor(() => expect(handlers.size).toBeGreaterThan(0));
    act(() => { handlers.forEach((h) => h({ type: 'cli_permission.requested', data: { requestId: 'cpr_1', status: 'Pending', request: { id: 'cpr_1' } } })); });
    expect(await screen.findByRole('group', { name: 'Command: Bash' })).toBeInTheDocument();
  });
});

describe('Recent alerts preview', () => {
  afterEach(() => { notificationState.notifications = []; notificationState.unreadCount = 0; });

  function alert(i: number, read = false) {
    return { id: `n_${i}`, title: `Alert ${i}`, message: 'msg', severity: 'info', read, timestampUtc: '2026-10-01T00:00:00Z' };
  }

  it('shows how many unread alerts there are when the preview holds only the newest 8', async () => {
    vi.mocked(getInbox).mockResolvedValue([]);
    notificationState.notifications = [...Array.from({ length: 23 }, (_, i) => alert(i)), alert(99, true)];
    notificationState.unreadCount = 23;
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    expect(await screen.findByRole('heading', { name: 'Recent alerts (8 of 23)' })).toBeInTheDocument();
    expect(screen.getByText('Alert 7')).toBeInTheDocument();
    expect(screen.queryByText('Alert 8')).not.toBeInTheDocument();
  });

  it('shows the plain count when every unread alert fits', async () => {
    vi.mocked(getInbox).mockResolvedValue([]);
    notificationState.notifications = [alert(1), alert(2)];
    notificationState.unreadCount = 2;
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    expect(await screen.findByRole('heading', { name: 'Recent alerts (2)' })).toBeInTheDocument();
  });
});

describe('Needs You offers every option an item declares', () => {
  it('cancels the mission of a closed pull request after a question, beside the retry', async () => {
    const closed = { ...item('landing_failed', 'Landing failed: Append line', '/missions/msn_9', 'Critical'), id: 'msn_9', entityId: 'msn_9', entityName: 'Append line', options: ['retry_landing', 'cancel', 'hand_over'] };
    vi.mocked(getInbox).mockResolvedValueOnce([closed]).mockResolvedValue([]);
    vi.mocked(answerInboxItem).mockClear().mockResolvedValue({} as never);
    render(<MemoryRouter initialEntries={['/inbox']}><Routes><Route path="*" element={<><Inbox /><Probe /></>} /></Routes></MemoryRouter>);
    fireEvent.click(await screen.findByRole('button', { name: 'Cancel Mission' }));
    expect(screen.getByRole('button', { name: 'Hand over' })).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: 'Retry Landing' })).toHaveLength(1);
    expect(answerInboxItem).not.toHaveBeenCalled();
    const dialog = screen.getByRole('alertdialog');
    expect(dialog).toHaveTextContent('Cancel mission "Append line"?');
    fireEvent.click(within(dialog).getByRole('button', { name: 'Cancel Mission' }));
    await waitFor(() => expect(answerInboxItem).toHaveBeenCalledWith('msn_9', { option: 'cancel' }));
    expect(screen.getByTestId('location').textContent).toBe('/inbox');
  });
});

describe('Needs You landing failures (A4)', () => {
  it('shows the full failure reason preformatted and retries landing in one click', async () => {
    const reason = 'Landing was blocked: the checkout at /Users/dev/Code/app has uncommitted changes.\n M src/app.ts\n?? notes.txt';
    vi.mocked(getInbox).mockResolvedValue([
      { ...item('landing_failed', 'Landing failed: Append line', '/missions/msn_9', 'Critical'), detail: reason, entityId: 'msn_9' },
    ]);
    vi.mocked(retryMissionLanding).mockResolvedValue({} as never);
    render(
      <MemoryRouter initialEntries={['/inbox']}>
        <Routes>
          <Route path="*" element={<><Inbox /><Probe /></>} />
        </Routes>
      </MemoryRouter>,
    );
    await screen.findByText('Landing failed: Append line');
    const block = document.querySelector('pre.inbox-failure-reason') as HTMLElement;
    expect(block).not.toBeNull();
    expect(block.textContent).toBe(reason);
    fireEvent.click(screen.getByRole('button', { name: 'Retry Landing' }));
    await waitFor(() => expect(retryMissionLanding).toHaveBeenCalledWith('msn_9'));
    // The button acts in place; it does not open the mission.
    expect(screen.getByTestId('location')).toHaveTextContent('/inbox');
  });
});

describe('Needs You errors', () => {
  const open = () => render(<MemoryRouter initialEntries={['/inbox']}><Routes><Route path="*" element={<Inbox />} /></Routes></MemoryRouter>);

  it('keeps what a failed retry says after the list is read again, and sends it once', async () => {
    vi.mocked(getInbox).mockResolvedValue([{ ...item('landing_failed', 'Landing failed: Append line', '/missions/msn_9', 'Critical'), entityId: 'msn_9' }]);
    let refuse: (err: Error) => void = () => {};
    vi.mocked(retryMissionLanding).mockClear().mockReturnValue(new Promise((_resolve, reject) => { refuse = reject; }) as never);
    open();
    await userEvent.click(await screen.findByRole('button', { name: 'Retry Landing' }));
    expect(screen.getByRole('button', { name: 'Landing...' })).toBeDisabled();
    const reads = vi.mocked(getInbox).mock.calls.length;
    await act(async () => { refuse(new Error('dirty')); });
    await waitFor(() => expect(vi.mocked(getInbox).mock.calls.length).toBeGreaterThan(reads));
    expect(await screen.findByRole('button', { name: 'Retry Landing' })).toBeEnabled();
    expect(screen.getByText('Landing failed.')).toBeInTheDocument();
  });

  it('does not say that nothing waits when the list could not be read', async () => {
    vi.mocked(getInbox).mockRejectedValueOnce(new Error('down')).mockResolvedValue([]);
    open();
    expect(await screen.findByText('Failed to load inbox.')).toBeInTheDocument();
    expect(screen.queryByText('You are all caught up.')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByText('You are all caught up.')).toBeInTheDocument();
  });
});

describe('Needs You failure rows: black box actions', () => {
  function renderInbox() {
    render(
      <MemoryRouter initialEntries={['/inbox']}>
        <Routes>
          <Route path="*" element={<><Inbox /><Probe /></>} />
        </Routes>
      </MemoryRouter>,
    );
  }

  beforeEach(() => {
    pushToast.mockClear();
    vi.mocked(getInbox).mockResolvedValue([
      { ...item('failed', 'Failed: Append line', '/missions/msn_1', 'Critical'), entityId: 'msn_1' },
      item('review', 'Review: Docs', '/missions/msn_2'),
    ]);
  });

  it('copies the FIX THIS brief of a failed mission', async () => {
    const writeText = vi.fn(() => Promise.resolve());
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    vi.mocked(getMissionBlackBoxBrief).mockResolvedValue('# FIX THIS');
    renderInbox();
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    fireEvent.click(within(interventions).getByRole('button', { name: 'Copy Markdown' }));
    await waitFor(() => expect(writeText).toHaveBeenCalledWith('# FIX THIS'));
    expect(getMissionBlackBoxBrief).toHaveBeenCalledWith('msn_1');
    expect(pushToast).toHaveBeenCalledWith('success', 'Black box Markdown copied. Paste it into your coding agent.');
    // The row itself was not opened.
    expect(screen.getByTestId('location').textContent).toBe('/inbox');
  });

  it('says so when the mission has no black box entry', async () => {
    vi.mocked(getMissionBlackBoxBrief).mockRejectedValue(Object.assign(new Error('nf'), { status: 404, data: { code: 'BlackBoxNotFound' } }));
    renderInbox();
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    fireEvent.click(within(interventions).getByRole('button', { name: 'Copy Markdown' }));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('error', 'This mission has no black box entry yet.'));
  });

  it('opens Executives with the black box prompt', async () => {
    renderInbox();
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    fireEvent.click(within(interventions).getByRole('button', { name: 'Ask an executive' }));
    expect(screen.getByTestId('location').textContent).toBe(`/executives?prompt=${encodeURIComponent('Show me the pertinent details from the black box for mission msn_1 and give me your opinion on why it failed and what could have been done differently')}`);
  });

  it('offers no black box actions on approval rows', async () => {
    renderInbox();
    const approvals = await screen.findByRole('region', { name: 'Waiting for your approval' });
    expect(within(approvals).queryByRole('button', { name: 'Copy Markdown' })).toBeNull();
    expect(within(approvals).queryByRole('button', { name: 'Copy JSON' })).toBeNull();
  });

  it('shows Copy JSON right after Copy Markdown on failed and landing-failed rows only', async () => {
    vi.mocked(getInbox).mockResolvedValue([
      { ...item('failed', 'Failed: Append line', '/missions/msn_1', 'Critical'), entityId: 'msn_1' },
      { ...item('landing_failed', 'Landing failed: Other', '/missions/msn_3', 'Critical'), entityId: 'msn_3' },
      item('review', 'Review: Docs', '/missions/msn_2'),
    ]);
    renderInbox();
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    const jsonButtons = within(interventions).getAllByRole('button', { name: 'Copy JSON' });
    expect(jsonButtons).toHaveLength(2);
    for (const button of jsonButtons) {
      expect(button).toHaveClass('inbox-copy-json');
      expect(button).toHaveAttribute('title', 'Copy the entry and its versioned record as JSON.');
      expect(button.previousElementSibling).toHaveClass('inbox-copy-fix-this');
      expect(button.nextElementSibling).toHaveClass('inbox-ask-armada');
    }
    expect(within(interventions).getAllByRole('button', { name: 'Copy Markdown' })[0])
      .toHaveAttribute('title', 'Copy the black box brief as Markdown, ready to paste into a coding agent.');
    const approvals = screen.getByRole('region', { name: 'Waiting for your approval' });
    expect(within(approvals).queryByRole('button', { name: 'Copy JSON' })).toBeNull();
  });

  it('copies the black box entry as JSON without opening the row', async () => {
    const writeText = vi.fn(() => Promise.resolve());
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    const entry = { id: 'bbx_1', missionId: 'msn_1', record: { schemaVersion: 1 } } as unknown as BlackBoxEntry;
    vi.mocked(getMissionBlackBox).mockResolvedValue(entry);
    renderInbox();
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    fireEvent.click(within(interventions).getByRole('button', { name: 'Copy JSON' }));
    await waitFor(() => expect(writeText).toHaveBeenCalledWith(JSON.stringify(entry, null, 2)));
    expect(getMissionBlackBox).toHaveBeenCalledWith('msn_1');
    expect(pushToast).toHaveBeenCalledWith('success', 'Black box JSON copied.');
    expect(screen.getByTestId('location').textContent).toBe('/inbox');
  });

  it('says so when Copy JSON finds no black box entry', async () => {
    vi.mocked(getMissionBlackBox).mockRejectedValue(Object.assign(new Error('nf'), { status: 404, data: { code: 'BlackBoxNotFound' } }));
    renderInbox();
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    fireEvent.click(within(interventions).getByRole('button', { name: 'Copy JSON' }));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('error', 'This mission has no black box entry yet.'));
    expect(screen.getByTestId('location').textContent).toBe('/inbox');
  });

  it('reports other Copy JSON errors', async () => {
    vi.mocked(getMissionBlackBox).mockRejectedValue(Object.assign(new Error('Server exploded'), { status: 500 }));
    renderInbox();
    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    fireEvent.click(within(interventions).getByRole('button', { name: 'Copy JSON' }));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('error', 'The JSON could not be copied: Server exploded'));
  });
});


describe('Needs You model scorecard alerts', () => {
  const alert: ModelAlert = {
    id: 'mal_1', profileId: 'mdl_1', model: 'qwen3-coder:30b', revisionGroup: 'g1', employeeName: 'Worker', vesselId: 'vsl_1', vesselName: 'Armada',
    rule: 'FirstPassSuccess', status: 'Open', title: 'qwen3-coder:30b as Worker on Armada: first pass 4 of 11',
    detail: 'First-pass success 36% (4 of 11) is below 50%.', count: 4, of: 11, value: 0.36, threshold: 0.5,
    createdUtc: '2026-10-30T00:00:00Z', lastRaisedUtc: '2026-10-30T00:00:00Z', lastEvaluatedUtc: '2026-10-30T00:00:00Z',
    actions: [{ action: 'Reevaluate', appliedUtc: '2026-10-30T00:05:00Z', changed: true, result: 'Queued probe run mpr_1.' }],
    suggestedActions: [
      { action: 'MoveDown', label: 'Move captains down', description: 'Move the captains on this profile down.', available: true, recommended: true },
      { action: 'CompactTemplate', label: 'Use the compact template', description: 'Switch to the compact template.', available: false, unavailableReason: 'No compact variant exists.', recommended: false },
      { action: 'Ignore', label: 'Ignore for 7 days', description: 'Hide this alert.', available: true, recommended: false },
    ],
  };
  const alertItem = (): InboxItem => ({
    ...item('model_alert', alert.title, '/inbox?modelAlert=mal_1'), severity: 'Info', entityId: 'mal_1', modelAlert: alert,
  });

  function renderInbox() {
    render(
      <MemoryRouter initialEntries={['/inbox']}>
        <Routes>
          <Route path="*" element={<><Inbox /><Probe /></>} />
        </Routes>
      </MemoryRouter>,
    );
  }

  beforeEach(() => {
    vi.mocked(applyModelAlertAction).mockReset();
    vi.mocked(ignoreModelAlert).mockReset();
    vi.mocked(getInbox).mockReset();
  });

  it('lists a model alert under interventions with its suggested actions; nothing is applied until a click', async () => {
    vi.mocked(getInbox).mockResolvedValue([alertItem()]);
    renderInbox();

    const interventions = await screen.findByRole('region', { name: 'Needs intervention' });
    expect(within(interventions).getByText(alert.title)).toBeInTheDocument();
    expect(within(interventions).getByText('Last action: Queued probe run mpr_1.')).toBeInTheDocument();
    const unavailable = within(interventions).getByRole('button', { name: 'Use the compact template' });
    expect(unavailable).toBeDisabled();
    expect(unavailable).toHaveAttribute('title', 'No compact variant exists.');
    fireEvent.click(unavailable);
    expect(applyModelAlertAction).not.toHaveBeenCalled();
    expect(ignoreModelAlert).not.toHaveBeenCalled();
  });

  it('applies an available action through the client and reloads the inbox, staying on the page', async () => {
    vi.mocked(getInbox).mockResolvedValue([alertItem()]);
    vi.mocked(applyModelAlertAction).mockResolvedValue({ record: { action: 'MoveDown', appliedUtc: '2026-10-30T01:00:00Z', changed: true, result: 'Moved captain cpt_1 down.' }, alert });
    renderInbox();

    const button = await screen.findByRole('button', { name: 'Move captains down (Recommended)' });
    expect(button).toBeEnabled();
    const loadsBefore = vi.mocked(getInbox).mock.calls.length;
    await act(async () => { fireEvent.click(button); });

    expect(applyModelAlertAction).toHaveBeenCalledWith('mal_1', 'MoveDown');
    expect(ignoreModelAlert).not.toHaveBeenCalled();
    await waitFor(() => expect(vi.mocked(getInbox).mock.calls.length).toBeGreaterThan(loadsBefore));
    expect(pushToast).toHaveBeenCalledWith('success', 'Moved captain cpt_1 down.');
    expect(screen.getByTestId('location').textContent).toBe('/inbox');
  });

  it('applies a tier suggestion (RS-8.5) with Apply tier', async () => {
    const tier: ModelAlert = {
      ...alert, id: 'mal_2', rule: 'TierSuggestion', employeeName: '', revisionGroup: '', vesselId: null, vesselName: null,
      title: 'qwen3.8:27b: outcome data suggests tier Premium (routing uses Standard)', actions: [],
      suggestedActions: [
        { action: 'ApplyTier', label: 'Apply tier Premium', description: 'Sets the profile tier.', available: true, recommended: true },
        { action: 'Ignore', label: 'Dismiss for 7 days', description: 'Hide this suggestion.', available: true, recommended: false },
      ],
    };
    vi.mocked(getInbox).mockResolvedValue([{ ...item('model_alert', tier.title, '/inbox?modelAlert=mal_2'), severity: 'Info', entityId: 'mal_2', modelAlert: tier }]);
    vi.mocked(applyModelAlertAction).mockResolvedValue({ record: { action: 'ApplyTier', appliedUtc: '2026-11-26T01:00:00Z', changed: true, result: 'Set the tier to Premium.' }, alert: tier });
    renderInbox();

    const button = await screen.findByRole('button', { name: 'Apply tier Premium (Recommended)' });
    await act(async () => { fireEvent.click(button); });
    expect(applyModelAlertAction).toHaveBeenCalledWith('mal_2', 'ApplyTier');
  });

  it('routes Ignore through ignoreModelAlert', async () => {
    vi.mocked(getInbox).mockResolvedValue([alertItem()]);
    vi.mocked(ignoreModelAlert).mockResolvedValue({ record: { action: 'Ignore', appliedUtc: '2026-10-30T01:00:00Z', changed: true, result: 'Ignored for 7 days.' }, alert });
    renderInbox();

    const ignore = await screen.findByRole('button', { name: 'Ignore for 7 days' });
    await act(async () => { fireEvent.click(ignore); });
    expect(ignoreModelAlert).toHaveBeenCalledWith('mal_1');
    expect(applyModelAlertAction).not.toHaveBeenCalled();
  });

  it('shows the error when an action fails', async () => {
    vi.mocked(getInbox).mockResolvedValue([alertItem()]);
    vi.mocked(applyModelAlertAction).mockRejectedValue(new Error('boom'));
    renderInbox();

    const move = await screen.findByRole('button', { name: 'Move captains down (Recommended)' });
    await act(async () => { fireEvent.click(move); });
    expect(await screen.findByRole('alert')).toHaveTextContent('The action could not be applied:');
  });
});

describe('Needs You loading', () => {
  it('shows loading spinners, not 0, on the count cards until the inbox arrives', async () => {
    let resolve: (items: InboxItem[]) => void = () => {};
    vi.mocked(getInbox).mockReturnValue(new Promise<InboxItem[]>((r) => { resolve = r; }));
    const { container } = render(<MemoryRouter initialEntries={['/inbox']}><Inbox /></MemoryRouter>);
    const cards = () => Array.from(container.querySelectorAll('.playbook-overview-card strong')).slice(0, 3);
    expect(cards().every((card) => card.querySelector('[role="status"]'))).toBe(true);
    expect(screen.queryByText('You are all caught up.')).not.toBeInTheDocument();
    await act(async () => { resolve([item('failed', 'Failed: Append line', '/missions/msn_1', 'Critical')]); });
    await waitFor(() => expect(cards().map((card) => card.textContent)).toEqual(['1', '1', '0']));
  });
});

describe('Needs You tiers and links', () => {
  const freeze = { ...item('guard_freeze', 'Stopped', '/server?tab=guards', 'Critical'), entityId: 'frz_1', messageParams: { guard: 'HopLimit', used: '9', limit: '8' }, options: ['release'] };

  it('keeps what needs no answer apart, and dismisses it', async () => {
    vi.mocked(getInbox).mockResolvedValue([{ ...item('budget_warning', 'A budget is nearly used up', '/server?tab=guards&view=budgets'), id: 'ntc_1', tier: 'Notice' } as InboxItem]);
    render(<MemoryRouter><Inbox /></MemoryRouter>);
    const notices = await screen.findByRole('region', { name: 'Good to know' });
    expect(screen.queryByRole('region', { name: 'Needs intervention' })).toBeNull();
    await userEvent.click(within(notices).getByRole('button', { name: 'Dismiss' }));
    expect(dismissInboxNotices).toHaveBeenCalledWith({ ids: ['ntc_1'] });
  });

  it('marks the item a link points at, and moves the focus on when its card goes away', async () => {
    vi.mocked(getInbox).mockResolvedValueOnce([freeze as InboxItem]).mockResolvedValue([]);
    render(<MemoryRouter initialEntries={['/inbox?item=frz_1']}><Inbox /></MemoryRouter>);
    await userEvent.click(await screen.findByRole('button', { name: 'Let it go on' }));
    await waitFor(() => expect(screen.getByText('You are all caught up.')).toHaveFocus());
    expect(screen.getByRole('note')).toHaveTextContent('no longer waits for you');
  });
});
