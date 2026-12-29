import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import AskArmada from './AskArmada';
import * as api from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import type { Conversation, ConversationFolder, EnumerationResult, WebSocketMessage } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const none = { objects: [], totalRecords: 0 };
  return {
    ...actual,
    enumerateConversations: vi.fn(), enumerateConversationFolders: vi.fn(), createConversationFolder: vi.fn(), updateConversationFolder: vi.fn(),
    deleteConversationFolder: vi.fn(), moveConversations: vi.fn(), createConversation: vi.fn(), sendConversationMessage: vi.fn(async () => ({ messageId: 'amg_1', turnId: 'turn_1' })),
    enumerateConversationMessages: vi.fn(async () => ({ messages: [], hasMore: false })), markConversationRead: vi.fn(async () => undefined),
    getConversationActions: vi.fn(async () => []), getCaptainTools: vi.fn(async () => null), listCaptains: vi.fn(async () => none), listHarbors: vi.fn(async () => []),
    getExecutiveReadiness: vi.fn(async () => null), listVessels: vi.fn(async () => none), listPipelines: vi.fn(async () => none), enumerateFleetActions: vi.fn(async () => none), listBlackBox: vi.fn(async () => none),
  };
});
vi.mock('../lib/askPaging', async (importOriginal) => ({
  ...await importOriginal<typeof import('../lib/askPaging')>(),
  loadAskThreadView: vi.fn(async (id: string) => ({ conversation: talks.find((c) => c.id === id), trackedWork: [], pendingProposals: [] })),
  withToolCalls: async (_id: string, list: unknown) => list,
}));
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatDate: (v: string | null | undefined) => v ?? '', formatRelativeTime: () => '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const handlers = new Set<(msg: WebSocketMessage) => void>();
const socketValue = { reconnectCount: 0, subscribe: (h: (msg: WebSocketMessage) => void) => { handlers.add(h); return () => { handlers.delete(h); }; } };
vi.mock('../context/WebSocketContext', () => ({ useWebSocket: () => socketValue }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1', tenantId: 'ten_1' } } }) }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }), useOptionalNotifications: () => ({ pushToast }) }));
vi.mock('../components/vessels/import/ImportWizard', () => ({ default: () => null }));
vi.mock('../components/artifacts/ArtifactsCard', () => ({ default: () => null }));

// What the server holds, which the mocked calls read.
let talks: Conversation[] = [];
let folders: ConversationFolder[] = [];
const page = <T,>(objects: T[]): EnumerationResult<T> => ({ success: true, totalRecords: objects.length, objects, totalMs: 1 });
const talk = (id: string, title: string, folderId: string | null = null, folderPosition = 0): Conversation => ({ id, title, folderId, folderPosition, employeeId: 'emp_1', userId: 'usr_1', captainId: null, pinned: false, archived: false, lastMessageUtc: '2026-12-01T00:00:00Z' });
const folder = (id: string, name: string, extra: Partial<ConversationFolder> = {}): ConversationFolder => ({
  id, name, employeeId: 'emp_1', parentFolderId: null, position: 0, collapsed: false, depth: 1,
  conversationCount: 1, totalFolders: 0, totalConversations: 1, totalUnread: 0, totalArchived: 0, totalPinned: 0, ...extra,
});

function Location() {
  return <output data-testid="location">{useLocation().pathname}</output>;
}

async function open(path = '/executives/emp_1') {
  render(
    <MemoryRouter initialEntries={[{ pathname: path, state: { newConversation: true } }]}>
      <Routes>
        <Route path="/executives/:executiveId" element={<AskArmada executiveId="emp_1" onExecutive={() => undefined} />} />
        <Route path="/conversations/:conversationId" element={<AskArmada executiveId="emp_1" onExecutive={() => undefined} />} />
      </Routes>
      <Location />
    </MemoryRouter>,
  );
  await screen.findByRole('button', { name: /^Folder Docs/ });
}

const names = () => Array.from(document.querySelectorAll('[data-thread-row] .ask-thread-name')).map((el) => el.textContent);
const settle = () => act(async () => { await new Promise((resolve) => { setTimeout(resolve, 350); }); });
function pick(actions: string, item: string) {
  fireEvent.click(screen.getByRole('button', { name: actions }));
  fireEvent.click(screen.getByRole('menuitem', { name: item }));
}

beforeEach(() => {
  localStorage.clear();
  handlers.clear();
  vi.clearAllMocks();
  talks = [talk('ath_1', 'Alpha', 'cfl_1'), talk('ath_2', 'Beta', 'cfl_2'), talk('ath_3', 'Loose')];
  folders = [folder('cfl_1', 'Docs'), folder('cfl_2', 'Hiring', { position: 1, collapsed: true })];
  vi.mocked(api.enumerateConversationFolders).mockImplementation(async () => page(folders));
  vi.mocked(api.enumerateConversations).mockImplementation(async (query) => page(talks.filter((c) => (query?.search ? c.title.includes(query.search) : query?.unfiled ? !c.folderId : c.folderId === query?.folderId))));
  vi.mocked(api.moveConversations).mockImplementation(async ({ conversationIds, folderId }) => {
    talks = talks.map((c) => (conversationIds.includes(c.id) ? { ...c, folderId } : c));
    return { folderId, moved: conversationIds.length };
  });
  vi.mocked(api.updateConversationFolder).mockImplementation(async (id, data) => {
    folders = folders.map((f) => (f.id === id ? { ...f, ...data } as ConversationFolder : f));
    return folders.find((f) => f.id === id)!;
  });
});

describe('conversation folders on the page', () => {
  it('reads the open folders, and a closed one when it is opened', async () => {
    await open();
    await waitFor(() => expect(names()).toEqual(['Docs', 'Alpha', 'Hiring', 'Loose']));
    expect(api.enumerateConversations).not.toHaveBeenCalledWith(expect.objectContaining({ folderId: 'cfl_2' }));
    fireEvent.click(screen.getByRole('button', { name: /^Folder Hiring/ }));
    await waitFor(() => expect(names()).toEqual(['Docs', 'Alpha', 'Hiring', 'Beta', 'Loose']));
    expect(api.updateConversationFolder).toHaveBeenCalledWith('cfl_2', { collapsed: false });
  });

  it('moves a conversation with the picker, at once', async () => {
    await open();
    let answer: () => void = () => undefined;
    vi.mocked(api.moveConversations).mockImplementationOnce(({ folderId }) => new Promise((resolve) => { answer = () => { talks[2].folderId = folderId; resolve({ folderId, moved: 1 }); }; }));
    pick('Actions for Loose', 'Move to folder...');
    fireEvent.click(screen.getByRole('radio', { name: 'Docs' }));
    fireEvent.click(screen.getByRole('button', { name: 'Move' }));
    expect(names()).toEqual(['Docs', 'Loose', 'Alpha', 'Hiring']);
    await waitFor(() => expect(api.moveConversations).toHaveBeenCalledWith({ conversationIds: ['ath_3'], folderId: 'cfl_1' }));
    await act(async () => { answer(); });
    expect(await screen.findByText('Moved to Docs.')).toBeInTheDocument();
  });

  it('puts the list back when a move is refused, and says why', async () => {
    await open();
    vi.mocked(api.moveConversations).mockRejectedValueOnce(new api.ApiError('The folder is full.', 409, null));
    pick('Actions for Alpha', 'Take out of folder');
    expect(await screen.findByText('The folder is full.')).toBeInTheDocument();
    expect(names()).toEqual(['Docs', 'Alpha', 'Hiring', 'Loose']);
  });

  it('creates a folder in the picker and moves there', async () => {
    await open();
    vi.mocked(api.createConversationFolder).mockImplementation(async ({ name, parentFolderId }) => {
      const created = folder('cfl_9', name, { parentFolderId: parentFolderId ?? null });
      folders = [created, ...folders.map((f) => ({ ...f, position: f.position + 1 }))];
      return created;
    });
    pick('Actions for Loose', 'Move to folder...');
    fireEvent.change(screen.getByRole('textbox', { name: 'New folder here' }), { target: { value: 'Ideas' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create and move' }));
    await waitFor(() => expect(api.moveConversations).toHaveBeenCalledWith({ conversationIds: ['ath_3'], folderId: 'cfl_9' }));
    expect(api.createConversationFolder).toHaveBeenCalledWith({ name: 'Ideas', employeeId: 'emp_1', parentFolderId: null });
  });

  it('states what a delete takes, and goes on until all of it is gone', async () => {
    folders = [folder('cfl_1', 'Docs', { totalConversations: 4, totalArchived: 3, totalPinned: 1 }), folder('cfl_4', 'In', { parentFolderId: 'cfl_1' }), folder('cfl_5', 'Side', { parentFolderId: 'cfl_1', position: 1 })];
    await open('/conversations/ath_1');
    vi.mocked(api.deleteConversationFolder)
      .mockResolvedValueOnce({ complete: false, deletedFolders: 1, deletedConversations: 5, remainingConversations: 2, skipped: [] })
      .mockImplementationOnce(async () => { folders = []; talks = []; return { complete: true, deletedFolders: 2, deletedConversations: 2, remainingConversations: 0, skipped: [] }; });
    pick('Folder actions for Docs', 'Delete');
    const dialog = screen.getByRole('alertdialog');
    expect(dialog).toHaveTextContent('This deletes 7 conversations and 2 subfolders in it. 3 of the conversations are archived. 1 of the conversations are pinned. There is no undo.');
    fireEvent.click(within(dialog).getByRole('button', { name: 'Delete everything' }));
    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/executives/emp_1'));
    expect(api.deleteConversationFolder).toHaveBeenCalledTimes(2);
    expect(names()).toEqual([]);
  });

  it('can keep the conversations, and says when some could not be deleted', async () => {
    await open();
    vi.mocked(api.deleteConversationFolder).mockResolvedValueOnce({ complete: true, deletedFolders: 1, deletedConversations: 0, remainingConversations: 0, skipped: [] });
    pick('Folder actions for Docs', 'Delete');
    fireEvent.click(screen.getByRole('button', { name: 'Keep the conversations' }));
    await waitFor(() => expect(api.deleteConversationFolder).toHaveBeenCalledWith('cfl_1', true));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('success', 'Folder deleted.'));
    vi.mocked(api.deleteConversationFolder).mockResolvedValue({ complete: false, deletedFolders: 0, deletedConversations: 0, remainingConversations: 1, skipped: [] });
    pick('Folder actions for Hiring', 'Delete');
    fireEvent.click(screen.getByRole('button', { name: 'Delete everything' }));
    expect(await screen.findByText('Not everything went: 1 conversations could not be deleted, so the folder is still there.')).toBeInTheDocument();
  });

  it('starts a conversation in a folder with the first message', async () => {
    await open();
    vi.mocked(api.createConversation).mockImplementation(async (data) => { const made = talk('ath_9', 'New', data?.folderId ?? null); talks = [made, ...talks]; return made; });
    pick('Folder actions for Hiring', 'New conversation here');
    expect(await screen.findByText('This conversation starts in the folder Hiring.')).toBeInTheDocument();
    const box = document.querySelector<HTMLTextAreaElement>('textarea')!;
    fireEvent.change(box, { target: { value: 'Hello' } });
    fireEvent.keyDown(box, { key: 'Enter' });
    await waitFor(() => expect(api.createConversation).toHaveBeenCalledWith(expect.objectContaining({ folderId: 'cfl_2' })));
  });

  it('reads again when another client changed the folders of this executive', async () => {
    await open();
    folders = [folder('cfl_1', 'Documents'), folders[1]];
    act(() => { handlers.forEach((h) => h({ type: 'conversation.folders.changed', data: { employeeId: 'emp_2' } })); });
    await settle();
    expect(names()[0]).toBe('Docs');
    act(() => { handlers.forEach((h) => h({ type: 'conversation.folders.changed', data: { employeeId: 'emp_1' } })); });
    await waitFor(() => expect(names()[0]).toBe('Documents'));
  });

  it('searches all folders in one list, and shows where each result is', async () => {
    await open();
    fireEvent.change(screen.getByRole('searchbox'), { target: { value: 'Beta' } });
    await waitFor(() => expect(names()).toEqual(['Beta']));
    expect(document.querySelector('.ask-thread-path')).toHaveTextContent('Hiring');
    const query = vi.mocked(api.enumerateConversations).mock.lastCall?.[0];
    expect(query).toMatchObject({ search: 'Beta' });
    expect(query).not.toHaveProperty('unfiled');
  });
});
