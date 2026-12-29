import AsyncStorage from '@react-native-async-storage/async-storage';
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import { AccessibilityInfo, AppState, Platform, StyleSheet, Text } from 'react-native';
import { State, type PanGesture } from 'react-native-gesture-handler';
import { fireGestureHandler, getByGestureTestId } from 'react-native-gesture-handler/jest-utils';
import * as client from 'armada-ai-client';
import type { Conversation, ConversationFolder, ConversationFolderUpdateRequest, ConversationMoveRequest } from 'armada-ai-client/types/models';
import { UNFILED, applyFolderMove, treeOrder, type FolderList } from '@dashboard/lib/conversationFolders';
import AskLayout from '../app/(app)/(ask)/_layout';
import AskIndexRoute from '../app/(app)/(ask)/executives/index';
import AskThreadRoute from '../app/(app)/(ask)/conversations/[conversationId]';
import { AuthProvider } from '../auth/AuthContext';
import { itemAt, organizeRows, placeAt } from '../components/ask/organizeDrop';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider, useNotifications } from '../notifications/NotificationContext';
import { resetAskSessionForTests } from '../screens/AskScreen';
import { SocketProvider } from '../socket/SocketContext';
import { socketFactory, type FakeSocket } from '../test/fakeSocket';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
jest.mock('@dashboard/lib/askPaging', () => require('../test/askFixtures').askPagingMockFactory());

const mockWindow = { width: 440, height: 956 };
jest.mock('react-native/Libraries/Utilities/useWindowDimensions', () => ({
  __esModule: true,
  default: () => ({ width: mockWindow.width, height: mockWindow.height, scale: 3, fontScale: 1 }),
}));

const api = client as jest.Mocked<typeof client>;
/** The height of a row in Organize at the normal text size. */
const ROW = 48;

function folder(id: string, parentFolderId: string | null, position: number, extra: Partial<ConversationFolder> = {}): ConversationFolder {
  return {
    id, employeeId: 'emp_1', parentFolderId, name: id.toUpperCase(), position, collapsed: false, depth: 1,
    conversationCount: 0, totalFolders: 0, totalConversations: 0, totalUnread: 0, totalArchived: 0, totalPinned: 0, ...extra,
  };
}

function talk(id: string, folderId: string | null = null, folderPosition = 0, extra: Partial<Conversation> = {}): Conversation {
  return { id, title: `Talk ${id}`, captainId: 'cpt_1', employeeId: 'emp_1', folderId, folderPosition, pinned: false, archived: false, unreadCount: 0, lastMessageUtc: '2026-12-20T00:00:00Z', ...extra };
}

/** What the Admiral holds: a (a1, x, y, z), b closed (p), and u outside. */
let server: FolderList;

function seed(): FolderList {
  return {
    folders: treeOrder([
      folder('a', null, 0, { conversationCount: 3, totalConversations: 3, totalUnread: 4 }), folder('a1', 'a', 0),
      folder('b', null, 1, { collapsed: true, conversationCount: 1, totalConversations: 1 }),
    ]),
    parts: {
      [UNFILED]: { items: [talk('u')], next: null },
      a: { items: [talk('x', 'a', 0), talk('y', 'a', 1, { unreadCount: 4 }), talk('z', 'a', 2)], next: null },
      a1: { items: [], next: null },
      b: { items: [talk('p', 'b')], next: null },
    },
  };
}

function refuse(message: string, status: number): Error {
  return new client.ApiError(message, status, null as never);
}

let sockets: FakeSocket[] = [];

function ToastProbe() {
  const { toasts } = useNotifications();
  return <>{toasts.map((toast) => <Text key={toast.id} testID={`toast-${toast.severity}`}>{toast.message}</Text>)}</>;
}

function Providers({ children }: { children: ReactNode }) {
  const { sockets: list, factory } = socketFactory();
  sockets = list;
  return (
    <ThemeProvider>
      <AuthProvider>
        <LocaleProvider serverUrl={null} bundledCatalog={() => ({ defaultLocale: 'en', supportedLocales: [], locales: {} })}>
          <SocketProvider serverUrl="http://h:1" token="tok" factory={factory}>
            <NotificationProvider>
              <ApprovalsProvider enabled={false}>{children}</ApprovalsProvider>
              <ToastProbe />
            </NotificationProvider>
          </SocketProvider>
        </LocaleProvider>
      </AuthProvider>
    </ThemeProvider>
  );
}

const ROUTES = {
  _layout: () => <Providers><Slot /></Providers>,
  '(ask)/_layout': AskLayout,
  '(ask)/executives/index': AskIndexRoute,
  '(ask)/conversations/[conversationId]': AskThreadRoute,
};

async function showList() {
  await renderRouter(ROUTES, { initialUrl: '/executives?list=1' });
  await act(async () => { sockets[0]?.open(); });
  await screen.findByTestId('ask-thread-row-u');
}

const press = async (testID: string) => { await act(async () => { await fireEvent.press(screen.getByTestId(testID)); }); };
const longPress = async (testID: string) => { await act(async () => { await fireEvent(screen.getByTestId(testID), 'longPress'); }); };
const emit = async (type: string, data: unknown) => { await act(async () => { sockets[0].message({ type, data }); }); };
/** The folders and conversations on screen, top to bottom. */
const shown = () => screen.getAllByTestId(/^ask-(folder|thread)-row-/).map((row) => String(row.props.testID).replace(/^ask-(folder|thread)-row-/, '')).join(' ');
const reads = () => api.enumerateConversations.mock.calls.map(([query]) => (query?.folderId ?? (query?.unfiled ? 'unfiled' : 'flat')));

beforeEach(async () => {
  await AsyncStorage.clear();
  jest.clearAllMocks();
  mockWindow.width = 440;
  mockWindow.height = 956;
  resetAskSessionForTests();
  Object.defineProperty(AppState, 'currentState', { get: () => 'active', configurable: true });
  server = seed();
  api.getExecutiveReadiness.mockResolvedValue(undefined as never);
  api.listCaptains.mockResolvedValue({ objects: [{ id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode' }] } as never);
  api.getConversationActions.mockResolvedValue([]);
  api.enumerateConversationMessages.mockResolvedValue({ messages: [], hasMore: false });
  (api.getConversation as unknown as jest.Mock).mockImplementation(async (id: string) => ({ conversation: Object.values(server.parts).flatMap((p) => p.items).find((c) => c.id === id) ?? talk(id), trackedWork: [] }));
  api.enumerateConversationFolders.mockImplementation((async () => ({ objects: server.folders, totalRecords: server.folders.length })) as never);
  api.enumerateConversations.mockImplementation((async (query: { folderId?: string; unfiled?: boolean; search?: string }) => {
    if (query.folderId || query.unfiled) return { objects: server.parts[query.folderId ?? UNFILED]?.items ?? [] };
    return { objects: Object.values(server.parts).flatMap((p) => p.items).filter((c) => c.title.toLowerCase().includes((query.search ?? '').toLowerCase())) };
  }) as never);
  api.getConversationFolder.mockImplementation((async (id: string) => server.folders.find((f) => f.id === id)) as never);
  api.moveConversations.mockImplementation((async (request: ConversationMoveRequest) => {
    server = applyFolderMove(server, { kind: 'conversations', request });
    return { folderId: request.folderId, moved: request.conversationIds.length };
  }) as never);
  api.updateConversationFolder.mockImplementation((async (id: string, request: ConversationFolderUpdateRequest) => {
    if (request.beforeFolderId !== undefined) server = applyFolderMove(server, { kind: 'folder', id, request: { parentFolderId: request.parentFolderId ?? null, beforeFolderId: request.beforeFolderId } });
    server = { ...server, folders: server.folders.map((f) => (f.id === id ? { ...f, name: request.name ?? f.name, collapsed: request.collapsed ?? f.collapsed } : f)) };
    return server.folders.find((f) => f.id === id);
  }) as never);
  api.createConversationFolder.mockImplementation((async (request: { name: string; parentFolderId?: string | null }) => {
    const created = folder('new', request.parentFolderId ?? null, -1, { name: request.name });
    server = { folders: treeOrder([...server.folders, created]), parts: { ...server.parts, new: { items: [], next: null } } };
    return created;
  }) as never);
  api.markConversationRead.mockResolvedValue(undefined);
});

describe('the list with folders', () => {
  it('reads the folders, then what is outside them, then each open folder, and shows the tree with its counts', async () => {
    await showList();
    await waitFor(() => expect(shown()).toBe('a a1 x y z b u'));
    expect(reads()[0]).toBe('unfiled');
    expect(reads().slice(1).sort()).toEqual(['a', 'a1']);
    expect(api.enumerateConversationFolders).toHaveBeenCalledWith(expect.objectContaining({ employeeId: 'emp_1' }));
    expect(screen.getByTestId('ask-folder-row-a').props.accessibilityLabel).toBe('Folder A, 3 conversations, 4 unread');
    expect(screen.getByText('This folder is empty.')).toBeTruthy();
    // Subfolders and conversations stand further in than their folder.
    const indent = (id: string) => StyleSheet.flatten(screen.getByTestId(id).props.style).paddingStart as number;
    expect(indent('ask-folder-row-a1')).toBeGreaterThan(indent('ask-folder-row-a'));
    expect(indent('ask-thread-row-x')).toBeGreaterThan(indent('ask-thread-row-u'));
  });

  it('a tap opens or closes a folder and saves that; refused, it is as it was', async () => {
    await showList();
    await press('ask-folder-row-b');
    await waitFor(() => expect(shown()).toBe('a a1 x y z b p u'));
    expect(api.updateConversationFolder).toHaveBeenCalledWith('b', { collapsed: false });
    api.updateConversationFolder.mockRejectedValueOnce(refuse('Not now.', 500));
    await press('ask-folder-row-a');
    await waitFor(() => expect(screen.getByTestId('toast-error')).toHaveTextContent('Not now.'));
    expect(shown()).toBe('a a1 x y z b p u');
  });

  it('each part has its own Load more', async () => {
    const all = api.enumerateConversations.getMockImplementation()!;
    api.enumerateConversations.mockImplementation((async (query: { folderId?: string; continuationToken?: string | null }) => {
      if (query.folderId !== 'a') return all(query as never);
      return query.continuationToken ? { objects: [talk('older', 'a', 9)] } : { objects: server.parts.a.items, continuationToken: 'next' };
    }) as never);
    await showList();
    await act(async () => { await fireEvent.press(await screen.findByTestId('ask-load-more-a')); });
    await waitFor(() => expect(shown()).toBe('a a1 x y z older b u'));
    expect(screen.queryByTestId('ask-load-more-a')).toBeNull();
    expect(screen.queryByTestId('ask-load-more-unfiled')).toBeNull();
  });

  it('reads again when the folders of this executive change, and only the counts when a filed conversation does', async () => {
    await showList();
    await waitFor(() => expect(shown()).toContain('z'));
    api.enumerateConversationFolders.mockClear();
    api.enumerateConversations.mockClear();
    await emit('conversation.folders.changed', { employeeId: 'emp_2' });
    server = applyFolderMove(server, { kind: 'conversations', request: { conversationIds: ['u'], folderId: 'a' } });
    await emit('conversation.folders.changed', { employeeId: 'emp_1' });
    await emit('conversation.folders.changed', { employeeId: 'emp_1' });
    await waitFor(() => expect(shown()).toBe('a a1 u x y z b'));
    expect(api.enumerateConversationFolders).toHaveBeenCalledTimes(1);
    api.enumerateConversations.mockClear();
    server = { ...server, folders: server.folders.map((f) => (f.id === 'b' ? { ...f, totalUnread: 7 } : f)) };
    await emit('conversation.changed', { conversationId: 'p', conversation: talk('p', 'b', 0, { unreadCount: 7 }) });
    await waitFor(() => expect(screen.getByTestId('ask-folder-row-b').props.accessibilityLabel).toContain('7 unread'));
    expect(api.enumerateConversations).not.toHaveBeenCalled();
  });

  it('a search is one flat list whose rows name their folder; what others share has no folders', async () => {
    await showList();
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-thread-search'), 'talk p'); });
    await waitFor(() => expect(shown()).toBe('p'));
    const query = api.enumerateConversations.mock.calls.at(-1)?.[0];
    expect(query).toMatchObject({ search: 'talk p' });
    expect(query).not.toHaveProperty('folderId');
    expect(query).not.toHaveProperty('unfiled');
    expect(screen.getByTestId('ask-thread-path-p')).toHaveTextContent(/B$/);
    expect(screen.queryByTestId('ask-organize')).toBeNull();
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-thread-search'), ''); });
    await waitFor(() => expect(shown()).toBe('a a1 x y z b u'));
    await act(async () => { await fireEvent(screen.getByTestId('ask-show-shared'), 'valueChange', true); });
    await waitFor(() => expect(api.enumerateConversations).toHaveBeenLastCalledWith(expect.objectContaining({ sharedWithMe: true })));
    expect(screen.queryAllByTestId(/^ask-folder-row-/)).toEqual([]);
    expect(screen.queryByTestId('ask-new-folder')).toBeNull();
  });

  it('a server without folders shows the flat list as before, with nothing about folders', async () => {
    api.enumerateConversationFolders.mockRejectedValue(refuse('Not found.', 404));
    await showList();
    await waitFor(() => expect(reads()).toEqual(['flat']));
    expect(api.enumerateConversations).toHaveBeenCalledWith({ employeeId: 'emp_1', maxResults: 50, continuationToken: null, search: '', includeArchived: false });
    for (const id of ['ask-new-folder', 'ask-organize', 'toast-error']) expect(screen.queryByTestId(id)).toBeNull();
    await longPress('ask-thread-row-u');
    expect(screen.getByTestId('ask-action-rename')).toBeTruthy();
    expect(screen.queryByTestId('ask-action-move')).toBeNull();
  });

  it('another failure of the folders is an error with Retry, not a server without folders', async () => {
    api.enumerateConversationFolders.mockRejectedValueOnce(refuse('The database is busy.', 503));
    await renderRouter(ROUTES, { initialUrl: '/executives?list=1' });
    expect(await screen.findByText('The database is busy.')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByText('Retry')); });
    await waitFor(() => expect(shown()).toBe('a a1 x y z b u'));
  });
});

describe('actions', () => {
  it('a conversation moves through the picker, which shows the tree and refuses what would change nothing', async () => {
    await showList();
    await waitFor(() => expect(shown()).toContain('x'));
    await longPress('ask-thread-row-x');
    expect(screen.queryByTestId('ask-action-up')).toBeNull();
    await press('ask-action-move');
    expect(screen.getByTestId('ask-folder-pick-a')).toBeDisabled();
    expect(screen.getByTestId('ask-folder-pick-a1').props.accessibilityLabel).toBe('A1, A / A1');
    await press('ask-folder-pick-b');
    expect(api.moveConversations).toHaveBeenCalledWith({ conversationIds: ['x'], folderId: 'b' });
    await waitFor(() => expect(screen.getByTestId('toast-success')).toHaveTextContent('Moved to B.'));
    expect(shown()).toBe('a a1 y z b u');
    expect(screen.getByTestId('ask-folder-row-b').props.accessibilityLabel).toContain('2 conversations');
  });

  it('a refused move puts the list back and says why', async () => {
    await showList();
    await waitFor(() => expect(shown()).toContain('x'));
    api.moveConversations.mockRejectedValueOnce(refuse('The folder is full.', 409));
    await longPress('ask-thread-row-u');
    await press('ask-action-move');
    await press('ask-folder-pick-a');
    await waitFor(() => expect(screen.getByTestId('toast-error')).toHaveTextContent('The folder is full.'));
    expect(shown()).toBe('a a1 x y z b u');
  });

  it('a conversation goes into a new folder, and out of its folder', async () => {
    await showList();
    await waitFor(() => expect(shown()).toContain('x'));
    await longPress('ask-thread-row-y');
    await press('ask-action-move');
    await press('ask-folder-pick-new');
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-folder-name'), '  Fresh '); });
    await press('ask-folder-name-save');
    await waitFor(() => expect(api.moveConversations).toHaveBeenCalledWith({ conversationIds: ['y'], folderId: 'new' }));
    expect(api.createConversationFolder).toHaveBeenCalledWith({ name: 'Fresh', employeeId: 'emp_1', parentFolderId: null });
    await waitFor(() => expect(shown()).toBe('new y a a1 x z b u'));
    await longPress('ask-thread-row-y');
    await press('ask-action-take-out');
    await waitFor(() => expect(api.moveConversations).toHaveBeenLastCalledWith({ conversationIds: ['y'], folderId: null }));
    await waitFor(() => expect(screen.getByText('Taken out of the folder.')).toBeTruthy());
  });

  it('screen readers move a row with its actions, and hear where it went', async () => {
    const spoken = jest.spyOn(AccessibilityInfo, Platform.OS === 'ios' ? 'announceForAccessibilityWithOptions' : 'announceForAccessibility');
    await showList();
    await waitFor(() => expect(shown()).toContain('y'));
    const row = screen.getByTestId('ask-thread-row-y');
    expect(row.props.accessibilityActions.map((a: { label: string }) => a.label)).toEqual(['Move up', 'Move down', 'Move to folder...', 'Pin', 'Archive', 'Delete']);
    await act(async () => { await fireEvent(row, 'accessibilityAction', { nativeEvent: { actionName: 'move-up' } }); });
    await waitFor(() => expect(shown()).toBe('a a1 y x z b u'));
    expect(api.moveConversations).toHaveBeenCalledWith({ conversationIds: ['y'], folderId: 'a', beforeConversationId: 'x' });
    expect(spoken.mock.calls.map(([message]) => message)).toContain('Moved to A.');
    await act(async () => { await fireEvent(screen.getByTestId('ask-folder-row-b'), 'accessibilityAction', { nativeEvent: { actionName: 'move-up' } }); });
    await waitFor(() => expect(shown()).toBe('b a a1 y x z u'));
  });

  it('the folder sheet renames, nests and moves; its own branch is refused with the reason', async () => {
    await showList();
    await longPress('ask-folder-row-a');
    await press('ask-folder-action-rename');
    expect(screen.getByTestId('ask-folder-name').props.value).toBe('A');
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-folder-name'), 'Release'); });
    await press('ask-folder-name-save');
    await waitFor(() => expect(api.updateConversationFolder).toHaveBeenCalledWith('a', { name: 'Release' }));
    await press('ask-folder-menu-a');
    await press('ask-folder-action-move');
    expect(screen.getByTestId('ask-folder-pick-a1')).toBeDisabled();
    expect(within(screen.getByTestId('ask-folder-pick-a1')).getByText('A folder cannot go into itself or into a folder inside it.')).toBeTruthy();
    await press('ask-folder-pick-b');
    await waitFor(() => expect(api.updateConversationFolder).toHaveBeenCalledWith('a', { parentFolderId: 'b', beforeFolderId: '' }));
    await waitFor(() => expect(shown()).toBe('b u'));
    await press('ask-folder-menu-b');
    await press('ask-folder-action-folder');
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-folder-name'), 'Inner'); });
    await press('ask-folder-name-save');
    await waitFor(() => expect(api.createConversationFolder).toHaveBeenCalledWith({ name: 'Inner', employeeId: 'emp_1', parentFolderId: 'b' }));
  });

  it('a new conversation starts in the folder it was asked for, once', async () => {
    api.createConversation.mockResolvedValue(talk('n', 'a1'));
    api.sendConversationMessage.mockResolvedValue({ messageId: 'm', turnId: 't' });
    await showList();
    await longPress('ask-folder-row-a1');
    await press('ask-folder-action-conversation');
    expect(screen.getByTestId('ask-draft-folder')).toHaveTextContent(/A \/ A1$/);
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-input'), 'Hello'); });
    await press('ask-send');
    await waitFor(() => expect(api.createConversation).toHaveBeenCalledWith(expect.objectContaining({ employeeId: 'emp_1', folderId: 'a1' })));
    await press('ask-back-to-list');
    await press('ask-new-conversation');
    expect(screen.queryByTestId('ask-draft-folder')).toBeNull();
  });
});

describe('deleting a folder', () => {
  const done = { complete: true, deletedFolders: 2, deletedConversations: 3, remainingConversations: 0, skipped: [] };

  it('counts the whole branch, goes on until everything is gone and shows how far it is', async () => {
    let answer: (value: unknown) => void = () => undefined;
    api.deleteConversationFolder
      .mockResolvedValueOnce({ ...done, complete: false, deletedFolders: 0, deletedConversations: 1000, remainingConversations: 12 })
      .mockImplementationOnce(() => new Promise((resolve) => { answer = resolve as never; }));
    await showList();
    await longPress('ask-folder-row-a');
    // Something was archived since the list was read: the dialog counts again.
    server.folders = server.folders.map((f) => (f.id === 'a' ? { ...f, totalArchived: 2, totalPinned: 1 } : f));
    await press('ask-folder-action-delete');
    const dialog = within(screen.getByTestId('ask-folder-delete'));
    expect(dialog.getByText('Delete the folder "A"? This deletes 5 conversations and 1 subfolders in it. 2 of the conversations are archived. 1 of the conversations are pinned. There is no undo. Keep the conversations to move everything in the folder up one level instead.')).toBeTruthy();
    await press('ask-folder-delete-all');
    await waitFor(() => expect(screen.getByTestId('ask-folder-delete-progress')).toHaveTextContent('Deleted 1000 conversations, 12 left.'));
    expect(screen.getByTestId('ask-folder-delete-cancel')).toBeDisabled();
    server = { folders: treeOrder(server.folders.filter((f) => f.id === 'b')), parts: server.parts };
    await act(async () => { answer(done); });
    await waitFor(() => expect(screen.queryByTestId('ask-folder-delete')).toBeNull());
    expect(shown()).toBe('b u');
    expect(api.deleteConversationFolder).toHaveBeenCalledTimes(2);
    expect(api.deleteConversationFolder).toHaveBeenCalledWith('a', false);
  });

  it('can keep the conversations', async () => {
    api.deleteConversationFolder.mockResolvedValue({ ...done, deletedConversations: 0 });
    await showList();
    await longPress('ask-folder-row-a');
    await press('ask-folder-action-delete');
    await press('ask-folder-delete-keep');
    await waitFor(() => expect(api.deleteConversationFolder).toHaveBeenCalledWith('a', true));
    await waitFor(() => expect(screen.queryByTestId('ask-folder-delete')).toBeNull());
  });

  it('says what could not be deleted', async () => {
    api.deleteConversationFolder.mockResolvedValue({ ...done, complete: false, deletedFolders: 0, deletedConversations: 0, remainingConversations: 2 });
    await showList();
    await longPress('ask-folder-row-a');
    await press('ask-folder-action-delete');
    await press('ask-folder-delete-all');
    await waitFor(() => expect(screen.getByTestId('toast-error')).toHaveTextContent('Not everything went: 2 conversations could not be deleted, so the folder is still there.'));
    expect(shown()).toContain('a');
  });

  it('an empty folder is only asked about by name', async () => {
    await showList();
    await longPress('ask-folder-row-a1');
    await press('ask-folder-action-delete');
    expect(screen.getByText('Delete the folder "A1"?')).toBeTruthy();
    expect(screen.queryByTestId('ask-folder-delete-keep')).toBeNull();
  });
});

describe('Organize', () => {
  // Rows: a, a1, (a1 is empty), x, y, z, b, the place outside folders, u.
  const at = (row: number, part = 0.5) => (row + part) * ROW;

  async function drag(from: number, to: number) {
    await act(async () => {
      fireGestureHandler<PanGesture>(getByGestureTestId('ask-organize-pan') as PanGesture, [
        { state: State.BEGAN, y: from, translationY: 0 },
        { state: State.ACTIVE, y: from, translationY: 0 },
        { y: to, translationY: to - from },
        { state: State.END, y: to, translationY: to - from },
      ]);
    });
  }

  async function organize() {
    await showList();
    await waitFor(() => expect(shown()).toContain('z'));
    await press('ask-organize');
    expect(screen.getByTestId('ask-organize-list')).toBeTruthy();
  }

  it('drags a conversation into a folder, to an exact place, and out of folders', async () => {
    await organize();
    await drag(at(8), at(6));
    await waitFor(() => expect(api.moveConversations).toHaveBeenLastCalledWith({ conversationIds: ['u'], folderId: 'b' }));
    await drag(at(5), at(3, 0.2));
    await waitFor(() => expect(api.moveConversations).toHaveBeenLastCalledWith({ conversationIds: ['z'], folderId: 'a', beforeConversationId: 'x' }));
    await drag(at(3), at(7));
    await waitFor(() => expect(api.moveConversations).toHaveBeenLastCalledWith({ conversationIds: ['z'], folderId: null }));
    await press('ask-organize-done');
    await waitFor(() => expect(shown()).toBe('a a1 x y b z'));
    // The moves are seen where they happen: no messages pile up over the list.
    expect(screen.queryByTestId('toast-success')).toBeNull();
  });

  it('drags a folder between and into folders, and refuses its own branch', async () => {
    await organize();
    await drag(at(0), at(1));
    await waitFor(() => expect(screen.getByTestId('toast-error')).toHaveTextContent('A folder cannot go into itself or into a folder inside it.'));
    expect(api.updateConversationFolder).not.toHaveBeenCalled();
    await drag(at(6), at(0, 0.1));
    await waitFor(() => expect(api.updateConversationFolder).toHaveBeenLastCalledWith('b', { parentFolderId: null, beforeFolderId: 'a' }));
    // b stands first now.
    await drag(at(0), at(1));
    await waitFor(() => expect(api.updateConversationFolder).toHaveBeenLastCalledWith('b', { parentFolderId: 'a', beforeFolderId: 'a1' }));
  });

  it('a drag that changes nothing sends nothing, and the rows have the moves as actions', async () => {
    await organize();
    await drag(at(3), at(3, 0.9));
    await drag(at(7), at(0));
    expect(api.moveConversations).not.toHaveBeenCalled();
    expect(screen.queryByTestId('toast-error')).toBeNull();
    expect(screen.getByTestId('ask-organize-y').props.accessibilityActions.map((a: { name: string }) => a.name)).toEqual(['move-up', 'move-down', 'move-to-folder']);
  });

  it('works in the list beside the conversation on a tablet', async () => {
    mockWindow.width = 1180;
    mockWindow.height = 820;
    await organize();
    expect(screen.getByTestId('split-view')).toBeTruthy();
    await drag(at(8), at(0));
    await waitFor(() => expect(api.moveConversations).toHaveBeenCalledWith({ conversationIds: ['u'], folderId: 'a' }));
  });

  it('knows the place under the finger', () => {
    const list = seed();
    const rows = organizeRows(list, new Set());
    expect(rows.map((r) => r.key)).toEqual(['a', 'a1', 'empty:a1', 'x', 'y', 'z', 'b', 'outside', 'u']);
    const talks = { kind: 'conversations', ids: ['u'] } as const;
    const dir = { kind: 'folder', id: 'a1' } as const;
    const place = (y: number, item: Parameters<typeof placeAt>[3]) => placeAt(rows, y, ROW, item, list);
    expect(place(at(2), { ...talks, ids: ['u'] })?.target).toEqual({ kind: 'into', folderId: 'a1' });
    expect(place(at(5, 0.8), { ...talks, ids: ['u'] })).toEqual({ target: { kind: 'end-of-folder', folderId: 'a' }, mark: { kind: 'line', index: 6, depth: 2 } });
    expect(place(at(30), { ...talks, ids: ['x'] })?.target).toEqual({ kind: 'unfiled' });
    expect(place(at(6, 0.9), dir)?.target).toEqual({ kind: 'last-folder', parentId: null });
    expect(place(at(6, 0.1), dir)?.target).toEqual({ kind: 'before-folder', folderId: 'b' });
    list.parts.a.next = 'more';
    expect(placeAt(organizeRows(list, new Set()), at(5, 0.8), ROW, { ...talks, ids: ['u'] }, list)?.target).toEqual({ kind: 'before-conversation', folderId: 'a', conversationId: 'z' });
    expect(place(at(4), dir)?.target).toEqual({ kind: 'last-folder', parentId: 'a' });
    expect(itemAt(rows, at(7), ROW)).toBeNull();
    // An empty list still has the place outside folders.
    expect(organizeRows({ folders: [], parts: {} }, new Set()).map((r) => r.kind)).toEqual(['outside']);
  });
});
