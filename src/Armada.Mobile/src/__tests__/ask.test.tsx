import { expectAnnouncement } from '../test/announcements';
import AsyncStorage from '@react-native-async-storage/async-storage';
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import { AccessibilityInfo, Alert, AppState, Linking, StyleSheet, Text, type AlertButton } from 'react-native';
import * as client from 'armada-ai-client';
import type { Proposal, ConversationMessage, Conversation, CliPermissionRequest } from 'armada-ai-client/types/models';
import AskLayout from '../app/(app)/(ask)/_layout';
import OldAskRoute from '../app/(app)/(ask)/ask/index';
import OldConversationRoute from '../app/(app)/(ask)/ask/[conversationId]';
import AskIndexRoute from '../app/(app)/(ask)/executives/index';
import AskThreadRoute from '../app/(app)/(ask)/conversations/[conversationId]';
import { ASK_PREF_KEYS } from '../ask/AskContext';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider, useNotifications } from '../notifications/NotificationContext';
import { resetAskSessionForTests } from '../screens/AskScreen';
import { SocketProvider } from '../socket/SocketContext';
import { socketFactory, type FakeSocket } from '../test/fakeSocket';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
jest.mock('@dashboard/lib/askPaging', () => require('../test/askFixtures').askPagingMockFactory());

const api = client as jest.Mocked<typeof client>;
const NOW = '2026-10-07T12:00:00Z';

function thread(over: Partial<Conversation> = {}): Conversation {
  return { id: 'thr_1', title: 'Fleet status', captainId: 'cpt_1', pinned: false, archived: false, lastMessageUtc: NOW, unreadCount: 0, ...over };
}

function message(over: Partial<ConversationMessage>): ConversationMessage {
  return { id: 'msg_1', conversationId: 'thr_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'hello', createdUtc: NOW, ...over };
}

function proposal(over: Partial<Proposal> = {}): Proposal {
  return { id: 'prp_1', conversationId: 'thr_1', toolName: 'dispatch', argumentsText: '{"vesselId":"vsl_1"}', summaryText: 'Dispatch 1 mission to api', source: 'Captain', status: 'Pending', ...over };
}

let sockets: FakeSocket[] = [];

/** The toasts on screen, as text (the app shows them through ToastHost). */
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
  '(ask)/ask/index': OldAskRoute,
  '(ask)/ask/[conversationId]': OldConversationRoute,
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

async function emit(type: string, data: unknown) {
  await act(async () => { sockets[0].message({ type, data }); });
}

beforeEach(async () => {
  await AsyncStorage.clear();
  jest.clearAllMocks();
    api.getExecutiveReadiness.mockResolvedValue(undefined as never);
  resetAskSessionForTests();
  Object.defineProperty(AppState, 'currentState', { get: () => 'active', configurable: true });
  api.listCaptains.mockResolvedValue({ objects: [{ id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode', model: 'opus' }] } as never);
  api.getCaptainTools.mockResolvedValue({ captainId: 'cpt_1', runtime: 'ClaudeCode', armadaToolCount: 0, askApprovalGated: true } as never);
  api.getConversationActions.mockResolvedValue([]);
  api.enumerateConversations.mockResolvedValue({ objects: [] } as never);
  (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [], pendingProposals: [] });
  api.enumerateConversationMessages.mockResolvedValue({ messages: [], hasMore: false });
  api.markConversationRead.mockResolvedValue(undefined);
});

describe('executives', () => {
  it('the bar names the executive; picking another one starts a new conversation with it, remembered for the next visit', async () => {
    const OTHER = { id: 'emp_2', name: 'Vera', title: 'Release manager', status: 'Frozen' };
    api.enumerateExecutives.mockResolvedValue({ objects: [{ id: 'emp_1', name: 'Armada', title: 'Chief of staff', status: 'Active', isBuiltIn: true }, OTHER], totalRecords: 2 } as never);
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('executive-bar-name')).toHaveTextContent('Armada, Chief of staff'));
    await act(async () => { await fireEvent.press(screen.getByTestId('executive-bar')); });
    await act(async () => { await fireEvent.press(await screen.findByTestId('executive-pick-emp_2')); });
    await waitFor(() => expect(screen.getByTestId('executive-bar-name')).toHaveTextContent('Vera, Release manager'));
    expect(screen.getByText('Frozen')).toBeTruthy();
    expect(await AsyncStorage.getItem('armada.ask.executive')).toContain('emp_2');
    await waitFor(() => expect(api.enumerateConversations).toHaveBeenLastCalledWith(expect.objectContaining({ employeeId: 'emp_2' })));
  });

  it('a reply is labelled with the executive, and the captain that wrote it shows beside the name', async () => {
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_2', sequence: 2, role: 'Assistant', contentText: 'Started.', captainId: 'cpt_1' })], hasMore: false });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('Started.')).toBeTruthy());
    await waitFor(() => expect(screen.getByTestId('executive-bar-name')).toHaveTextContent('Armada, Chief of staff'));
    expect(screen.getByText('Armada')).toBeTruthy();
    expect(screen.getByLabelText('Written by the captain Ada.')).toHaveTextContent('(Ada)');
  });

  it('the old addresses open the same conversation and keep the text of a first message', async () => {
    const first = await renderAsk('/ask/thr_1');
    await waitFor(() => expect(first.getPathname()).toBe('/conversations/thr_1'));
    await screen.unmount();
    const second = await renderAsk('/ask?prompt=Why%20did%20it%20fail');
    await waitFor(() => expect(second.getPathname()).toBe('/executives'));
    await waitFor(() => expect(screen.getByTestId('ask-input').props.value).toBe('Why did it fail'));
  });
});

describe('Ask Armada', () => {
  it('a new conversation shows the greeting and the quick actions', async () => {
    await renderAsk();
    expect(screen.getByTestId('ask-empty')).toBeTruthy();
    for (const name of ['dispatch', 'fleet-action', 'status', 'health', 'import']) expect(screen.getByTestId(`ask-empty-${name}`)).toBeTruthy();
    expect(screen.getByTestId('ask-send')).toBeDisabled();
  });

  it('the message box and the Send button share one height, and the hint stays on one line', async () => {
    await renderAsk();
    const layout = (height: number) => ({ nativeEvent: { layout: { x: 0, y: 0, width: 100, height } } });
    const minHeight = (testID: string) => StyleSheet.flatten(screen.getByTestId(testID).props.style).minHeight;

    // A Send button taller than the empty box (large text) raises the box to its height.
    await act(async () => { fireEvent(screen.getByTestId('ask-send-wrap'), 'layout', layout(60)); });
    expect(minHeight('ask-input')).toBe(60);
    expect(minHeight('ask-send')).toBe(60);

    // An empty box taller than the button raises the button to the box.
    await act(async () => { fireEvent(screen.getByTestId('ask-input'), 'layout', layout(72)); });
    expect(minHeight('ask-input')).toBe(72);
    expect(minHeight('ask-send')).toBe(72);

    // The hint is one line and goes away once something is typed; a long message does not raise the button.
    expect(screen.getByTestId('ask-input-placeholder', { includeHiddenElements: true }).props.numberOfLines).toBe(1);
    await fireEvent.changeText(screen.getByTestId('ask-input'), 'line one\nline two\nline three');
    expect(screen.queryByTestId('ask-input-placeholder', { includeHiddenElements: true })).toBeNull();
    await act(async () => { fireEvent(screen.getByTestId('ask-input'), 'layout', layout(120)); });
    expect(minHeight('ask-send')).toBe(72);
  });

  it('pressing Return in the message box sends, like Send, and keeps the keyboard up', async () => {
    api.createConversation.mockResolvedValue(thread({ id: 'thr_new', title: 'New conversation' }));
    api.sendConversationMessage.mockResolvedValue({ messageId: 'msg_10', turnId: 'turn_1' });
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread({ id: 'thr_new', activeTurnId: 'turn_1' }), trackedWork: [] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_10', conversationId: 'thr_new', contentText: 'What is running?' })], hasMore: false });
    await renderAsk();
    await waitFor(() => expect(api.listCaptains).toHaveBeenCalled());
    const input = screen.getByTestId('ask-input');
    expect(input.props.returnKeyType).toBe('send');
    expect(input.props.submitBehavior).toBe('submit');

    // Return with nothing sendable does nothing, as the disabled Send button would.
    await act(async () => { fireEvent(screen.getByTestId('ask-input'), 'submitEditing'); });
    expect(api.sendConversationMessage).not.toHaveBeenCalled();

    await fireEvent.changeText(screen.getByTestId('ask-input'), 'What is running?');
    await act(async () => { fireEvent(screen.getByTestId('ask-input'), 'submitEditing'); });
    await waitFor(() => expect(api.sendConversationMessage).toHaveBeenCalledWith('thr_new', 'What is running?', false, expect.any(String)));
    expect(screen.getByTestId('ask-input').props.value).toBe('');
  });

  it('measuring the composer reads each layout event before React Native releases it', async () => {
    await renderAsk();
    // React Native nulls nativeEvent once a handler returns. Queue the input's update first so the button's state
    // updater is not computed eagerly inside its handler, then release both events before React renders.
    const input = { nativeEvent: { layout: { x: 0, y: 0, width: 100, height: 64 } } } as { nativeEvent: unknown };
    const button = { nativeEvent: { layout: { x: 0, y: 0, width: 100, height: 58 } } } as { nativeEvent: unknown };
    await act(async () => {
      fireEvent(screen.getByTestId('ask-input'), 'layout', input);
      fireEvent(screen.getByTestId('ask-send-wrap'), 'layout', button);
      input.nativeEvent = null;
      button.nativeEvent = null;
    });
    expect(StyleSheet.flatten(screen.getByTestId('ask-send').props.style).minHeight).toBe(64);
  });

  it('nobody can answer: a person is told before sending who can change it, and can still send', async () => {
    api.listCaptains.mockResolvedValue({ objects: [] } as never);
    api.getExecutiveReadiness.mockResolvedValue({ state: 'NoCaptain', canChange: false, people: ['Ada Lovelace'] } as never);
    await renderAsk();
    expect(await screen.findByTestId('ask-readiness')).toBeTruthy();
    expect(screen.getByText(/no captain \(AI agent\) may work for you here\. A message waits until this changes\. Ask: Ada Lovelace\./)).toBeTruthy();
    expect(screen.queryByTestId('ask-choose-captain')).toBeNull();
    await act(async () => { await fireEvent.changeText(screen.getByTestId('ask-input'), 'What is going on?'); });
    expect(screen.getByTestId('ask-send')).toBeEnabled();
  });

  it('the composer stays outside the region the banners share, so a short window (landscape with the keyboard) cannot push it off screen', async () => {
    api.listCaptains.mockResolvedValue({ objects: [] } as never);
    api.getExecutiveReadiness.mockResolvedValue({ state: 'NoCaptain', canChange: false, people: ['Ada Lovelace'] } as never);
    await renderAsk();
    expect(await screen.findByTestId('ask-readiness')).toBeTruthy();
    const above = screen.getByTestId('ask-above-composer');
    expect(StyleSheet.flatten(above.props.style)).toMatchObject({ flex: 1, minHeight: 0, overflow: 'hidden' });
    expect(within(above).getByTestId('ask-readiness')).toBeTruthy();
    expect(within(above).queryByTestId('ask-composer')).toBeNull();
    expect(screen.getByTestId('ask-composer')).toBeTruthy();
  });

  it('with captains available, no captain notice is shown once one is selected', async () => {
    await renderAsk();
    await waitFor(() => expect(api.listCaptains).toHaveBeenCalled());
    await waitFor(() => expect(screen.queryByTestId('ask-readiness')).toBeNull());
    expect(screen.queryByTestId('ask-choose-captain')).toBeNull();
  });

  it('the conversation shows its captain at the top; tapping it opens an inline dropdown of captains under the bar', async () => {
    api.listCaptains.mockResolvedValue({ objects: [{ id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode', model: 'opus' }, { id: 'cpt_2', name: 'Grace', runtime: 'Codex' }] } as never);
    api.createConversation.mockResolvedValue(thread({ id: 'thr_new', captainId: 'cpt_2' }));
    api.sendConversationMessage.mockResolvedValue({ messageId: 'msg_1', turnId: 'turn_1' });
    await renderAsk();
    await waitFor(() => expect(screen.getByTestId('ask-captain-bar-name')).toHaveTextContent(/Ada/));
    const bar = screen.getByTestId('ask-captain-bar');
    expect(bar.props.accessibilityState).toMatchObject({ expanded: false });
    await act(async () => { fireEvent.press(bar); });

    // A dropdown in the conversation pane, not a sheet: no Modal, anchored to the bar, inside the pane above the composer.
    const menu = screen.getByTestId('ask-captain-menu');
    expect(within(screen.getByTestId('ask-above-composer')).getByTestId('ask-captain-menu')).toBeTruthy();
    expect(screen.queryByTestId('ask-options')).toBeNull();
    expect(screen.queryByTestId('modal-backdrop')).toBeNull();
    expect(menu.props.accessibilityRole).toBe('radiogroup');
    expect(menu.props.accessibilityLabel).toBe('Captain');
    expect(screen.getByTestId('ask-captain-bar').props.accessibilityState).toMatchObject({ expanded: true });
    const ada = screen.getByTestId('ask-captain-menu-option-cpt_1');
    expect(ada.props.accessibilityRole).toBe('radio');
    expect(ada.props.accessibilityState).toMatchObject({ checked: true });
    expect(screen.getByTestId('ask-captain-menu-option-none')).toBeTruthy();
    expect(screen.getByTestId('ask-captain-menu-option-cpt_2').props.accessibilityLabel).toBe('Grace (Codex)');

    // Choosing a captain closes the dropdown; the new conversation is created with it.
    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-menu-option-cpt_2')); });
    expect(screen.queryByTestId('ask-captain-menu')).toBeNull();
    expect(screen.getByTestId('ask-captain-bar-name')).toHaveTextContent(/Grace/);
    expect(screen.getByTestId('ask-captain-bar').props.accessibilityState).toMatchObject({ expanded: false });
    expect(await AsyncStorage.getItem(ASK_PREF_KEYS.captain)).toBe('"cpt_2"');
    await fireEvent.changeText(screen.getByTestId('ask-input'), 'hi');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-send')); });
    expect(api.createConversation).toHaveBeenCalledWith({ employeeId: 'emp_1', captainId: 'cpt_2' });
  });

  it('the captain dropdown changes an existing conversation through the thread update, and closes on a tap outside or the escape gesture', async () => {
    api.listCaptains.mockResolvedValue({ objects: [{ id: 'cpt_1', name: 'Ada' }, { id: 'cpt_2', name: 'Grace' }] } as never);
    api.updateConversation.mockImplementation(async (_id, patch) => thread(patch as Partial<Conversation>));
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('ask-captain-bar-name')).toHaveTextContent(/Ada/));

    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-bar')); });
    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-menu-scrim')); });
    expect(screen.queryByTestId('ask-captain-menu')).toBeNull();

    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-bar')); });
    await act(async () => { fireEvent(screen.getByTestId('ask-captain-menu'), 'accessibilityEscape'); });
    expect(screen.queryByTestId('ask-captain-menu')).toBeNull();

    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-bar')); });
    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-menu-option-cpt_2')); });
    expect(api.updateConversation).toHaveBeenCalledWith('thr_1', { captainId: 'cpt_2' });
    await waitFor(() => expect(screen.getByTestId('ask-captain-bar-name')).toHaveTextContent(/Grace/));
  });

  it('screen readers land on the chosen captain when the dropdown opens and back on the bar when it closes', async () => {
    const info = AccessibilityInfo as jest.Mocked<typeof AccessibilityInfo>;
    info.isScreenReaderEnabled.mockResolvedValue(true);
    await renderAsk();
    await waitFor(() => expect(screen.getByTestId('ask-captain-bar-name')).toHaveTextContent(/Ada/));
    const focused = () => info.sendAccessibilityEvent.mock.calls.filter(([, type]) => type === 'focus')
      .map(([node]) => (node as unknown as { props: { testID?: string } }).props.testID);
    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-bar')); });
    await waitFor(() => expect(focused()).toEqual(['ask-captain-menu-option-cpt_1']));
    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-bar')); });
    expect(screen.queryByTestId('ask-captain-menu')).toBeNull();
    await waitFor(() => expect(focused()).toEqual(['ask-captain-menu-option-cpt_1', 'ask-captain-bar']));
    info.isScreenReaderEnabled.mockResolvedValue(false);
  });

  it('the captain cannot change during a turn: the bar is disabled and an open dropdown closes', async () => {
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [] });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('ask-captain-bar-name')).toHaveTextContent(/Ada/));
    await act(async () => { fireEvent.press(screen.getByTestId('ask-captain-bar')); });
    expect(screen.getByTestId('ask-captain-menu')).toBeTruthy();
    await emit('turn.changed', { conversationId: 'thr_1', turnId: 'turn_5', state: 'started' });
    expect(screen.queryByTestId('ask-captain-menu')).toBeNull();
    expect(screen.getByTestId('ask-captain-bar').props.accessibilityState).toMatchObject({ disabled: true });
  });

  it('sending creates the conversation, shows the message at once, and streams the reply', async () => {
    api.createConversation.mockResolvedValue(thread({ id: 'thr_new', title: 'New conversation' }));
    api.sendConversationMessage.mockResolvedValue({ messageId: 'msg_10', turnId: 'turn_1' });
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread({ id: 'thr_new', activeTurnId: 'turn_1' }), trackedWork: [] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_10', conversationId: 'thr_new', contentText: 'What is running?' })], hasMore: false });
    await renderAsk();
    await waitFor(() => expect(api.listCaptains).toHaveBeenCalled());

    await fireEvent.changeText(screen.getByTestId('ask-input'), 'What is running?');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-send')); });

    expect(api.createConversation).toHaveBeenCalledWith({ employeeId: 'emp_1', captainId: 'cpt_1' });
    expect(api.sendConversationMessage).toHaveBeenCalledWith('thr_new', 'What is running?', false, expect.any(String));
    await waitFor(() => expect(screen.getByText('What is running?')).toBeTruthy());
    expect(screen.getByTestId('ask-stop')).toBeTruthy();

    await emit('conversation.chunk', { conversationId: 'thr_new', turnId: 'turn_1', delta: 'Two **voyages** are ' });
    await emit('conversation.tool', { conversationId: 'thr_new', turnId: 'turn_1', phase: 'started', id: 'call_1', name: 'status' });
    await emit('conversation.chunk', { conversationId: 'thr_new', turnId: 'turn_1', delta: 'running.' });
    expect(screen.getByTestId('ask-streaming')).toBeTruthy();
    expect(screen.getByText('voyages')).toBeTruthy();
    expect(screen.getByTestId('tool-chip-call_1')).toBeTruthy();

    api.enumerateConversationMessages.mockResolvedValue({
      messages: [
        message({ id: 'msg_10', conversationId: 'thr_new', contentText: 'What is running?' }),
        message({ id: 'msg_11', conversationId: 'thr_new', sequence: 2, role: 'Assistant', contentText: 'Two voyages are running.', captainId: 'cpt_1' }),
      ],
      hasMore: false,
    });
    await emit('turn.changed', { conversationId: 'thr_new', turnId: 'turn_1', state: 'completed', messageId: 'msg_11' });
    await waitFor(() => expect(screen.getByText('Two voyages are running.')).toBeTruthy());
    expect(screen.queryByTestId('ask-streaming')).toBeNull();
    expect(screen.getByTestId('ask-send')).toBeTruthy();
  });

  it('a reply that finishes before the send returns ends the turn: no Stop, no waiting line, the reply shown', async () => {
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [] });
    let resolveSend: (value: { messageId: string; turnId: string }) => void = () => undefined;
    api.sendConversationMessage.mockReturnValue(new Promise((resolve) => { resolveSend = resolve; }));
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(api.enumerateConversationMessages).toHaveBeenCalled());

    await fireEvent.changeText(screen.getByTestId('ask-input'), 'ping');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-send')); });
    expect(screen.getByTestId('ask-stop')).toBeTruthy();

    // The whole turn arrives on the socket while the send's HTTP response is still in flight.
    const persisted = [
      message({ id: 'msg_20', sequence: 1, contentText: 'ping' }),
      message({ id: 'msg_21', sequence: 2, role: 'Assistant', contentText: 'pong', captainId: 'cpt_1' }),
    ];
    api.enumerateConversationMessages.mockResolvedValue({ messages: persisted, hasMore: false });
    await emit('turn.changed', { conversationId: 'thr_1', turnId: 'turn_fast', state: 'started' });
    await emit('conversation.message', { conversationId: 'thr_1', message: persisted[0] });
    await emit('conversation.message', { conversationId: 'thr_1', message: persisted[1] });
    await emit('turn.changed', { conversationId: 'thr_1', turnId: 'turn_fast', state: 'completed', messageId: 'msg_21' });

    await act(async () => { resolveSend({ messageId: 'msg_20', turnId: 'turn_fast' }); });
    await waitFor(() => expect(screen.getByText('pong')).toBeTruthy());
    expect(screen.queryByTestId('ask-stop')).toBeNull();
    expect(screen.queryByTestId('ask-waiting')).toBeNull();
    expect(screen.getByTestId('ask-send')).toBeTruthy();
  });

  it('a captain reply shows its turn duration and, behind an (i), its turn statistics with tool calls and tool time', async () => {
    api.enumerateConversationMessages.mockResolvedValue({
      messages: [
        message({}),
        message({
          id: 'msg_2', sequence: 2, role: 'Assistant', contentText: 'All quiet.', captainId: 'cpt_1', durationMs: 6400,
          toolCalls: [
            { callId: 'c1', toolName: 'armada_status', ok: true, resultText: '{}', elapsedMs: 420 },
            { callId: 'c2', toolName: 'armada_enumerate', ok: true, resultText: '[]', elapsedMs: 1830 },
          ],
        }),
        message({ id: 'msg_3', sequence: 3, role: 'Assistant', contentText: 'No timing here.', captainId: 'cpt_1' }),
      ],
      hasMore: false,
    });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('All quiet.')).toBeTruthy());
    // The dashboard's header duration and per-tool times stay where they were.
    expect(screen.getByLabelText('Turn duration 6.4s')).toBeTruthy();
    expect(screen.getByTestId('tool-chip-c2').props.accessibilityLabel).toContain('1.83s');
    expect(screen.queryByTestId('ask-msg-3-stats-toggle')).toBeNull();

    await act(async () => { fireEvent.press(screen.getByTestId('ask-msg-2-stats-toggle')); });
    const panel = screen.getByTestId('ask-msg-2-stats');
    expect(within(panel).getAllByLabelText(/: /).map((cell) => cell.props.accessibilityLabel)).toEqual(['total: 6.40s', 'tool calls: 2', 'tool time: 2.25s']);
    expect(screen.getByTestId('ask-msg-2-stats-toggle').props.accessibilityState).toMatchObject({ expanded: true });
  });

  it('a captain reply with recorded telemetry shows the full turn statistics behind its (i), and an older reply the fallback', async () => {
    api.enumerateConversationMessages.mockResolvedValue({
      messages: [
        message({}),
        message({
          id: 'msg_2', sequence: 2, role: 'Assistant', contentText: 'All quiet.', captainId: 'cpt_1', durationMs: 2500,
          toolCalls: [{ callId: 'c1', toolName: 'armada_status', ok: true, resultText: '{}', elapsedMs: 250 }],
          metrics: {
            timeToFirstTokenMs: 400,
            timeToFirstTextMs: 1000,
            streamingMs: 2100,
            totalMs: 2500,
            promptTokens: 1050,
            completionTokens: 120,
            totalTokens: 1170,
            tokensPerSecond: 57.14,
            cachedTokens: 900,
            costUsd: 0.0123,
            tokensEstimated: false,
            toolCallCount: 1,
            toolTimeMs: 250,
          },
        }),
        message({
          id: 'msg_3', sequence: 3, role: 'Assistant', contentText: 'Older reply.', captainId: 'cpt_1', durationMs: 900,
          toolCalls: [{ callId: 'c9', toolName: 'armada_status', ok: true, resultText: '{}', elapsedMs: 120 }],
        }),
      ],
      hasMore: false,
    });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('All quiet.')).toBeTruthy());

    await act(async () => { fireEvent.press(screen.getByTestId('ask-msg-2-stats-toggle')); });
    const panel = screen.getByTestId('ask-msg-2-stats');
    expect(within(panel).getAllByLabelText(/: /).map((cell) => cell.props.accessibilityLabel)).toEqual([
      'time to first token: 400ms',
      'time to first text: 1.00s',
      'streaming: 2.10s',
      'tokens/sec: 57.1',
      'output tokens: 120',
      'input tokens: 1050',
      'cached tokens: 900',
      'cost: $0.0123',
      'total: 2.50s',
      'tool calls: 1',
      'tool time: 250ms',
    ]);
    expect(screen.getByTestId('ask-msg-2-stats-cost')).toBeTruthy();

    // A reply written before the Admiral recorded telemetry keeps today's rows: total, tool calls, tool time.
    await act(async () => { fireEvent.press(screen.getByTestId('ask-msg-3-stats-toggle')); });
    expect(within(screen.getByTestId('ask-msg-3-stats')).getAllByLabelText(/: /).map((cell) => cell.props.accessibilityLabel)).toEqual(['total: 900ms', 'tool calls: 1', 'tool time: 120ms']);
  });

  it('the transcript keeps its newest message in view when its viewport shrinks (the keyboard opening)', async () => {
    const { FlatList } = jest.requireActual<typeof import('react-native')>('react-native');
    const scrollToOffset = jest.spyOn(FlatList.prototype, 'scrollToOffset');
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({}), message({ id: 'msg_2', sequence: 2, role: 'Assistant', contentText: 'Latest reply.' })], hasMore: false });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('Latest reply.')).toBeTruthy());
    await fireEvent(screen.getByTestId('ask-transcript'), 'contentSizeChange', 390, 2000);
    scrollToOffset.mockClear();
    await fireEvent(screen.getByTestId('ask-transcript'), 'layout', { nativeEvent: { layout: { x: 0, y: 0, width: 390, height: 240 } } });
    expect(scrollToOffset).toHaveBeenCalledWith({ offset: 1760, animated: false });
    // Scrolled up (a drag) to read older messages: a layout change leaves the position alone.
    const up = { nativeEvent: { contentOffset: { y: 0 }, contentSize: { height: 2000, width: 390 }, layoutMeasurement: { height: 240, width: 390 } } };
    await fireEvent(screen.getByTestId('ask-transcript'), 'scrollBeginDrag', up);
    await fireEvent.scroll(screen.getByTestId('ask-transcript'), up);
    await fireEvent(screen.getByTestId('ask-transcript'), 'scrollEndDrag', up);
    scrollToOffset.mockClear();
    await fireEvent(screen.getByTestId('ask-transcript'), 'layout', { nativeEvent: { layout: { x: 0, y: 0, width: 390, height: 500 } } });
    expect(scrollToOffset).not.toHaveBeenCalled();
    scrollToOffset.mockRestore();
  });

  it('a failed send drops the optimistic message and reports the error', async () => {
    api.createConversation.mockResolvedValue(thread({ id: 'thr_new' }));
    api.sendConversationMessage.mockRejectedValue(new Error('captain offline'));
    await renderAsk();
    await waitFor(() => expect(api.listCaptains).toHaveBeenCalled());
    await fireEvent.changeText(screen.getByTestId('ask-input'), 'hi');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-send')); });
    await waitFor(() => expect(screen.queryByText('hi')).toBeNull());
  });

  it('a message that was not sent comes back, and after a lost connection it is sent again as the same message', async () => {
    api.createConversation.mockResolvedValue(thread({ id: 'thr_new' }));
    api.sendConversationMessage.mockRejectedValueOnce(new client.NetworkError('connection lost', null)).mockResolvedValue({ messageId: 'msg_10', turnId: 'turn_1' });
    await renderAsk();
    await waitFor(() => expect(screen.getByTestId('executive-bar-name')).toBeTruthy());
    await fireEvent.changeText(screen.getByTestId('ask-input'), 'Ship the release');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-send')); });
    await waitFor(() => expect(screen.getByTestId('ask-input').props.value).toBe('Ship the release'));
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-send')); });
    await waitFor(() => expect(api.sendConversationMessage).toHaveBeenCalledTimes(2));
    expect(api.createConversation).toHaveBeenCalledTimes(1);
    expect(api.sendConversationMessage.mock.calls[1][3]).toBe(api.sendConversationMessage.mock.calls[0][3]);
    await waitFor(() => expect(screen.getByTestId('ask-input').props.value).toBe(''));
  });

  it('an older list of conversations does not replace the one that was asked for later', async () => {
    await renderAsk();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    let answerOld: (value: unknown) => void = () => undefined;
    api.enumerateConversations.mockImplementation((({ search }: { search?: string }) => (search === 'old'
      ? new Promise((resolve) => { answerOld = resolve; })
      : Promise.resolve({ objects: [thread({ id: 'thr_new', title: 'Newer' })] }))) as never);
    await fireEvent.changeText(screen.getByTestId('ask-thread-search'), 'old');
    await waitFor(() => expect(api.enumerateConversations).toHaveBeenLastCalledWith(expect.objectContaining({ search: 'old' })));
    await fireEvent.changeText(screen.getByTestId('ask-thread-search'), 'new');
    await waitFor(() => expect(screen.getByText('Newer')).toBeTruthy());
    await act(async () => { answerOld({ objects: [thread({ id: 'thr_old', title: 'Older' })] }); });
    expect(screen.queryByText('Older')).toBeNull();
    expect(screen.getByText('Newer')).toBeTruthy();
  });

  it('a pending proposal shows a confirm card with the exact arguments; Approve runs it', async () => {
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [], pendingProposals: [proposal()] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_2', sequence: 2, role: 'Assistant', kind: 'ActionProposal', proposalId: 'prp_1', contentText: '' })], hasMore: false });
    api.answerInboxItem.mockResolvedValue({ proposal: proposal({ status: 'Executed', executedUtc: NOW, resultText: '{"ok":true}' }) } as never);
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('confirm-card-prp_1')).toBeTruthy());
    expect(screen.getByText('Approval needed')).toBeTruthy();
    expect(screen.getByText('Dispatch 1 mission to api')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('confirm-args-prp_1'));
    expect(screen.getByText(/"vesselId": "vsl_1"/)).toBeTruthy();

    await act(async () => { await fireEvent.press(screen.getByTestId('proposal-approve-prp_1')); });
    expect(api.answerInboxItem).toHaveBeenCalledWith('prp_1', { option: 'approve', reason: undefined });
    await waitFor(() => expect(screen.queryByTestId('proposal-approve-prp_1')).toBeNull());
  });

  it('a proposal decided elsewhere updates the card from the socket; Deny takes a reason the employee reads', async () => {
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [], pendingProposals: [proposal({ id: 'prp_2' })] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_2', sequence: 2, role: 'Assistant', kind: 'ActionProposal', proposalId: 'prp_2' })], hasMore: false });
    api.answerInboxItem.mockResolvedValue({ proposal: proposal({ id: 'prp_2', status: 'Rejected' }) } as never);
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('proposal-deny-prp_2')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('proposal-deny-prp_2'));
    expect(api.answerInboxItem).not.toHaveBeenCalled();
    await fireEvent.changeText(screen.getByTestId('deny-reason'), 'Use staging');
    await act(async () => { await fireEvent.press(screen.getByTestId('deny-confirm')); });
    expect(api.answerInboxItem).toHaveBeenCalledWith('prp_2', { option: 'deny', reason: 'Use staging' });
    await waitFor(() => expect(screen.getByText('Denied. Nothing was run.')).toBeTruthy());
  });

  it('a CLI permission request in the conversation can be allowed once', async () => {
    const request: CliPermissionRequest = { id: 'cpr_1', conversationId: 'thr_1', messageId: 'msg_3', toolName: 'Bash', summaryText: 'git status', status: 'Pending', canDecide: true, canRemember: true, captainId: 'cpt_1', captainName: 'Ada', expiresUtc: '2099-01-01T00:00:00Z' };
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [], pendingCliPermissions: [request] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_3', sequence: 3, role: 'Assistant', kind: 'CliPermission' })], hasMore: false });
    api.decideCliPermissionRequest.mockResolvedValue({ ...request, status: 'Allowed', decisionSource: 'Approver' });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('cli-permission-cpr_1')).toBeTruthy());
    expect(screen.getByText('Permission needed')).toBeTruthy();
    expect(screen.getByText('git status')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('cli-allow-cpr_1')); });
    expect(api.decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'AllowOnce' });
    // A decided card collapses to its header and command; tapping the header expands it.
    await waitFor(() => expect(screen.getByTestId('cli-permission-summary-line-cpr_1')).toBeTruthy());
    expect(screen.queryByText(/Allowed. The captain ran the tool./)).toBeNull();
    await act(async () => { await fireEvent.press(screen.getByTestId('cli-permission-header-cpr_1')); });
    expect(screen.getByText(/Allowed. The captain ran the tool./)).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('cli-permission-header-cpr_1')); });
    expect(screen.queryByText(/Allowed. The captain ran the tool./)).toBeNull();
  });

  it('a CLI permission request can be denied with a message for the captain', async () => {
    const request: CliPermissionRequest = { id: 'cpr_2', conversationId: 'thr_1', messageId: 'msg_3', toolName: 'Bash', summaryText: 'rm -rf build', status: 'Pending', canDecide: true };
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [], pendingCliPermissions: [request] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_3', sequence: 3, role: 'Assistant', kind: 'CliPermission' })], hasMore: false });
    api.decideCliPermissionRequest.mockResolvedValue({ ...request, status: 'Denied', decisionMessage: 'Use make clean' });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('cli-deny-cpr_2')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('cli-deny-cpr_2'));
    await fireEvent.changeText(screen.getByTestId('cli-deny-message'), 'Use make clean');
    await act(async () => { await fireEvent.press(screen.getByTestId('cli-deny-confirm')); });
    expect(api.decideCliPermissionRequest).toHaveBeenCalledWith('cpr_2', { decision: 'Deny', message: 'Use make clean' });
  });

  it('the / menu runs a quick action that needs no input and shows its result', async () => {
    api.getConversationActions.mockResolvedValue([{ name: 'status', command: '/status', toolName: 'status', title: 'Status', description: 'Summarize all active work in Armada' }]);
    api.createConversation.mockResolvedValue(thread({ id: 'thr_q' }));
    api.runConversationAction.mockResolvedValue(proposal({ id: 'prp_q', conversationId: 'thr_q', toolName: 'status', source: 'QuickAction', status: 'Executed', summaryText: 'Status' }));
    await renderAsk();
    await waitFor(() => expect(api.getConversationActions).toHaveBeenCalled());
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread({ id: 'thr_q' }), trackedWork: [] });
    api.enumerateConversationMessages.mockResolvedValue({
      messages: [message({ id: 'msg_r', conversationId: 'thr_q', role: 'System', kind: 'ActionResult', proposalId: 'prp_q', contentText: 'No **active** work.' })],
      hasMore: false,
    });
    await fireEvent.changeText(screen.getByTestId('ask-input'), '/st');
    expect(screen.getByTestId('ask-quick-menu')).toBeTruthy();
    expect(screen.queryByTestId('ask-quick-dispatch')).toBeNull();
    // The highlighted entry is runnable, so Send is enabled.
    expect(screen.getByTestId('ask-send')).toBeEnabled();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-quick-status')); });
    expect(api.runConversationAction).toHaveBeenCalledWith('thr_q', 'status', {});
    await waitFor(() => expect(screen.getByText('Action result')).toBeTruthy());
    expect(screen.getByText('active')).toBeTruthy();
  });

  it('the /dispatch form validates, then submits the shared dispatch arguments', async () => {
    api.listVessels.mockResolvedValue({ objects: [{ id: 'vsl_1', name: 'api' }] } as never);
    api.listPipelines.mockResolvedValue({ objects: [] } as never);
    api.createConversation.mockResolvedValue(thread({ id: 'thr_d' }));
    api.runConversationAction.mockResolvedValue(proposal({ id: 'prp_d', conversationId: 'thr_d', source: 'QuickAction', status: 'Executed' }));
    await renderAsk();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-empty-dispatch')); });
    await waitFor(() => expect(screen.getByTestId('ask-dispatch-form')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('dispatch-submit')); });
    expect(screen.getByText('Add at least one mission.')).toBeTruthy();
    expect(api.runConversationAction).not.toHaveBeenCalled();
    await fireEvent.changeText(screen.getByTestId('dispatch-mission-0-title'), 'Fix the login bug');
    await act(async () => { await fireEvent.press(screen.getByTestId('dispatch-submit')); });
    expect(api.runConversationAction).toHaveBeenCalledWith('thr_d', 'dispatch', {
      title: 'Fix the login bug', vesselId: 'vsl_1', missions: [{ title: 'Fix the login bug', description: 'Fix the login bug' }],
    });
  });

  it('the conversation list searches, opens a conversation, and keeps unread badges live', async () => {
    api.enumerateConversations.mockResolvedValue({ objects: [thread(), thread({ id: 'thr_2', title: 'Deploy plan', unreadCount: 3 })] } as never);
    await renderAsk();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await waitFor(() => expect(screen.getByTestId('ask-thread-row-thr_2')).toBeTruthy());
    expect(screen.getByText('3')).toBeTruthy();

    await emit('conversation.changed', { conversationId: 'thr_2', conversation: thread({ id: 'thr_2', title: 'Deploy plan', unreadCount: 4 }) });
    expect(screen.getByText('4')).toBeTruthy();

    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread({ id: 'thr_2', title: 'Deploy plan' }), trackedWork: [] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'm', conversationId: 'thr_2', contentText: 'ship it' })], hasMore: false });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-thread-row-thr_2')); });
    await waitFor(() => expect(screen.getByText('ship it')).toBeTruthy());
    expect(api.markConversationRead).toHaveBeenCalledWith('thr_2');
    expect(await AsyncStorage.getItem(ASK_PREF_KEYS.lastThread)).toBe('"thr_2"');
  });

  it('reopens the last conversation once per app session', async () => {
    await AsyncStorage.setItem(ASK_PREF_KEYS.lastThread, '"thr_1"');
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ contentText: 'from last time' })], hasMore: false });
    await renderAsk();
    await waitFor(() => expect(screen.getByText('from last time')).toBeTruthy());
    expect(api.getConversation).toHaveBeenCalledWith('thr_1');
  });

  it('a prefilled /ask (?prompt=) starts a new conversation with the prompt in the composer, not the last one', async () => {
    await AsyncStorage.setItem(ASK_PREF_KEYS.lastThread, '"thr_1"');
    const prompt = 'Show me the pertinent details from the black box for mission msn_1 and give me your opinion on why it failed and what could have been done differently.';
    await renderAsk(`/executives?prompt=${encodeURIComponent(prompt)}`);
    await waitFor(() => expect(screen.getByTestId('ask-input').props.value).toBe(prompt));
    expect(screen.getByTestId('ask-empty')).toBeTruthy();
    expect(api.getConversation).not.toHaveBeenCalledWith('thr_1');
    // Nothing is sent until the user does.
    expect(api.sendConversationMessage).not.toHaveBeenCalled();
  });

  it('deleting the open conversation asks first and returns to a new conversation', async () => {
    api.deleteConversation.mockResolvedValue(undefined);
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(api.getConversation).toHaveBeenCalledWith('thr_1'));
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-open-options')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-options-delete')); });
    expect(screen.getByText('Delete conversation')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-delete-confirm-confirm')); });
    expect(api.deleteConversation).toHaveBeenCalledWith('thr_1');
    await waitFor(() => expect(screen.getByTestId('ask-empty')).toBeTruthy());
  });

  it('live work cards follow ask.work events and link to the work', async () => {
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [{ id: 'trk_1', conversationId: 'thr_1', entityType: 'Voyage', entityId: 'vyg_1', title: 'Login fix', status: 'InProgress', state: 'Active' }] });
    api.getTrackedWork.mockResolvedValue(null as never);
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_r', role: 'System', kind: 'ActionResult', trackedWorkId: 'trk_1', contentText: 'Dispatched.' })], hasMore: false });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('work-card-trk_1')).toBeTruthy());
    expect(screen.getByTestId('ask-work-strip')).toBeTruthy();
    await emit('conversation.work', {
      conversationId: 'thr_1', trackedWorkId: 'trk_1',
      snapshot: { trackedWorkId: 'trk_1', entityType: 'Voyage', entityId: 'vyg_1', title: 'Login fix', status: 'InProgress', state: 'Active', missions: [{ id: 'msn_1', title: 'Fix login', status: 'Complete' }, { id: 'msn_2', title: 'Add test', status: 'Failed' }] },
    });
    expect(screen.getByText(/2 of 2 finished/)).toHaveTextContent(/1 failed/);
    expect(screen.getByText('Fix login')).toBeTruthy();
  });

  it('a WorkReport renders as a captain reply tagged Report; the live card stays on the message that started the work', async () => {
    const outcome = [
      'Voyage "Run tests" finished (1 of 1 missions done).',
      '',
      '**Outcome** (took 3m 12s)',
      '- Mission "Run Test.Automated" on DocConverter: complete, landed. Took 3m 05s.',
      '  - UnitTest check "Test.Automated" passed (exit code 0, 2m 40s): 412 passed, 0 failed of 412 tests.',
      '  - Captain\'s final message: "All 412 tests passed."',
    ].join('\n');
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread(), trackedWork: [{ id: 'trk_1', conversationId: 'thr_1', entityType: 'Voyage', entityId: 'vyg_1', title: 'Run tests', status: 'Complete', state: 'Finished' }] });
    api.getTrackedWork.mockResolvedValue(null as never);
    api.enumerateConversationMessages.mockResolvedValue({
      messages: [
        message({ id: 'msg_a', sequence: 1, role: 'Assistant', contentText: 'Starting the run.', captainId: 'cpt_1' }),
        message({ id: 'msg_r', sequence: 2, role: 'System', kind: 'ActionResult', trackedWorkId: 'trk_1', contentText: 'Dispatched.' }),
        message({ id: 'msg_u', sequence: 3, role: 'System', kind: 'WorkUpdate', trackedWorkId: 'trk_1', contentText: outcome }),
        message({
          id: 'msg_w', sequence: 4, role: 'Assistant', kind: 'WorkReport', trackedWorkId: 'trk_1', captainId: 'cpt_1', durationMs: 4200,
          contentText: 'The voyage finished and all 412 tests passed.',
          toolCalls: [{ callId: 'c9', toolName: 'armada_voyage_status', ok: true, resultText: '{}', elapsedMs: 300 }],
        }),
      ],
      hasMore: false,
    });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('The voyage finished and all 412 tests passed.')).toBeTruthy());

    // Same captain bubble as a reply (duration, tool chips, statistics), plus the Report tag.
    const report = screen.getByTestId('ask-msg-4');
    expect(within(report).getByTestId('ask-msg-4-report')).toHaveTextContent('Report');
    expect(within(report).getByLabelText('Turn duration 4.2s')).toBeTruthy();
    expect(within(report).getByTestId('tool-chip-c9')).toBeTruthy();
    expect(within(report).getByTestId('ask-msg-4-stats-toggle')).toBeTruthy();
    // A plain reply has no tag.
    expect(screen.queryByTestId('ask-msg-1-report')).toBeNull();

    // The card is hosted by the ActionResult, never by the report.
    expect(within(screen.getByTestId('ask-msg-2')).getByTestId('work-card-trk_1')).toBeTruthy();
    expect(within(report).queryByTestId('work-card-trk_1')).toBeNull();

    // The multi-line outcome milestone renders its outcome lines, nested list included.
    const milestone = screen.getByTestId('ask-msg-3');
    expect(within(milestone).getByText(/Mission "Run Test\.Automated" on DocConverter: complete, landed\. Took 3m 05s\./)).toBeTruthy();
    expect(within(milestone).getByText(/UnitTest check "Test\.Automated" passed \(exit code 0, 2m 40s\): 412 passed, 0 failed of 412 tests\./)).toBeTruthy();
    expect(within(milestone).getByText(/Captain's final message: "All 412 tests passed\."/)).toBeTruthy();
  });

  it('a WorkReport arriving live is announced as a report', async () => {
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(api.enumerateConversationMessages).toHaveBeenCalled());
    await emit('conversation.message', { conversationId: 'thr_1', message: message({ id: 'msg_w', sequence: 5, role: 'Assistant', kind: 'WorkReport', trackedWorkId: 'trk_1', captainId: 'cpt_1', contentText: 'All 412 tests passed.' }) });
    await waitFor(() => expect(screen.getByTestId('ask-msg-5-report')).toBeTruthy());
    expectAnnouncement('Report: All 412 tests passed.');
  });

  it('a failed turn is shown inline', async () => {
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread({ activeTurnId: 'turn_9' }), trackedWork: [] });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('ask-waiting')).toBeTruthy());
    // The waiting line rotates; its spoken label does not, so TalkBack's live region speaks it once.
    expect(screen.getByTestId('ask-waiting').props.accessibilityLabel).toBe('Thinking...');
    await emit('turn.changed', { conversationId: 'thr_1', turnId: 'turn_9', state: 'failed', error: 'runtime not found' });
    await waitFor(() => expect(screen.getByTestId('ask-turn-error')).toBeTruthy());
    expect(screen.getByText('The captain turn failed: runtime not found')).toBeTruthy();
    // VoiceOver has no live regions: the failure is announced, queued behind current speech.
    expectAnnouncement('The captain turn failed: runtime not found');
  });

  it('a failed turn shows its error once, with its duration and tool calls, after the saved error arrives', async () => {
    (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: thread({ activeTurnId: 'turn_9' }), trackedWork: [] });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ id: 'msg_1', sequence: 1, role: 'User', contentText: 'Dispatch the batch' })], hasMore: false });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByTestId('ask-waiting')).toBeTruthy());
    const reason = 'The captain reached the 15 min turn limit.';
    await emit('turn.changed', { conversationId: 'thr_1', turnId: 'turn_9', state: 'failed', error: reason });
    await waitFor(() => expect(screen.getByTestId('ask-turn-error')).toBeTruthy());
    await emit('conversation.message', { conversationId: 'thr_1', message: message({
      id: 'msg_2', sequence: 2, role: 'System', kind: 'Error', contentText: reason, durationMs: 900000,
      toolCalls: [{ id: 'tc1', callId: 'c7', toolName: 'mcp__armada__armada_dispatch', ok: true, resultText: '{}' }],
    }) });
    await waitFor(() => expect(screen.getByTestId('ask-msg-2')).toBeTruthy());
    // The saved error replaces the live alert: the reason is shown once.
    expect(screen.queryByTestId('ask-turn-error')).toBeNull();
    expect(screen.getAllByText(reason)).toHaveLength(1);
    const error = screen.getByTestId('ask-msg-2');
    expect(within(error).getByLabelText('Turn duration 900s')).toBeTruthy();
    expect(within(error).getByTestId('tool-chip-c7')).toBeTruthy();
  });

  it('links in captain replies open app pages in the app and web pages outside, after naming the real host', async () => {
    const open = jest.spyOn(Linking, 'openURL').mockResolvedValue(true);
    const alert = jest.spyOn(Alert, 'alert').mockImplementation(() => undefined);
    api.enumerateConversationMessages.mockResolvedValue({
      messages: [message({ role: 'Assistant', contentText: 'See [the mission](/missions/msn_5), [github.com/acme/repo/pull/12](https://evil.example/x) and [mail](mailto:a@b.example).' })],
      hasMore: false,
    });
    const app = await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('github.com/acme/repo/pull/12')).toBeTruthy());
    await fireEvent.press(screen.getByText('github.com/acme/repo/pull/12'));
    // The link text claims GitHub; the confirmation names the real destination, and nothing opens before it.
    expect(open).not.toHaveBeenCalled();
    expect(alert).toHaveBeenCalledTimes(1);
    expect(alert.mock.calls[0][0]).toBe('Open evil.example?');
    expect(alert.mock.calls[0][1]).toContain('https://evil.example/x');
    const buttons = alert.mock.calls[0][2] as AlertButton[];
    await act(async () => { buttons.find((b) => b.text === 'Open')!.onPress!(); });
    await waitFor(() => expect(open).toHaveBeenCalledWith('https://evil.example/x'));
    await fireEvent.press(screen.getByText('mail'));
    expect(alert).toHaveBeenCalledTimes(1);
    await act(async () => { await fireEvent.press(screen.getByText('the mission')); });
    expect(app.getPathname()).toBe('/missions/msn_5');
    open.mockRestore();
    alert.mockRestore();
  });
});

describe('Ask Armada conversation list actions', () => {
  const two = () => [thread(), thread({ id: 'thr_2', title: 'Deploy plan', lastMessageUtc: '2026-10-06T12:00:00Z' })];

  async function openList() {
    api.enumerateConversations.mockResolvedValue({ objects: two() } as never);
    await renderAsk();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await waitFor(() => expect(screen.getByTestId('ask-thread-row-thr_2')).toBeTruthy());
  }

  async function longPress(id: string) {
    await act(async () => { await fireEvent(screen.getByTestId(`ask-thread-row-${id}`), 'longPress'); });
    expect(screen.getByTestId('ask-thread-actions')).toBeTruthy();
  }

  async function swipeAction(id: string, action: string) {
    await act(async () => { await fireEvent(screen.getByTestId(`ask-thread-row-${id}`), 'accessibilityAction', { nativeEvent: { actionName: action } }); });
  }

  /** One delete dialog, the list's own (the options sheet's is not opened as well). */
  function expectDialogInsideList() {
    const list = screen.getByTestId('ask-list-screen');
    expect(within(list).getByTestId('ask-delete-confirm')).toBeTruthy();
    expect(screen.getAllByTestId('ask-delete-confirm')).toHaveLength(1);
  }

  it('Delete from the row menu confirms inside the list, deletes on the server, and drops the row', async () => {
    api.deleteConversation.mockResolvedValue(undefined);
    await openList();
    await longPress('thr_2');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-action-delete')); });
    expect(screen.queryByTestId('ask-thread-actions')).toBeNull();
    expectDialogInsideList();
    expect(api.deleteConversation).not.toHaveBeenCalled();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-delete-confirm-confirm')); });
    expect(api.deleteConversation).toHaveBeenCalledWith('thr_2');
    await waitFor(() => expect(screen.queryByTestId('ask-thread-row-thr_2')).toBeNull());
    expect(screen.getByTestId('ask-thread-row-thr_1')).toBeTruthy();
    expect(screen.getByTestId('toast-success')).toHaveTextContent('Conversation deleted.');
    expect(screen.queryByTestId('ask-delete-confirm')).toBeNull();
  });

  it('the swipe Delete confirms inside the list too; Cancel deletes nothing', async () => {
    api.deleteConversation.mockResolvedValue(undefined);
    await openList();
    await swipeAction('thr_2', 'delete');
    expectDialogInsideList();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-delete-confirm-cancel')); });
    expect(api.deleteConversation).not.toHaveBeenCalled();
    expect(screen.getByTestId('ask-thread-row-thr_2')).toBeTruthy();
    await swipeAction('thr_2', 'delete');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-delete-confirm-confirm')); });
    expect(api.deleteConversation).toHaveBeenCalledWith('thr_2');
    await waitFor(() => expect(screen.queryByTestId('ask-thread-row-thr_2')).toBeNull());
  });

  it('a failed delete keeps the row and reports the server error', async () => {
    api.deleteConversation.mockRejectedValue(new Error('Conversation is locked'));
    await openList();
    await swipeAction('thr_2', 'delete');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-delete-confirm-confirm')); });
    expect(api.deleteConversation).toHaveBeenCalledWith('thr_2');
    await waitFor(() => expect(screen.getByTestId('toast-error')).toHaveTextContent('Conversation is locked'));
    expect(screen.getByTestId('ask-thread-row-thr_2')).toBeTruthy();
  });

  it('deleting the open conversation from the list keeps the list, without it', async () => {
    api.deleteConversation.mockResolvedValue(undefined);
    api.enumerateConversations.mockResolvedValue({ objects: two() } as never);
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ contentText: 'open one' })], hasMore: false });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('open one')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await swipeAction('thr_1', 'delete');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-delete-confirm-confirm')); });
    expect(api.deleteConversation).toHaveBeenCalledWith('thr_1');
    // The list stays on screen without the row; New conversation then opens an empty one.
    await waitFor(() => expect(screen.queryByTestId('ask-thread-row-thr_1')).toBeNull());
    expect(screen.getByTestId('ask-list-screen')).toBeVisible();
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-new-conversation')); });
    await waitFor(() => expect(screen.getByTestId('ask-empty')).toBeTruthy());
  });

  it('the phone list is a screen of its own, not a modal over the conversation, so its sheets and dialogs present normally and the composer takes text again', async () => {
    await openList();
    type HostNode = { props: Record<string, unknown>; parent: HostNode | null; children: (HostNode | string)[] };
    /** Visible Modal hosts (they carry the Modal's props). */
    const modals = (): HostNode[] => {
      const out: HostNode[] = [];
      const walk = (n: HostNode | string) => {
        if (typeof n === 'string') return;
        if (n.props.animationType !== undefined) out.push(n);
        n.children.forEach(walk);
      };
      walk(screen.root as unknown as HostNode);
      return out;
    };
    expect(modals().some((modal) => modal.props.presentationStyle === 'pageSheet')).toBe(false);
    await longPress('thr_2');
    expect(modals().length).toBeGreaterThan(0);
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-action-delete')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-delete-confirm-cancel')); });
    expect(modals()).toHaveLength(0);
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-thread-row-thr_1')); });
    expect(screen.getByTestId('ask-input').props.editable).not.toBe(false);
  });

  it('Pin, Archive, Rename, and Summarize reach the server with the dashboard payloads and update the list', async () => {
    api.updateConversation.mockImplementation(async (id, patch) => thread({ id, title: id === 'thr_2' ? 'Deploy plan' : 'Fleet status', ...(patch as Partial<Conversation>) }));
    api.summarizeConversation.mockResolvedValue(undefined);
    await openList();

    // Pin (swipe): the pinned row moves to the top.
    await swipeAction('thr_2', 'pin');
    expect(api.updateConversation).toHaveBeenLastCalledWith('thr_2', { pinned: true });
    await waitFor(() => expect(screen.getByTestId('ask-thread-row-thr_2').props.accessibilityLabel).toContain('Pinned'));
    const rows = screen.getAllByTestId(/^ask-thread-row-/).map((r) => r.props.testID);
    expect(rows).toEqual(['ask-thread-row-thr_2', 'ask-thread-row-thr_1']);

    // Rename (row menu, inline field).
    await longPress('thr_2');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-action-rename')); });
    await fireEvent.changeText(screen.getByTestId('ask-rename-input'), 'Release plan');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-rename-save')); });
    expect(api.updateConversation).toHaveBeenLastCalledWith('thr_2', { title: 'Release plan' });
    await waitFor(() => expect(screen.getByText('Release plan')).toBeTruthy());

    // Summarize (row menu).
    await longPress('thr_1');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-action-summarize')); });
    expect(api.summarizeConversation).toHaveBeenCalledWith('thr_1');
    expect(screen.getByTestId('toast-info')).toHaveTextContent('Summarizing "Fleet status". The summary will appear in the conversation.');

    // Archive (row menu): hidden while archived conversations are not shown.
    await longPress('thr_1');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-action-archive')); });
    expect(api.updateConversation).toHaveBeenLastCalledWith('thr_1', { archived: true });
    await waitFor(() => expect(screen.queryByTestId('ask-thread-row-thr_1')).toBeNull());
  });

  it('a failed update keeps the row as it was and reports the error', async () => {
    api.updateConversation.mockRejectedValue(new Error('Forbidden'));
    await openList();
    await swipeAction('thr_2', 'archive');
    expect(api.updateConversation).toHaveBeenCalledWith('thr_2', { archived: true });
    await waitFor(() => expect(screen.getByTestId('toast-error')).toHaveTextContent('Forbidden'));
    expect(screen.getByTestId('ask-thread-row-thr_2')).toBeTruthy();
  });

  it('Show archived reloads the list from the server with archived conversations', async () => {
    await openList();
    await act(async () => { await fireEvent(screen.getByTestId('ask-show-archived'), 'valueChange', true); });
    await waitFor(() => expect(api.enumerateConversations).toHaveBeenLastCalledWith(expect.objectContaining({ includeArchived: true })));
  });
});

describe('Ask Armada slash commands', () => {
  const input = () => screen.getByTestId('ask-input');
  const ret = async () => { await act(async () => { fireEvent(input(), 'submitEditing'); }); };
  const type = async (text: string) => { await fireEvent.changeText(input(), text); };

  async function openThread() {
    (api.getConversation as unknown as jest.Mock).mockImplementation(async (id: string) => ({ conversation: thread({ id, title: id === 'thr_2' ? 'Deploy plan' : 'Fleet status' }), trackedWork: [] }));
    api.enumerateConversations.mockResolvedValue({ objects: [thread(), thread({ id: 'thr_2', title: 'Deploy plan' })] } as never);
    api.enumerateConversationMessages.mockResolvedValue({ messages: [message({ contentText: 'open one' })], hasMore: false });
    await renderAsk('/conversations/thr_1');
    await waitFor(() => expect(screen.getByText('open one')).toBeTruthy());
  }

  it('Return runs an exact command (case-insensitive) and clears the box', async () => {
    api.summarizeConversation.mockResolvedValue(undefined as never);
    await openThread();
    await type('/Summarize');
    expect(screen.getByTestId('ask-send')).toBeEnabled();
    await ret();
    expect(api.summarizeConversation).toHaveBeenCalledWith('thr_1');
    expect(api.sendConversationMessage).not.toHaveBeenCalled();
    expect(input().props.value).toBe('');
  });

  it('Send runs a command with arguments', async () => {
    api.updateConversation.mockImplementation(async (id: string, data: object) => ({ ...thread({ id }), ...data }) as Conversation);
    await openThread();
    await type('/rename Billing retry fix');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-send')); });
    expect(api.updateConversation).toHaveBeenCalledWith('thr_1', { title: 'Billing retry fix' });
    expect(input().props.value).toBe('');
  });

  it('/rename without a title fills the box so the title can be typed', async () => {
    await openThread();
    await type('/rename');
    await ret();
    expect(input().props.value).toBe('/rename ');
    expect(api.updateConversation).not.toHaveBeenCalled();
  });

  it('Return runs the first (highlighted) menu entry', async () => {
    api.runConversationAction.mockResolvedValue(proposal({ id: 'prp_h', toolName: 'evaluate_vessel_health', source: 'QuickAction', status: 'Executed' }));
    await openThread();
    await type('/he');
    expect(screen.getByTestId('ask-quick-health').props.accessibilityState).toMatchObject({ selected: true });
    expect(screen.getByTestId('ask-quick-help').props.accessibilityState).toMatchObject({ selected: false });
    await ret();
    expect(api.runConversationAction).toHaveBeenCalledWith('thr_1', 'evaluate_vessel_health', {});
  });

  it('an unknown command shows a hint and keeps the text', async () => {
    await openThread();
    await type('/foo bar');
    expect(screen.getByTestId('ask-send')).toBeDisabled();
    await ret();
    expect(screen.getByTestId('ask-composer-hint')).toHaveTextContent('Unknown command /foo. Type / to see commands');
    expect(input().props.value).toBe('/foo bar');
    expect(api.sendConversationMessage).not.toHaveBeenCalled();
    await type('/fo');
    expect(screen.queryByTestId('ask-composer-hint')).toBeNull();
  });

  it('a leading // sends a message that starts with a slash', async () => {
    await openThread();
    await type('//Users/joel/notes.md is broken');
    expect(screen.queryByTestId('ask-composer-hint')).toBeNull();
    await ret();
    await waitFor(() => expect(api.sendConversationMessage).toHaveBeenCalledWith(expect.any(String), '/Users/joel/notes.md is broken', false, expect.any(String)));
    expect(input().props.value).toBe('');
  });

  it('/help opens the menu with every command', async () => {
    await openThread();
    await type('/help');
    await ret();
    expect(input().props.value).toBe('/');
    for (const name of ['dispatch', 'status', 'new', 'help', 'summarize', 'rename', 'archive', 'captain', 'thinking']) expect(screen.getByTestId(`ask-quick-${name}`)).toBeTruthy();
  });

  it('/clear starts a new conversation with an empty box and keeps the captain', async () => {
    api.listCaptains.mockResolvedValue({ objects: [{ id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode' }, { id: 'cpt_2', name: 'Grace', runtime: 'ClaudeCode' }] } as never);
    await AsyncStorage.setItem(ASK_PREF_KEYS.captain, JSON.stringify('cpt_2'));
    await openThread();
    await type('/clear');
    await ret();
    await waitFor(() => expect(screen.getByTestId('ask-empty')).toBeTruthy());
    expect(input().props.value).toBe('');
    expect(screen.getByTestId('ask-captain-bar-name')).toHaveTextContent(/Ada/);
  });

  it('New conversation starts empty, and each conversation keeps its own draft', async () => {
    await openThread();
    await type('half-written question');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-new-conversation')); });
    await waitFor(() => expect(screen.getByTestId('ask-empty')).toBeTruthy());
    expect(input().props.value).toBe('');
    await type('a new draft');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-new-conversation')); });
    expect(input().props.value).toBe('');
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-thread-row-thr_1')); });
    await waitFor(() => expect(input().props.value).toBe('half-written question'));
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-back-to-list')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('ask-thread-row-thr_2')); });
    await waitFor(() => expect(input().props.value).toBe(''));
  });

  it('thread commands on a new conversation say why nothing happened', async () => {
    await renderAsk();
    await type('/summarize');
    await ret();
    expect(screen.getByTestId('ask-composer-hint')).toHaveTextContent('Nothing to summarize yet.');
    expect(api.summarizeConversation).not.toHaveBeenCalled();
    await type('/archive');
    await ret();
    expect(screen.getByTestId('ask-composer-hint')).toHaveTextContent('Nothing to archive yet.');
    expect(api.updateConversation).not.toHaveBeenCalled();
  });

  it('/archive archives the open conversation', async () => {
    api.updateConversation.mockImplementation(async (id: string, data: object) => ({ ...thread({ id }), ...data }) as Conversation);
    await openThread();
    await type('/archive');
    await ret();
    expect(api.updateConversation).toHaveBeenCalledWith('thr_1', { archived: true });
    await waitFor(() => expect(screen.getByTestId('ask-composer-hint')).toHaveTextContent('Conversation archived.'));
  });

  it('/thinking toggles Show thinking, and /captain switches by name or opens the picker', async () => {
    api.listCaptains.mockResolvedValue({ objects: [
      { id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode' },
      { id: 'cpt_2', name: 'Grace Hopper', runtime: 'ClaudeCode' },
      { id: 'cpt_3', name: 'Grace Kelly', runtime: 'ClaudeCode' },
    ] } as never);
    api.updateConversation.mockImplementation(async (id: string, data: object) => ({ ...thread({ id }), ...data }) as Conversation);
    await openThread();
    await waitFor(() => expect(api.listCaptains).toHaveBeenCalled());
    await type('/thinking on');
    await ret();
    expect(screen.getByTestId('ask-show-thinking').props.accessibilityState?.checked ?? screen.getByTestId('ask-show-thinking').props.value ?? screen.getByTestId('ask-show-thinking').props.on).toBe(true);
    expect(screen.getByTestId('ask-composer-hint')).toHaveTextContent('Show thinking is on.');
    await type('/captain grace');
    await ret();
    expect(screen.getByTestId('ask-captain-menu')).toBeTruthy();
    expect(screen.getByTestId('ask-composer-hint')).toHaveTextContent('Several captains match "grace". Choose one.');
    await type('/captain hopper');
    await ret();
    await waitFor(() => expect(api.updateConversation).toHaveBeenCalledWith('thr_1', { captainId: 'cpt_2' }));
    await type('/captain nobody');
    await ret();
    expect(screen.getByTestId('ask-composer-hint')).toHaveTextContent('No captain matches "nobody".');
    expect(input().props.value).toBe('/captain nobody');
  });
});

