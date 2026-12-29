import { act, fireEvent, getDefaultNormalizer, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import AskArmada from './AskArmada';
import { FREEZES_PATH } from '../lib/freezes';
import * as api from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import type { Conversation, WebSocketMessage } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return {
    ...actual,
    enumerateConversations: vi.fn(),
    // An Admiral that is older than folders: the list is as it was before them.
    enumerateConversationFolders: vi.fn(async () => { throw new actual.ApiError('Not found', 404, null); }),
    getConversation: vi.fn(),
    updateConversation: vi.fn(),
    reassignConversationCaptain: vi.fn(),
    enumerateConversationMessages: vi.fn(),
    markConversationRead: vi.fn(),
    getConversationActions: vi.fn(),
    getCaptainTools: vi.fn(),
    listCaptains: vi.fn(),
    listHarbors: vi.fn(),
    getExecutiveReadiness: vi.fn(),
    listVessels: vi.fn(),
    getEmployee: vi.fn(),
    listPipelines: vi.fn(),
  };
});
vi.mock('../lib/askPaging', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../lib/askPaging')>();
  return { ...actual, loadAskThreadView: (id: string) => api.getConversation(id), withToolCalls: async (_id: string, list: unknown[]) => list, withWorkRows: async (_id: string, _workId: string, snapshot: unknown) => snapshot };
});
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatDate: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: () => 'recently',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const handlers = new Set<(msg: WebSocketMessage) => void>();
const socketValue = { connected: true, reconnectCount: 0, subscribe: (h: (msg: WebSocketMessage) => void) => { handlers.add(h); return () => { handlers.delete(h); }; } };
vi.mock('../context/WebSocketContext', () => ({ useWebSocket: () => socketValue }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1', tenantId: 'ten_1' } } }) }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
vi.mock('../components/artifacts/ArtifactsCard', () => ({ default: () => null }));

const page = (objects: unknown[]) => ({ success: true, totalRecords: objects.length, objects, totalMs: 1 }) as never;
const thread: Conversation = { id: 'ath_1', title: 'Billing fix', employeeId: 'emp_1', captainId: 'cpt_1', userId: 'usr_1', activeTurnId: 'turn_1', unreadCount: 0 } as Conversation;
const BUSY = 'Waiting for Ada, which runs 1 of 1 at once.';

function serve(conversation: Partial<Conversation>, wait: { waitReason: string | null; waitDetail: string | null } | null) {
  vi.mocked(api.getConversation).mockResolvedValue({ conversation: { ...thread, ...conversation }, activeTurn: { turnId: 'turn_1', ...wait }, queue: [] } as never);
}

function emit(type: string, data: unknown) {
  act(() => { handlers.forEach((h) => h({ type, data })); });
}

async function open() {
  render(<MemoryRouter initialEntries={['/conversations/ath_1']}><Routes><Route path="/conversations/:conversationId" element={<AskArmada executiveId="emp_1" onExecutive={() => undefined} />} /></Routes></MemoryRouter>);
  await screen.findByText('Fix the billing retry bug');
}

const control = () => screen.findByRole('combobox', { name: 'Captain for the waiting reply' }) as Promise<HTMLSelectElement>;
const labels = (select: HTMLElement) => within(select).getAllByRole('option').map((o) => o.textContent);

beforeEach(() => {
  localStorage.clear();
  handlers.clear();
  vi.clearAllMocks();
  vi.mocked(api.enumerateConversations).mockResolvedValue(page([thread]));
  vi.mocked(api.enumerateConversationMessages).mockResolvedValue({ hasMore: false, messages: [{ id: 'amg_1', conversationId: 'ath_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'Fix the billing retry bug' }] } as never);
  vi.mocked(api.markConversationRead).mockResolvedValue(undefined);
  vi.mocked(api.getConversationActions).mockResolvedValue([]);
  vi.mocked(api.getCaptainTools).mockResolvedValue({ runtime: 'ClaudeCode', armadaToolCount: 10 } as never);
  vi.mocked(api.listHarbors).mockResolvedValue([]);
  vi.mocked(api.listVessels).mockResolvedValue(page([]));
  vi.mocked(api.listPipelines).mockResolvedValue(page([]));
  vi.mocked(api.getEmployee).mockRejectedValue(new Error('not read'));
  vi.mocked(api.listCaptains).mockResolvedValue(page([
    { id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode', state: 'Idle' }, { id: 'cpt_2', name: 'Bo', runtime: 'ClaudeCode', state: 'Working' }, { id: 'cpt_3', name: 'Cy', runtime: 'Codex', state: 'Idle' },
  ]));
  vi.mocked(api.getExecutiveReadiness).mockImplementation(async (_id, _captain, opts) => (opts?.includeCaptains ? {
    state: 'Ready', canChange: false, people: [], captains: [
      { captainId: 'cpt_3', captainName: 'Cy', state: 'Ready' }, { captainId: 'cpt_1', captainName: 'Ada', state: 'Busy' }, { captainId: 'cpt_2', captainName: 'Bo', state: 'Busy' }, { captainId: 'cpt_4', captainName: 'Di', state: 'SignedOut' },
    ],
  } : null) as never);
  serve({}, { waitReason: 'CaptainConcurrencyLimit', waitDetail: BUSY });
});

describe('moving a waiting reply to another captain', () => {
  it('offers the free captains first and moves the reply; the wait text and the header follow', async () => {
    await open();
    await waitFor(() => expect(screen.getByText(BUSY)).toBeInTheDocument());
    const select = await control();
    await waitFor(() => expect(labels(select)).toEqual(['Cy - free', 'Any free captain', 'Bo - busy', 'Di - signed out']));
    expect(select.value).toBe('cpt_3');
    const button = screen.getByRole('button', { name: 'Change captain' });
    expect(button.getAttribute('title')).toContain('Later messages in this conversation go to that captain too.');

    fireEvent.change(select, { target: { value: 'cpt_2' } });
    vi.mocked(api.reassignConversationCaptain).mockResolvedValue({ ...thread, captainId: 'cpt_2' });
    serve({ captainId: 'cpt_2' }, { waitReason: 'CaptainConcurrencyLimit', waitDetail: 'Waiting for Bo, which runs 1 of 1 at once.' });
    fireEvent.click(button);
    await waitFor(() => expect(api.reassignConversationCaptain).toHaveBeenCalledWith('ath_1', 'cpt_2'));
    await waitFor(() => expect(screen.getByText('Waiting for Bo, which runs 1 of 1 at once.')).toBeInTheDocument());
    expect(screen.queryByText(BUSY)).toBeNull();
    expect((screen.getByRole('combobox', { name: 'Captain' }) as HTMLSelectElement).value).toBe('cpt_2');
    expect(api.updateConversation).not.toHaveBeenCalled();
  });

  it('moves to any free captain with null, and gives the keyboard to the message box when the reply starts', async () => {
    await open();
    const select = await control();
    fireEvent.change(select, { target: { value: '' } });
    vi.mocked(api.reassignConversationCaptain).mockResolvedValue({ ...thread, captainId: null });
    serve({ captainId: null }, { waitReason: null, waitDetail: null });
    const button = screen.getByRole('button', { name: 'Change captain' });
    button.focus();
    fireEvent.click(button);
    await waitFor(() => expect(api.reassignConversationCaptain).toHaveBeenCalledWith('ath_1', null));
    await waitFor(() => expect(screen.queryByTestId('ask-reassign')).toBeNull());
    expect(screen.getByRole('textbox', { name: 'Message' })).toHaveFocus();
  });

  it('shows why the server refused, and reads the state again', async () => {
    await open();
    await control();
    vi.mocked(api.reassignConversationCaptain).mockRejectedValue(new api.ApiError('No reply waits in this conversation: it has already started or ended. Nothing was changed.', 409, null));
    serve({}, { waitReason: null, waitDetail: null });
    fireEvent.click(screen.getByRole('button', { name: 'Change captain' }));
    expect(await screen.findByText(/it has already started or ended/)).toBeInTheDocument();
    await waitFor(() => expect(screen.queryByTestId('ask-reassign')).toBeNull());
    expect((screen.getByLabelText('Captain') as HTMLSelectElement).value).toBe('cpt_1');
  });

  it('the header picker moves the waiting reply too, and is locked while a reply runs', async () => {
    await open();
    await control();
    const header = screen.getByRole('combobox', { name: 'Captain' }) as HTMLSelectElement;
    expect(header).toBeEnabled();
    expect(header.title).toContain('This reply has not started.');
    vi.mocked(api.reassignConversationCaptain).mockResolvedValue({ ...thread, captainId: 'cpt_3' });
    fireEvent.change(header, { target: { value: 'cpt_3' } });
    await waitFor(() => expect(api.reassignConversationCaptain).toHaveBeenCalledWith('ath_1', 'cpt_3'));
    expect(api.updateConversation).not.toHaveBeenCalled();
    emit('employee.inbox.changed', { conversationId: 'ath_1', queuedMessageIds: [], waitReason: null, waitDetail: null });
    expect(screen.queryByTestId('ask-reassign')).toBeNull();
    expect(header).toBeDisabled();
  });

  it('is not there for a running reply', async () => {
    serve({}, { waitReason: null, waitDetail: null });
    await open();
    expect(screen.queryByTestId('ask-reassign')).toBeNull();
    expect(screen.getByRole('combobox', { name: 'Captain' })).toBeDisabled();
    emit('employee.inbox.changed', { conversationId: 'ath_1', queuedMessageIds: [], waitReason: 'CaptainConcurrencyLimit', waitDetail: BUSY });
    expect(await control()).toBeInTheDocument();
    emit('turn.changed', { conversationId: 'ath_1', turnId: 'turn_1', state: 'cancelled' });
    expect(screen.queryByTestId('ask-reassign')).toBeNull();
  });

  it.each([
    ['Frozen', 'Frozen: end of month'],
    ['AwaitingDispatch', 'Waiting for memory on the Armada host: 200 MB free'],
    ['TenantConcurrencyLimit', 'Waiting for another wake to end: 2 may run at once (Wakes.MaxConcurrent).'],
  ])('is not offered for %s, which another captain does not end', async (waitReason, waitDetail) => {
    serve({}, { waitReason, waitDetail });
    await open();
    await waitFor(() => expect(screen.getByText(waitDetail)).toBeInTheDocument());
    expect(screen.queryByTestId('ask-reassign')).toBeNull();
    expect(screen.getByRole('combobox', { name: 'Captain' })).toBeEnabled();
  });

  it('a guest of a shared conversation cannot move it', async () => {
    serve({ userId: 'usr_2', shared: true }, { waitReason: 'CaptainConcurrencyLimit', waitDetail: BUSY });
    await open();
    await waitFor(() => expect(screen.getByText(BUSY)).toBeInTheDocument());
    expect(screen.queryByTestId('ask-reassign')).toBeNull();
  });
});

describe('the notice above the message box', () => {
  const ALL_BUSY = 'Every captain that can answer is busy.  Messages will be held until a captain is available.';
  // The text has two spaces after its first sentence; match them as written.
  const EXACT = { normalizer: getDefaultNormalizer({ collapseWhitespace: false }) };
  const readiness = (value: unknown) => vi.mocked(api.getExecutiveReadiness).mockImplementation(async (_id, _captain, opts) => (opts?.includeCaptains ? { state: 'Busy', captains: [{ captainId: 'cpt_3', captainName: 'Cy', state: 'Ready' }] } : value) as never);
  const bubble = () => screen.getByTestId('ask-readiness');
  const transcript = () => screen.getByLabelText('Conversation messages');
  const thinking = () => transcript().querySelector('.ask-thinking');

  it('is the same bubble before sending and while the reply waits, and is announced once', async () => {
    readiness({ state: 'Busy' });
    vi.mocked(api.getConversation).mockResolvedValue({ conversation: { ...thread, activeTurnId: null }, queue: [] } as never);
    await open();
    expect(await screen.findByText(ALL_BUSY, EXACT)).toBe(within(bubble()).getByRole('status'));
    expect(screen.queryByTestId('ask-reassign')).toBeNull();
    const before = bubble();

    serve({}, { waitReason: 'CaptainConcurrencyLimit', waitDetail: BUSY });
    emit('turn.changed', { conversationId: 'ath_1', turnId: 'turn_1', state: 'started' });
    expect(thinking()).not.toBeNull();
    expect(screen.queryByTestId('ask-readiness')).toBeNull();
    emit('employee.inbox.changed', { conversationId: 'ath_1', queuedMessageIds: [], waitReason: 'CaptainConcurrencyLimit', waitDetail: BUSY });
    expect(screen.getAllByText(ALL_BUSY, EXACT)).toEqual([within(bubble()).getByRole('status')]);
    expect(bubble().className).toBe(before.className);
    expect(bubble()).toHaveClass('alert-info');
    expect(bubble().nextElementSibling).toHaveClass('ask-composer');
    expect(screen.queryByText(BUSY)).toBeNull();
    expect(thinking()).toBeNull();
    expect(within(bubble()).getByTestId('ask-reassign')).toBeInTheDocument();
    expect(within(within(bubble()).getByRole('status')).queryByRole('combobox')).toBeNull();
  });

  it('gives the reason of the server while readiness is not known, and goes when the reply starts', async () => {
    readiness(null);
    await open();
    expect(within(bubble()).getByRole('status')).toHaveTextContent(BUSY);
    expect(within(transcript()).queryByText(BUSY)).toBeNull();
    emit('conversation.chunk', { conversationId: 'ath_1', turnId: 'turn_1', delta: 'Here it is' });
    expect(await within(transcript()).findByText('Here it is')).toBeInTheDocument();
    expect(screen.queryByTestId('ask-readiness')).toBeNull();
  });

  it('keeps the link to the freezes', async () => {
    readiness(null);
    serve({}, { waitReason: 'Frozen', waitDetail: 'Frozen: end of month' });
    await open();
    expect(within(bubble()).getByRole('status')).toHaveTextContent('Frozen: end of month See freezes');
    expect(within(bubble()).getByRole('link', { name: 'See freezes' })).toHaveAttribute('href', FREEZES_PATH);
  });

  it('keeps the warning and the way to fix it while a reply waits', async () => {
    readiness({ state: 'NoCaptain', canChange: true });
    serve({}, { waitReason: 'NoCaptain', waitDetail: 'No captain.' });
    await open();
    expect(await within(bubble()).findByRole('link', { name: 'Add a captain' })).toHaveAttribute('href', '/captains');
    expect(bubble()).toHaveClass('alert-warning');
  });

  it('a running reply shows that the captain thinks, and no bubble, though every captain is busy with it', async () => {
    readiness({ state: 'Busy' });
    serve({}, { waitReason: null, waitDetail: null });
    await open();
    await waitFor(() => expect(api.getExecutiveReadiness).toHaveBeenCalled());
    await act(async () => {});
    expect(thinking()).not.toBeNull();
    expect(screen.queryByTestId('ask-readiness')).toBeNull();
    emit('turn.changed', { conversationId: 'ath_1', turnId: 'turn_1', state: 'completed' });
    expect(within(bubble()).getByRole('status')).toHaveTextContent(ALL_BUSY, { normalizeWhitespace: false });
  });
});
