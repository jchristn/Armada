import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { useState } from 'react';
import { MemoryRouter, Route, Routes, useParams } from 'react-router-dom';
import AskArmada from './AskArmada';
import {
  decideCliPermissionRequest,
  enumerateConversationMessages,
  enumerateConversations,
  getConversation,
  markConversationRead,
  setConversationCommandPolicy,
} from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import type { ConversationMessage, Conversation, ConversationView, CliPermissionRequest, EnumerationResult, WebSocketMessage } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return {
    ...actual,
    enumerateConversations: vi.fn(),
    // An Admiral that is older than folders: the list is as it was before them.
    enumerateConversationFolders: vi.fn(async () => { throw new actual.ApiError('Not found', 404, null); }),
    createConversation: vi.fn(),
    getConversation: vi.fn(),
    updateConversation: vi.fn(),
    deleteConversation: vi.fn(),
    enumerateConversationMessages: vi.fn(),
    sendConversationMessage: vi.fn(),
    cancelTurn: vi.fn(),
    summarizeConversation: vi.fn(),
    markConversationRead: vi.fn(),
    runConversationAction: vi.fn(),
    getTrackedWork: vi.fn(),
    getConversationActions: vi.fn(),
    getCaptainTools: vi.fn(),
    listCaptains: vi.fn(),
    getExecutiveReadiness: vi.fn(async () => null),
    listVessels: vi.fn(),
    listPipelines: vi.fn(),
    enumerateFleetActions: vi.fn(),
    decideCliPermissionRequest: vi.fn(),
    setConversationCommandPolicy: vi.fn(),
  };
});

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatDate: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => (v ? 'recently' : ''),
};
vi.mock('../lib/askPaging', async (importOriginal) => {
  // The page reads the thread's collections through lib/askPaging (covered by askPaging.test.ts); these tests feed
  // the composed view straight from the mocked getConversation.
  const actual = await importOriginal<typeof import('../lib/askPaging')>();
  const client = await import('armada-ai-client');
  return {
    ...actual,
    loadAskThreadView: (id: string) => client.getConversation(id),
    withToolCalls: async (_id: string, m: unknown) => m,
    withWorkRows: async (_threadId: string, _workId: string, snapshot: unknown) => snapshot,
    loadToolCalls: async () => [],
  };
});
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));

const handlers = new Set<(msg: WebSocketMessage) => void>();
const socketValue = {
  connected: true,
  reconnectCount: 0,
  subscribe: (handler: (msg: WebSocketMessage) => void) => { handlers.add(handler); return () => handlers.delete(handler); },
  send: vi.fn(),
};
vi.mock('../context/WebSocketContext', () => ({ useWebSocket: () => socketValue }));
const authValue = { user: { user: { tenantId: 'ten_1' } }, isAdmin: false, isTenantAdmin: false };
vi.mock('../context/AuthContext', () => ({ useAuth: () => authValue }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../components/vessels/import/ImportWizard', () => ({ default: () => null }));

const api = await import('armada-ai-client');

function emit(type: string, data: unknown) {
  act(() => { handlers.forEach((h) => h({ type, data })); });
}

const page = <T,>(objects: T[]): EnumerationResult<T> => ({ success: true, totalRecords: objects.length, objects, totalMs: 1 });

const thread: Conversation = {
  id: 'ath_1', title: 'Release prep', employeeId: 'emp_1', captainId: 'cpt_1', pinned: false, archived: false, unreadCount: 0,
  cliPermissionPolicy: null,
  cliPermission: { requested: 'ApproveInArmada', effective: 'ApproveInArmada', source: 'ServerDefault', fallbackReason: null },
};

const pending: CliPermissionRequest = {
  id: 'cpr_1', conversationId: 'ath_1', messageId: 'amg_3', toolName: 'Bash', summaryText: 'npm publish', inputText: '{"command":"npm publish"}',
  suggestedRule: 'Bash(npm publish:*)', status: 'Pending', captainId: 'cpt_1', captainName: 'Ada',
  expiresUtc: new Date(Date.now() + 300000).toISOString(), canDecide: true, canRemember: true,
};

function messages(request: CliPermissionRequest = pending, extra: ConversationMessage[] = []): ConversationMessage[] {
  return [
    { id: 'amg_1', conversationId: 'ath_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'Publish the package' },
    { id: 'amg_3', conversationId: 'ath_1', sequence: 2, role: 'System', kind: 'CliPermission', contentText: 'Bash: npm publish', cliPermissionRequest: request },
    ...extra,
  ];
}

function detail(th: Conversation = thread): ConversationView {
  return { conversation: th, trackedWork: [], pendingProposals: [], pendingCliPermissions: [] };
}

// The page around it, reduced to what AskArmada needs: the executive of the address, or the one the conversation names.
function Office() {
  const { executiveId } = useParams();
  const [talkingTo, setTalkingTo] = useState<string | null>(null);
  return <AskArmada executiveId={executiveId ?? talkingTo} onExecutive={setTalkingTo} />;
}

function renderAt(path: string, state?: unknown) {
  return render(
    <MemoryRouter initialEntries={[state === undefined ? path : { pathname: path, state }]}>
      <Routes>
        <Route path="/executives/:executiveId" element={<Office />} />
        <Route path="/conversations/:conversationId" element={<Office />} />
        <Route path="/captains/:id" element={<div>captain page</div>} />
      </Routes>
    </MemoryRouter>,
  );
}

beforeEach(() => {
  handlers.clear();
  vi.clearAllMocks();
  authValue.isAdmin = false;
  authValue.isTenantAdmin = false;
  vi.mocked(api.listCaptains).mockResolvedValue(page([{ id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode', model: 'opus' } as never]));
  vi.mocked(api.getCaptainTools).mockResolvedValue({ runtime: 'ClaudeCode', armadaToolCount: 10, askApprovalGated: true } as never);
  vi.mocked(api.getConversationActions).mockResolvedValue([]);
  vi.mocked(enumerateConversations).mockResolvedValue(page([thread]));
  vi.mocked(getConversation).mockResolvedValue(detail());
  vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: messages(), hasMore: false });
  vi.mocked(markConversationRead).mockResolvedValue(undefined);
});

describe('Ask draft from another page', () => {
  it('puts a draft passed in the route state in the message box of a new conversation', async () => {
    renderAt('/executives/emp_1', { draft: 'About vessel "app" (vsl_1):\n\n' });
    const box = await screen.findByRole('textbox', { name: 'Message' });
    await waitFor(() => expect(box).toHaveValue('About vessel "app" (vsl_1):\n\n'));
  });
});

describe('Ask CLI permission card', () => {
  it('renders the card in the transcript and decides through the API', async () => {
    vi.mocked(decideCliPermissionRequest).mockResolvedValue({ ...pending, status: 'Allowed', decisionSource: 'Approver', canDecide: false });
    renderAt('/conversations/ath_1');
    const card = await screen.findByRole('group', { name: 'Command: Bash' });
    expect(within(card).getByText('npm publish')).toBeInTheDocument();
    expect(within(card).getByText('Ada')).toBeInTheDocument();
    expect(within(card).getByText(/^Expires in \d+:\d\d$/)).toBeInTheDocument();
    fireEvent.click(within(card).getByRole('button', { name: 'Approve' }));
    await waitFor(() => expect(decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'AllowOnce' }));
    // A decided card collapses to its header and command; clicking the header expands and collapses it.
    const header = await within(card).findByRole('button', { expanded: false });
    expect(within(card).queryByRole('button', { name: 'Approve' })).not.toBeInTheDocument();
    expect(within(card).getByText('npm publish')).toBeInTheDocument();
    expect(within(card).queryByText('Allowed. The captain ran the tool.')).not.toBeInTheDocument();
    fireEvent.click(header);
    expect(header).toHaveAttribute('aria-expanded', 'true');
    expect(within(card).getByText('Allowed. The captain ran the tool.')).toBeInTheDocument();
    fireEvent.keyDown(header, { key: 'Enter' });
    expect(header).toHaveAttribute('aria-expanded', 'false');
    expect(within(card).queryByText('Allowed. The captain ran the tool.')).not.toBeInTheDocument();
  });

  it('shows the wait note to a user who cannot decide, and updates from cli_permission and ask.message events', async () => {
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: messages({ ...pending, canDecide: false, canRemember: false }), hasMore: false });
    renderAt('/conversations/ath_1');
    const card = await screen.findByRole('group', { name: 'Command: Bash' });
    expect(within(card).getByText('Waiting for somebody who may decide.')).toBeInTheDocument();

    // A resolved event for another thread is ignored.
    emit('cli_permission.resolved', { requestId: 'cpr_9', status: 'Denied', request: { ...pending, id: 'cpr_9', conversationId: 'ath_2', status: 'Denied' } });
    expect(within(card).getByText('Waiting for somebody who may decide.')).toBeInTheDocument();

    emit('cli_permission.resolved', { requestId: 'cpr_1', status: 'Denied', request: { ...pending, status: 'Denied', decisionSource: 'Approver', canDecide: false, lastUpdateUtc: new Date().toISOString() } });
    fireEvent.click(await within(card).findByRole('button', { expanded: false }));
    expect(within(card).getByText('Denied. The tool did not run.')).toBeInTheDocument();
  });

  it('refreshes the card from ask.message', async () => {
    renderAt('/conversations/ath_1');
    const card = await screen.findByRole('group', { name: 'Command: Bash' });
    emit('conversation.message', { conversationId: 'ath_1', message: { ...messages()[1], cliPermissionRequest: { ...pending, status: 'Expired', decisionSource: 'Timeout', canDecide: false } } });
    fireEvent.click(await within(card).findByRole('button', { expanded: false }));
    expect(within(card).getByText('Expired without a decision. The tool did not run.')).toBeInTheDocument();
  });
});

describe('Ask refused tool rows', () => {
  const refusedThread: Conversation = {
    ...thread,
    cliPermission: { requested: 'ApproveInArmada', effective: 'Refuse', source: 'Captain', fallbackReason: 'RuntimeUnsupported' },
  };

  it('explains a persisted refused call from the thread resolution and says where to change it', async () => {
    vi.mocked(getConversation).mockResolvedValue(detail(refusedThread));
    vi.mocked(enumerateConversations).mockResolvedValue(page([refusedThread]));
    vi.mocked(enumerateConversationMessages).mockResolvedValue({
      messages: [
        { id: 'amg_1', conversationId: 'ath_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'Run the tests' },
        { id: 'amg_2', conversationId: 'ath_1', sequence: 2, role: 'Assistant', kind: 'Text', contentText: 'I could not run them.', toolCalls: [
          { callId: 'c1', toolName: 'Bash', ok: false, resultText: 'This command requires approval', permissionDenied: true },
          { callId: 'c2', toolName: 'Read', ok: true, resultText: 'ok' },
        ] },
      ],
      hasMore: false,
    });
    renderAt('/conversations/ath_1');
    const notes = await screen.findAllByText(/^Refused: CLI tools run with policy Refuse \(from the captain\)\./);
    expect(notes).toHaveLength(1);
    expect(notes[0].textContent).toContain('Change it in the conversation header (CLI tools), on the captain, or in Settings > Server > CLI Tool Permissions. Rules are in Settings > Security > CLI Tool Permissions.');
    expect(notes[0].textContent).toContain('Approve in Armada fell back to Refuse because this runtime cannot ask Armada for permission.');
    // The fallback is also explained once at the top of the conversation.
    expect(screen.getByTestId('ask-cli-fallback-note')).toHaveTextContent('Approve in Armada fell back to Refuse because this runtime cannot ask Armada for permission.');
  });

  it('marks a live ask.tool call refused for permission and points at the card under Approve in Armada', async () => {
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: messages(), hasMore: false });
    renderAt('/conversations/ath_1');
    await screen.findByRole('group', { name: 'Command: Bash' });
    emit('turn.changed', { conversationId: 'ath_1', turnId: 'turn_1' });
    emit('conversation.tool', { conversationId: 'ath_1', turnId: 'turn_1', phase: 'started', id: 't1', name: 'Bash', arguments: '{"command":"npm publish"}' });
    emit('conversation.tool', { conversationId: 'ath_1', turnId: 'turn_1', phase: 'completed', id: 't1', name: 'Bash', ok: false, result: 'denied', permissionDenied: true });
    expect(await screen.findByText('Denied in Armada (see the permission card).')).toBeInTheDocument();
    expect(screen.getByText('Refused for lack of permission')).toBeInTheDocument();
  });
});

describe('Ask CLI tools policy control', () => {
  it('shows the effective policy and source, and sets the thread policy', async () => {
    const updated: Conversation = { ...thread, cliPermissionPolicy: 'Refuse', cliPermission: { requested: 'Refuse', effective: 'Refuse', source: 'Conversation' } };
    vi.mocked(setConversationCommandPolicy).mockResolvedValue(updated);
    renderAt('/conversations/ath_1');
    const select = await screen.findByRole('combobox', { name: 'CLI tools' }) as HTMLSelectElement;
    await waitFor(() => expect(screen.getByTestId('ask-cli-policy-effective')).toHaveTextContent('Effective: Approve in Armada (from the server default).'));
    // Not an admin: Bypass is not offered.
    expect(Array.from(select.options).map((o) => o.value)).toEqual(['', 'Refuse', 'ApproveInArmada']);

    fireEvent.change(select, { target: { value: 'Refuse' } });
    await waitFor(() => expect(setConversationCommandPolicy).toHaveBeenCalledWith('ath_1', 'Refuse'));
    await waitFor(() => expect(screen.getByTestId('ask-cli-policy-effective')).toHaveTextContent('Effective: Refuse (from this conversation).'));
  });

  it('offers Bypass to admins only behind the strong warning', async () => {
    authValue.isTenantAdmin = true;
    vi.mocked(setConversationCommandPolicy).mockResolvedValue({ ...thread, cliPermissionPolicy: 'Bypass', cliPermission: { requested: 'Bypass', effective: 'Bypass', source: 'Conversation' } });
    renderAt('/conversations/ath_1');
    const select = await screen.findByRole('combobox', { name: 'CLI tools' }) as HTMLSelectElement;
    expect(Array.from(select.options).map((o) => o.value)).toContain('Bypass');

    fireEvent.change(select, { target: { value: 'Bypass' } });
    const dialog = await screen.findByRole('alertdialog');
    expect(dialog).toHaveTextContent('Bypass lets the captain run any command on the Admiral host as the Armada service user without asking.');
    expect(setConversationCommandPolicy).not.toHaveBeenCalled();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Cancel' }));
    expect(setConversationCommandPolicy).not.toHaveBeenCalled();

    fireEvent.change(select, { target: { value: 'Bypass' } });
    fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Use Bypass' }));
    await waitFor(() => expect(setConversationCommandPolicy).toHaveBeenCalledWith('ath_1', 'Bypass'));
  });
});
