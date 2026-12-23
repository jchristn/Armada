import AsyncStorage from '@react-native-async-storage/async-storage';
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import { AppState, BackHandler, StyleSheet, Text } from 'react-native';
import * as client from 'armada-ai-client';
import type { Conversation, ConversationMessage } from 'armada-ai-client/types/models';
import AskLayout from '../app/(app)/(ask)/_layout';
import AskIndexRoute from '../app/(app)/(ask)/executives/index';
import AskThreadRoute from '../app/(app)/(ask)/conversations/[conversationId]';
import { ASK_PREF_KEYS } from '../ask/AskContext';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider } from '../notifications/NotificationContext';
import { resetAskSessionForTests } from '../screens/AskScreen';
import { SocketProvider } from '../socket/SocketContext';
import { socketFactory, type FakeSocket } from '../test/fakeSocket';
import { ThemeProvider } from '../theme/ThemeContext';
import { MIN_TOUCH } from '../theme/typography';

jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
jest.mock('@dashboard/lib/askPaging', () => require('../test/askFixtures').askPagingMockFactory());

const mockWindow = { width: 440, height: 956 };
jest.mock('react-native/Libraries/Utilities/useWindowDimensions', () => ({
  __esModule: true,
  default: () => ({ width: mockWindow.width, height: mockWindow.height, scale: 3, fontScale: 1 }),
}));

const api = client as jest.Mocked<typeof client>;
const NOW = '2026-10-07T12:00:00Z';

function thread(over: Partial<Conversation> = {}): Conversation {
  return { id: 'thr_1', title: 'Fleet status', captainId: 'cpt_1', employeeId: 'emp_1', pinned: false, archived: false, lastMessageUtc: NOW, unreadCount: 0, ...over };
}

function message(over: Partial<ConversationMessage>): ConversationMessage {
  return { id: 'msg_1', conversationId: 'thr_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'hello', createdUtc: NOW, ...over };
}

let sockets: FakeSocket[] = [];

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
  '(work)/missions/[id]': () => <Text>Mission screen</Text>,
};

async function renderAsk(initialUrl = '/executives') {
  const result = renderRouter(ROUTES, { initialUrl });
  await result;
  await act(async () => { sockets[0]?.open(); });
  await act(async () => { await Promise.resolve(); });
  return { getPathname: () => result.getPathname() };
}

/** Android hardware back: the newest listener runs first; the press is consumed when one returns true. */
type BackListener = Parameters<typeof BackHandler.addEventListener>[1];
const listeners: BackListener[] = [];
function pressBack(): boolean {
  for (let i = listeners.length - 1; i >= 0; i -= 1) {
    if (listeners[i]({} as Parameters<BackListener>[0])) return true;
  }
  return false;
}

const listScreen = () => screen.getByTestId('ask-list-screen', { includeHiddenElements: true });
const listVisible = () => StyleSheet.flatten(listScreen().props.style).display !== 'none';

beforeEach(async () => {
  await AsyncStorage.clear();
  jest.clearAllMocks();
  listeners.length = 0;
  jest.spyOn(BackHandler, 'addEventListener').mockImplementation((_event, handler) => {
    listeners.push(handler);
    return { remove: () => { const i = listeners.indexOf(handler); if (i >= 0) listeners.splice(i, 1); } };
  });
  mockWindow.width = 440;
  mockWindow.height = 956;
  resetAskSessionForTests();
  Object.defineProperty(AppState, 'currentState', { get: () => 'active', configurable: true });
  api.getExecutiveReadiness.mockResolvedValue(undefined as never);
  api.listCaptains.mockResolvedValue({ objects: [{ id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode', model: 'opus' }] } as never);
  api.getCaptainTools.mockResolvedValue({ captainId: 'cpt_1', runtime: 'ClaudeCode', armadaToolCount: 0, askApprovalGated: true } as never);
  api.getConversationActions.mockResolvedValue([]);
  api.enumerateConversations.mockResolvedValue({ objects: [thread(), thread({ id: 'thr_2', title: 'Deploy plan', unreadCount: 2, lastMessageUtc: '2026-10-06T12:00:00Z' })] } as never);
  (api.getConversation as unknown as jest.Mock).mockImplementation(async (id: string) => ({ conversation: thread({ id, title: id === 'thr_2' ? 'Deploy plan' : 'Fleet status' }), trackedWork: [], pendingProposals: [] }));
  api.enumerateConversationMessages.mockImplementation((async (id: string) => ({ messages: [message({ conversationId: id, contentText: `in ${id}` })], hasMore: false })) as never);
  api.markConversationRead.mockResolvedValue(undefined);
});

describe('Executives tab: the conversation list on a phone', () => {
  it('the tab reopens the last conversation, and the back arrow beside its title opens the list in one tap', async () => {
    await AsyncStorage.setItem(ASK_PREF_KEYS.lastThread, '"thr_1"');
    await renderAsk();
    await waitFor(() => expect(screen.getByText('in thr_1')).toBeTruthy());
    expect(listVisible()).toBe(false);
    const back = screen.getByTestId('ask-back-to-list');
    // The unread count of the other conversations rides on the arrow, and is spoken with it.
    expect(back).toHaveProp('accessibilityRole', 'button');
    await waitFor(() => expect(back.props.accessibilityLabel).toBe('Show conversations, 2'));
    await act(async () => { await fireEvent.press(back); });
    expect(listVisible()).toBe(true);
    await waitFor(() => expect(screen.queryByTestId('ask-back-to-list')).toBeNull());
    // The dashboard's list: whose conversations, New conversation, search, archived, Shared with me.
    const list = within(listScreen());
    expect(list.getByTestId('executive-bar-name')).toHaveTextContent(/Armada/);
    expect(list.getByTestId('ask-new-conversation')).toBeTruthy();
    expect(list.getByTestId('ask-thread-search')).toBeTruthy();
    expect(list.getByTestId('ask-show-archived')).toBeTruthy();
    expect(list.getByTestId('ask-show-shared')).toBeTruthy();
    expect(list.getByTestId('ask-thread-row-thr_1')).toBeTruthy();
    expect(list.getByTestId('ask-thread-row-thr_2')).toBeTruthy();
    // Rows are buttons a finger can hit.
    const row = list.getByTestId('ask-thread-row-thr_2');
    expect(row).toHaveProp('accessibilityRole', 'button');
    expect(StyleSheet.flatten(row.props.style).minHeight).toBeGreaterThanOrEqual(MIN_TOUCH);
  });

  it('with no last conversation the tab opens a new one, and its back arrow leads to the list as well', async () => {
    await renderAsk();
    await waitFor(() => expect(screen.getByTestId('ask-empty')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    expect(listVisible()).toBe(true);
  });

  it('opening a conversation from the list and going back returns to the list, by the arrow or Android back', async () => {
    await renderAsk();
    await act(async () => { await fireEvent.press(await screen.findByTestId('ask-back-to-list')); });
    await act(async () => { await fireEvent.press(await screen.findByTestId('ask-thread-row-thr_2')); });
    await waitFor(() => expect(screen.getByText('in thr_2')).toBeTruthy());
    expect(listVisible()).toBe(false);
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    expect(listVisible()).toBe(true);
    // The open one stays marked in the list.
    expect(screen.getByTestId('ask-thread-row-thr_2').props.accessibilityState).toEqual(expect.objectContaining({ selected: true }));
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-thread-row-thr_1')); });
    await waitFor(() => expect(screen.getByText('in thr_1')).toBeTruthy());
    await act(async () => { await Promise.resolve(); });
    let consumed = false;
    await act(async () => { consumed = pressBack(); });
    expect(consumed).toBe(true);
    await waitFor(() => expect(listVisible()).toBe(true));
  });

  it('New conversation in the list opens an empty conversation, whose back arrow returns to the list', async () => {
    await renderAsk();
    await act(async () => { await fireEvent.press(await screen.findByTestId('ask-back-to-list')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-new-conversation')); });
    expect(listVisible()).toBe(false);
    expect(screen.getByTestId('ask-empty')).toBeTruthy();
    expect(screen.getByTestId('ask-input').props.value).toBe('');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    expect(listVisible()).toBe(true);
  });

  it('a conversation opened by its address (a notification, a link) leads back to the list too, keeping its draft', async () => {
    const result = await renderAsk('/conversations/thr_2');
    await waitFor(() => expect(screen.getByText('in thr_2')).toBeTruthy());
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-input'), 'half a question'); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await waitFor(() => expect(result.getPathname()).toBe('/executives'));
    await waitFor(() => expect(listVisible()).toBe(true));
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-thread-row-thr_2')); });
    await waitFor(() => expect(screen.getByTestId('ask-input').props.value).toBe('half a question'));
  });

  it('an executive page\'s Conversations (/executives?executive=&list=1) opens on the list of that executive', async () => {
    await AsyncStorage.setItem(ASK_PREF_KEYS.lastThread, '"thr_1"');
    await renderAsk('/executives?executive=emp_1&list=1');
    await waitFor(() => expect(listVisible()).toBe(true));
    await waitFor(() => expect(api.enumerateConversations).toHaveBeenLastCalledWith(expect.objectContaining({ employeeId: 'emp_1' })));
    expect(screen.getByTestId('ask-thread-row-thr_1')).toBeTruthy();
  });
});

describe('Executives tab: the conversation list on a tablet', () => {
  it('shows the list beside the conversation, with no back arrow, and a row opens beside it', async () => {
    mockWindow.width = 1180;
    mockWindow.height = 820;
    await AsyncStorage.setItem(ASK_PREF_KEYS.lastThread, '"thr_1"');
    await renderAsk();
    await waitFor(() => expect(screen.getByText('in thr_1')).toBeTruthy());
    expect(screen.getByTestId('split-view')).toBeTruthy();
    expect(screen.getByTestId('ask-thread-row-thr_2')).toBeTruthy();
    expect(screen.queryByTestId('ask-back-to-list')).toBeNull();
    expect(screen.queryByTestId('ask-list-screen')).toBeNull();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-thread-row-thr_2')); });
    await waitFor(() => expect(screen.getByText('in thr_2')).toBeTruthy());
    expect(screen.getByTestId('ask-thread-row-thr_1')).toBeTruthy();
  });
});
