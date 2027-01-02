import AsyncStorage from '@react-native-async-storage/async-storage';
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import { AccessibilityInfo, AppState, FlatList, Text } from 'react-native';
import * as client from 'armada-ai-client';
import type { ConversationMessage, ConversationQuestion, ConversationQuestionSet, InboxItem } from 'armada-ai-client/types/models';
import ApprovalsLayout from '../app/(app)/(approvals)/_layout';
import InboxRoute from '../app/(app)/(approvals)/inbox';
import AskLayout from '../app/(app)/(ask)/_layout';
import AskThreadRoute from '../app/(app)/(ask)/conversations/[conversationId]';
import AskIndexRoute from '../app/(app)/(ask)/executives/index';
import { newApprovalItems } from '../approvals/approvalToasts';
import { AuthProvider } from '../auth/AuthContext';
import type { QuestionCard } from '../components/ask/QuestionCard';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider, useNotifications } from '../notifications/NotificationContext';
import { parsePushData } from '../push/payload';
import { resetAskSessionForTests } from '../screens/AskScreen';
import { SocketProvider } from '../socket/SocketContext';
import { expectAccessible } from '../test/a11y';
import { expectAnnouncement } from '../test/announcements';
import { socketFactory, type FakeSocket } from '../test/fakeSocket';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
jest.mock('@dashboard/lib/askPaging', () => require('../test/askFixtures').askPagingMockFactory());

const api = client as jest.Mocked<typeof client>;

const DATABASE: ConversationQuestion = {
  question: 'Which database?', kind: 'SingleChoice', header: 'Storage', recommendation: 2,
  options: [{ label: 'SQLite' }, { label: 'PostgreSQL', detail: 'For several Admirals' }],
};
const PLATFORMS: ConversationQuestion = { question: 'Which platforms?', kind: 'MultiChoice', options: [{ label: 'Linux' }, { label: 'macOS' }, { label: 'Windows' }] };
const SHIP: ConversationQuestion = { question: 'Ship today?', kind: 'YesNo', options: [], recommendation: 1 };
const NAME: ConversationQuestion = { question: 'What is it called?', kind: 'OpenText', options: [] };

// Drafts are kept by set id while the app runs, so every test asks its own set.
let id = 'cqs_0';
let turn = 0;
function setOf(questions: ConversationQuestion[], extra: Partial<ConversationQuestionSet> = {}): ConversationQuestionSet {
  return { id, conversationId: 'ath_1', messageId: 'amg_9', employeeId: 'emp_1', state: 'Open', questions, answers: [], createdUtc: '2026-12-29T12:00:00Z', ...extra };
}
function messageOf(set: ConversationQuestionSet, extra: Partial<ConversationMessage> = {}): ConversationMessage {
  return { id: 'amg_9', conversationId: 'ath_1', sequence: 9, role: 'Assistant', kind: 'Question', contentText: 'Listed as text', questionSet: set, ...extra };
}
const text = (sequence: number): ConversationMessage => ({ id: `amg_${sequence}`, conversationId: 'ath_1', sequence, role: 'Assistant', kind: 'Text', contentText: `message ${sequence}` });
const itemOf = (set: ConversationQuestionSet): InboxItem => ({
  id: set.id, kind: 'question', tier: 'Decision', severity: 'Warning', title: 'Ada asks: Which database?', detail: '', entityType: 'conversation_question_set', entityId: set.id,
  href: '/conversations/ath_1', askedBy: 'Ada', executiveId: 'emp_1', questionSet: set,
} as unknown as InboxItem);

let sockets: FakeSocket[] = [];
function ToastProbe() {
  const { toasts } = useNotifications();
  return <>{toasts.map((toast) => <Text key={toast.id} testID="toast">{`${toast.message} -> ${toast.href}`}</Text>)}</>;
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
              <ApprovalsProvider enabled>{children}</ApprovalsProvider>
              <ToastProbe />
            </NotificationProvider>
          </SocketProvider>
        </LocaleProvider>
      </AuthProvider>
    </ThemeProvider>
  );
}

async function show(url = '/conversations/ath_1') {
  const result = renderRouter({
    _layout: () => <Providers><Slot /></Providers>,
    '(ask)/_layout': AskLayout,
    '(ask)/executives/index': AskIndexRoute,
    '(ask)/conversations/[conversationId]': AskThreadRoute,
    '(approvals)/_layout': ApprovalsLayout,
    '(approvals)/inbox': InboxRoute,
  }, { initialUrl: url });
  await result;
  await act(async () => { sockets[0]?.open(); });
  await act(async () => { await Promise.resolve(); });
  return { getPathname: () => result.getPathname(), getSearchParams: () => result.getSearchParams() };
}

function serve(messages: ConversationMessage[], openQuestions: ConversationQuestionSet | null = null, older: ConversationMessage[] = []) {
  (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: { id: 'ath_1', title: 'Release', employeeId: 'emp_1' }, trackedWork: [], pendingProposals: [], openQuestions });
  api.enumerateConversationMessages.mockImplementation(async (_id, options) => (options?.beforeSequence
    ? { messages: [...older, ...messages].filter((m) => m.sequence < options.beforeSequence!).slice(-(options.maxResults ?? 30)), hasMore: false }
    : { messages, hasMore: older.length > 0 }) as never);
}
const emit = (type: string, data: unknown) => act(async () => { sockets[0].message({ type, data }); });
const press = (testID: string) => act(async () => { await fireEvent.press(screen.getByTestId(testID)); });
const write = (question: number, value: string) => act(async () => { await fireEvent.changeText(screen.getByTestId(`question-${id}-${question}-text`), value); });
const option = (question: number, number: number) => `question-${id}-${question}-option-${number}`;
const checked = (testID: string) => screen.getByTestId(testID).props.accessibilityState.checked as boolean;
const sendDisabled = () => screen.getByTestId(`questions-send-${id}`).props.accessibilityState.disabled as boolean;
const card = () => screen.findByTestId(`questions-${id}`);
const refusal = (data: unknown, message = 'These questions were answered.') => new client.ApiError(message, 409, data);

beforeEach(async () => {
  id = `cqs_${++turn}`;
  await AsyncStorage.clear();
  jest.clearAllMocks();
  resetAskSessionForTests();
  Object.defineProperty(AppState, 'currentState', { get: () => 'active', configurable: true });
  api.getExecutiveReadiness.mockResolvedValue(undefined as never);
  api.listCaptains.mockResolvedValue({ objects: [] } as never);
  api.getConversationActions.mockResolvedValue([]);
  api.enumerateConversations.mockResolvedValue({ objects: [] } as never);
  api.markConversationRead.mockResolvedValue(undefined);
  api.getInbox.mockResolvedValue([] as never);
  api.getSnoozedInbox.mockResolvedValue([] as never);
});

describe('the question card in a conversation', () => {
  it('one choice: shows details, marks the recommendation without choosing it, and sends what is picked', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    const closed = setOf([DATABASE], { state: 'Answered', answers: [{ question: 1, choices: [2] }] });
    api.answerConversationQuestions.mockResolvedValue({ questionSet: closed, messageId: 'amg_10', turnId: 'trn_2', queuePosition: null } as never);
    await show();
    expect(await card()).toHaveTextContent(/Questions from Armada.*Waiting for an answer.*Storage.*Which database\?.*Choose one/);
    expect(screen.queryByText('Listed as text')).toBeNull();
    expect(screen.getByLabelText('Which database? Choose one').props.accessibilityRole).toBe('radiogroup');
    expect(screen.getByRole('radio', { name: 'PostgreSQL, Recommended, For several Admirals' })).toBeTruthy();
    expect([checked(option(1, 1)), checked(option(1, 2)), sendDisabled()]).toEqual([false, false, true]);
    expectAccessible(screen.root);
    await press(option(1, 1));
    await press(`question-${id}-1-clear`);
    expect(sendDisabled()).toBe(true);
    await press(option(1, 1));
    await press(option(1, 2));
    expect([checked(option(1, 1)), checked(option(1, 2))]).toEqual([false, true]);
    await press(`questions-send-${id}`);
    expect(api.answerConversationQuestions).toHaveBeenCalledWith('ath_1', id, [{ question: 1, choices: [2], text: null }]);
    expect(await screen.findByTestId(`questions-answers-${id}`)).toHaveTextContent(/PostgreSQL/);
    expect(screen.getByTestId(`questions-answers-${id}`)).not.toHaveTextContent(/SQLite/);
    expect(screen.queryByTestId(`questions-send-${id}`)).toBeNull();
    expect(screen.queryAllByRole('radio')).toHaveLength(0);
    // The answer started a turn.
    expect(screen.getByTestId('ask-waiting')).toBeTruthy();
  });

  it('dismisses, also after a dismissal that failed; what was filled in stays', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    api.dismissConversationQuestions.mockRejectedValueOnce(new client.ApiError('The database is locked.', 500, null));
    api.dismissConversationQuestions.mockResolvedValueOnce({ ...set, state: 'Dismissed' });
    await show();
    await card();
    await press(option(1, 1));
    await press(`questions-dismiss-${id}`);
    expect(screen.getByTestId(`questions-error-${id}`)).toHaveTextContent('The database is locked.');
    expectAnnouncement('The database is locked.');
    expect(checked(option(1, 1))).toBe(true);
    await press(`questions-dismiss-${id}`);
    expect(await screen.findByTestId(`questions-outcome-${id}`)).toHaveTextContent('These questions were dismissed without an answer.');
    expect(screen.getByTestId(`questions-answers-${id}`)).toHaveTextContent(/SQLite.*PostgreSQL/);
    expect(api.answerConversationQuestions).not.toHaveBeenCalled();
  });

  it('somebody else answered first (409): shows their answer and says that nothing was sent', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    serve([messageOf(setOf([DATABASE], { state: 'Answered', closedByUserId: 'usr_2', answers: [{ question: 1, choices: [2], text: 'as in production' }] }))]);
    api.answerConversationQuestions.mockRejectedValue(refusal({ code: 'QuestionClosed' }));
    await press(`questions-send-${id}`);
    expect(await screen.findByTestId(`questions-outcome-${id}`)).toHaveTextContent('Nothing was sent, because the questions were already closed. Somebody else answered these questions.');
    expect(screen.getByTestId(`questions-answers-${id}`)).toHaveTextContent(/PostgreSQL.*as in production/);
  });

  it('another conflict leaves the card open with what was filled in', async () => {
    const set = setOf([NAME]);
    serve([messageOf(set)], set);
    api.answerConversationQuestions.mockRejectedValue(refusal(null, 'The executive is retired.'));
    await show();
    await card();
    await write(1, 'Harbor');
    await press(`questions-send-${id}`);
    expect(screen.getByTestId(`questions-error-${id}`)).toHaveTextContent('The executive is retired.');
    expect(screen.getByTestId(`question-${id}-1-text`).props.value).toBe('Harbor');
    expect(sendDisabled()).toBe(false);
  });

  it('updates live: a card appears and is read out, and a message that supersedes it closes it for good', async () => {
    serve([text(1)]);
    await show();
    await screen.findByText('message 1');
    const set = setOf([NAME]);
    await emit('conversation.message', { conversationId: 'ath_1', message: messageOf(set) });
    await emit('question.asked', { conversationId: 'ath_1', questionSet: set });
    await card();
    expectAnnouncement('Armada asks: What is it called?');
    await write(1, 'half an ans');
    await emit('conversation.message', { conversationId: 'ath_1', message: text(10) });
    expect(screen.getByTestId(`question-${id}-1-text`).props.value).toBe('half an ans');
    await emit('question.closed', { conversationId: 'ath_1', questionSet: { ...set, state: 'Superseded', closedByUserId: 'usr_2' } });
    expect(screen.getByTestId(`questions-${id}`)).toHaveTextContent(/Superseded.*A message was written instead, so these questions are closed\./);
    expectAnnouncement('A message was written instead, so these questions are closed.');
    await emit('question.asked', { conversationId: 'ath_1', questionSet: set });
    expect(screen.queryByTestId(`questions-send-${id}`)).toBeNull();
  });

  it('comes back as it was: an open card with what was filled in, and a closed one read-only', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    await write(1, 'for now');
    await screen.unmount();
    await show();
    await card();
    expect(checked(option(1, 1))).toBe(true);
    expect(screen.getByTestId(`question-${id}-1-text`).props.value).toBe('for now');
    await screen.unmount();
    serve([messageOf({ ...set, state: 'Dismissed', closedByUserId: 'usr_2' })]);
    await show();
    expect(await card()).toHaveTextContent(/Dismissed/);
    expect(screen.queryByTestId(`questions-dismiss-${id}`)).toBeNull();
  });

  it('a question without its set shows as the text that lists it', async () => {
    serve([messageOf(setOf([DATABASE]), { questionSet: null })]);
    await show();
    expect(await screen.findByText('Listed as text')).toBeTruthy();
  });

  it('typing in the card stops the transcript from jumping to its end', async () => {
    const set = setOf([NAME]);
    serve([messageOf(set)], set);
    await show();
    await card();
    const scroll = jest.spyOn(FlatList.prototype, 'scrollToOffset').mockImplementation(() => undefined);
    const transcript = screen.getByTestId('ask-transcript');
    await act(async () => { await fireEvent(transcript, 'contentSizeChange', 300, 900); });
    expect(scroll).toHaveBeenCalled();
    await act(async () => { await fireEvent(screen.getByTestId(`question-${id}-1-text`), 'focus', {}); });
    scroll.mockClear();
    await act(async () => { await fireEvent(transcript, 'contentSizeChange', 300, 1200); });
    expect(scroll).not.toHaveBeenCalledWith(expect.objectContaining({ offset: 1200 }));
    scroll.mockRestore();
  });

  it('sending the answer brings the transcript back to its end, and it follows the reply', async () => {
    const set = setOf([NAME]);
    serve([messageOf(set)], set);
    const closed = setOf([NAME], { state: 'Answered', answers: [{ question: 1, choices: [], text: 'Harbor' }] });
    api.answerConversationQuestions.mockResolvedValue({ questionSet: closed, messageId: 'amg_10', turnId: 'trn_2', queuePosition: null } as never);
    await show();
    await card();
    const scroll = jest.spyOn(FlatList.prototype, 'scrollToOffset').mockImplementation(() => undefined);
    const transcript = screen.getByTestId('ask-transcript');
    await act(async () => { await fireEvent(screen.getByTestId(`question-${id}-1-text`), 'focus', {}); });
    await write(1, 'Harbor');
    await act(async () => { await fireEvent(transcript, 'contentSizeChange', 300, 1200); });
    expect(scroll).not.toHaveBeenCalledWith(expect.objectContaining({ offset: 1200 }));
    await press(`questions-send-${id}`);
    await screen.findByTestId(`questions-outcome-${id}`);
    scroll.mockClear();
    await act(async () => { await fireEvent(transcript, 'contentSizeChange', 300, 1500); });
    expect(scroll).toHaveBeenCalledWith(expect.objectContaining({ offset: 1500 }));
    scroll.mockRestore();
  });

  const closings: [string, () => Promise<void>][] = [
    ['a dismissal', async () => {
      api.dismissConversationQuestions.mockResolvedValue(setOf([NAME], { state: 'Dismissed' }) as never);
      await press(`questions-dismiss-${id}`);
    }],
    ['a dismissal that came too late (409)', async () => {
      serve([messageOf(setOf([NAME], { state: 'Answered', closedByUserId: 'usr_2', answers: [{ question: 1, choices: [], text: 'Quay' }] }))]);
      api.dismissConversationQuestions.mockRejectedValue(refusal({ code: 'QuestionClosed' }));
      await press(`questions-dismiss-${id}`);
    }],
    ['an answer that came too late (409)', async () => {
      serve([messageOf(setOf([NAME], { state: 'Answered', closedByUserId: 'usr_2', answers: [{ question: 1, choices: [], text: 'Quay' }] }))]);
      api.answerConversationQuestions.mockRejectedValue(refusal({ code: 'QuestionClosed' }));
      await press(`questions-send-${id}`);
    }],
    ['somebody else closing them meanwhile', async () => {
      const closed = setOf([NAME], { state: 'Superseded' });
      serve([messageOf(closed)]);
      await emit('question.closed', { conversationId: 'ath_1', questionSet: closed });
    }],
  ];
  for (const [what, close] of closings) {
    for (const scrolledUp of [false, true]) {
      it(`after ${what}, the transcript ${scrolledUp ? 'stays where the reader scrolled to' : 'follows its end again'}`, async () => {
        const set = setOf([NAME]);
        serve([messageOf(set)], set);
        await show();
        await card();
        const scroll = jest.spyOn(FlatList.prototype, 'scrollToOffset').mockImplementation(() => undefined);
        const transcript = screen.getByTestId('ask-transcript');
        await act(async () => { await fireEvent(transcript, 'contentSizeChange', 300, 900); });
        await act(async () => { await fireEvent(screen.getByTestId(`question-${id}-1-text`), 'focus', {}); });
        await write(1, 'Harbor');
        if (scrolledUp) {
          const at = { nativeEvent: { contentOffset: { x: 0, y: 100 }, contentSize: { width: 300, height: 900 }, layoutMeasurement: { width: 300, height: 300 } } };
          await act(async () => { await fireEvent(transcript, 'scrollBeginDrag', at); });
          await act(async () => { await fireEvent(transcript, 'scrollEndDrag', at); });
        }
        scroll.mockClear();
        await act(async () => { await fireEvent(transcript, 'contentSizeChange', 300, 1200); });
        expect(scroll).not.toHaveBeenCalledWith(expect.objectContaining({ offset: 1200 }));
        await close();
        await screen.findByTestId(`questions-outcome-${id}`);
        scroll.mockClear();
        await act(async () => { await fireEvent(transcript, 'contentSizeChange', 300, 1500); });
        if (scrolledUp) expect(scroll).not.toHaveBeenCalled();
        else expect(scroll).toHaveBeenCalledWith(expect.objectContaining({ offset: 1500 }));
        scroll.mockRestore();
      });
    }
  }
});

const next = () => press(`questions-next-${id}`);
const back = () => press(`questions-back-${id}`);
const nextDisabled = () => screen.getByTestId(`questions-next-${id}`).props.accessibilityState.disabled as boolean;
const position = () => screen.queryByTestId(`questions-position-${id}`)?.props.children as string | undefined;
/** The numbers of the questions that are on the screen. */
const shown = (total: number) => Array.from({ length: total }, (_, index) => index + 1).filter((number) => screen.queryByTestId(`question-${id}-${number}`));
const ALL = [DATABASE, PLATFORMS, SHIP, NAME];

/** An open set of four in its conversation, with questions 1 and 2 answered and question 3 shown. */
async function atQuestion3(): Promise<ConversationQuestionSet> {
  const set = setOf(ALL);
  serve([messageOf(set)], set);
  await show();
  await card();
  await press(option(1, 1));
  await next();
  await press(option(2, 3));
  await write(2, 'Windows first');
  await next();
  expect(shown(4)).toEqual([3]);
  return set;
}

/** The card as a restarted app has it: its module, and what it kept in memory, loaded again. */
function cardAfterRestart(): typeof QuestionCard {
  const shared = ['react', 'react-native', '../i18n/LocaleContext', '../theme/ThemeContext'];
  let fresh: typeof QuestionCard | undefined;
  const loaded = shared.map((name) => jest.requireActual(name) as unknown);
  jest.isolateModules(() => {
    shared.forEach((name, index) => jest.doMock(name, () => loaded[index]));
    fresh = (require('../components/ask/QuestionCard') as { QuestionCard: typeof QuestionCard }).QuestionCard;
  });
  shared.forEach((name) => jest.dontMock(name));
  return fresh!;
}

describe('one question at a time', () => {
  it('Q1: one question is shown without a position, and one answer sends it', async () => {
    const set = setOf([NAME]);
    serve([messageOf(set)], set);
    api.answerConversationQuestions.mockResolvedValue({ questionSet: { ...set, state: 'Answered' }, messageId: 'amg_10', turnId: null, queuePosition: 1 } as never);
    await show();
    expect(await card()).not.toHaveTextContent(/Question 1 of 1/);
    expect([position(), screen.queryByTestId(`questions-next-${id}`), screen.queryByTestId(`questions-back-${id}`)]).toEqual([undefined, null, null]);
    expect(screen.getByLabelText('What is it called?')).toBeTruthy();
    expect(sendDisabled()).toBe(true);
    await write(1, ' Harbor ');
    await press(`questions-send-${id}`);
    expect(api.answerConversationQuestions.mock.calls).toEqual([['ath_1', id, [{ question: 1, choices: [], text: 'Harbor' }]]]);
  });

  it('Q2: four questions of every kind, one at a time; Next waits for an answer, and one request sends all four', async () => {
    const set = setOf(ALL);
    serve([messageOf(set)], set);
    api.answerConversationQuestions.mockResolvedValue({ questionSet: { ...set, state: 'Answered' }, messageId: 'amg_10', turnId: null, queuePosition: 1 } as never);
    await show();
    await card();
    const step = () => [shown(4), position(), !!screen.queryByTestId(`questions-back-${id}`), !!screen.queryByTestId(`questions-next-${id}`), !!screen.queryByTestId(`questions-send-${id}`), !!screen.queryByTestId(`questions-dismiss-${id}`)];
    expect(step()).toEqual([[1], 'Question 1 of 4', false, true, false, true]);
    expect(nextDisabled()).toBe(true);
    await next();
    expect(shown(4)).toEqual([1]);
    await write(1, ' \n ');
    expect(nextDisabled()).toBe(true);
    await write(1, '  Whatever you run already ');
    await next();

    expect(step()).toEqual([[2], 'Question 2 of 4', true, true, false, true]);
    expect(nextDisabled()).toBe(true);
    expect(screen.getByTestId(option(2, 1)).props.accessibilityRole).toBe('checkbox');
    await press(option(2, 3));
    await press(option(2, 1));
    await press(option(2, 2));
    await press(option(2, 2));
    expectAccessible(screen.root);
    await next();

    expect(step()).toEqual([[3], 'Question 3 of 4', true, true, false, true]);
    expect(nextDisabled()).toBe(true);
    expect(screen.getByTestId(option(3, 2))).toHaveTextContent(/No$/);
    await press(option(3, 2));
    await next();

    expect(step()).toEqual([[4], 'Question 4 of 4', true, false, true, true]);
    expect(sendDisabled()).toBe(true);
    expect(screen.getByLabelText('What is it called? Your answer')).toBeTruthy();
    await write(4, 'Harbor');
    expect(api.answerConversationQuestions).not.toHaveBeenCalled();
    await press(`questions-send-${id}`);
    expect(api.answerConversationQuestions.mock.calls).toEqual([['ath_1', id, [
      { question: 1, choices: [], text: 'Whatever you run already' }, { question: 2, choices: [1, 3], text: null }, { question: 3, choices: [2], text: null }, { question: 4, choices: [], text: 'Harbor' },
    ]]]);
  });

  it('Q3: Back from question 3 to change answer 2 keeps every other answer, and the changed one is sent', async () => {
    const set = await atQuestion3();
    api.answerConversationQuestions.mockResolvedValue({ questionSet: { ...set, state: 'Answered' }, messageId: 'amg_10', turnId: null, queuePosition: 1 } as never);
    await press(option(3, 1));
    await back();
    expect([shown(4), checked(option(2, 3)), screen.getByTestId(`question-${id}-2-text`).props.value]).toEqual([[2], true, 'Windows first']);
    await back();
    expect([shown(4), checked(option(1, 1))]).toEqual([[1], true]);
    await next();
    await press(option(2, 3));
    await press(option(2, 2));
    await write(2, '');
    await next();
    expect(checked(option(3, 1))).toBe(true);
    await next();
    await write(4, 'Harbor');
    await press(`questions-send-${id}`);
    expect(api.answerConversationQuestions.mock.calls).toEqual([['ath_1', id, [
      { question: 1, choices: [1], text: null }, { question: 2, choices: [2], text: null }, { question: 3, choices: [1], text: null }, { question: 4, choices: [], text: 'Harbor' },
    ]]]);
  });

  it('Q4: Dismiss on question 2 dismisses the set, and no answer is sent and no turn starts', async () => {
    const set = setOf(ALL);
    serve([messageOf(set)], set);
    api.dismissConversationQuestions.mockResolvedValue({ ...set, state: 'Dismissed' });
    await show();
    await card();
    await press(option(1, 1));
    await next();
    expect(shown(4)).toEqual([2]);
    await press(`questions-dismiss-${id}`);
    expect(await screen.findByTestId(`questions-outcome-${id}`)).toHaveTextContent('These questions were dismissed without an answer.');
    expect(api.dismissConversationQuestions.mock.calls).toEqual([['ath_1', id]]);
    expect(api.answerConversationQuestions).not.toHaveBeenCalled();
    expect(screen.queryByTestId('ask-waiting')).toBeNull();
    // A closed set is a record: all its questions show.
    expect(screen.getByTestId(`questions-answers-${id}`)).toHaveTextContent(/Which database\?.*Which platforms\?.*Ship today\?.*What is it called\?/);
  });

  it('Q5: answered elsewhere on question 2: the card says so and shows that answer, and nothing is sent', async () => {
    const set = setOf([DATABASE, NAME, SHIP]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    await next();
    await write(2, 'Harbor');
    const closed = setOf([DATABASE, NAME, SHIP], { state: 'Answered', closedByUserId: 'usr_2', answers: [{ question: 1, choices: [2] }, { question: 2, choices: [], text: 'Quay' }, { question: 3, choices: [1] }] });
    serve([messageOf(closed)]);
    await emit('question.closed', { conversationId: 'ath_1', questionSet: closed });
    expect(await screen.findByTestId(`questions-outcome-${id}`)).toHaveTextContent('Somebody else answered these questions.');
    expect(screen.getByTestId(`questions-answers-${id}`)).toHaveTextContent(/PostgreSQL.*Quay.*Yes/);
    expect(screen.getByTestId(`questions-answers-${id}`)).not.toHaveTextContent(/SQLite|Harbor/);
    expect([screen.queryByTestId(`questions-next-${id}`), screen.queryByTestId(`questions-back-${id}`), position()]).toEqual([null, null, undefined]);
    expect(api.answerConversationQuestions).not.toHaveBeenCalled();
    expect(api.dismissConversationQuestions).not.toHaveBeenCalled();
  });

  it('Q6: leaving the screen on question 3 keeps the question and the answers; a restart of the app starts at question 1', async () => {
    const set = await atQuestion3();
    await screen.unmount();
    await show();
    await card();
    expect([shown(4), position()]).toEqual([[3], 'Question 3 of 4']);
    await back();
    expect([checked(option(2, 3)), screen.getByTestId(`question-${id}-2-text`).props.value]).toEqual([true, 'Windows first']);
    await back();
    expect(checked(option(1, 1))).toBe(true);
    await screen.unmount();

    const Restarted = cardAfterRestart();
    await render(<ThemeProvider><LocaleProvider serverUrl={null}><Restarted message={messageOf(set)} set={set} /></LocaleProvider></ThemeProvider>);
    await card();
    expect([shown(4), position(), checked(option(1, 1)), nextDisabled()]).toEqual([[1], 'Question 1 of 4', false, true]);
    expect(api.answerConversationQuestions).not.toHaveBeenCalled();
    expect(api.dismissConversationQuestions).not.toHaveBeenCalled();
  });

  it('the screen reader goes on at each new question and hears its position, but is left alone when the card comes back', async () => {
    const info = AccessibilityInfo as jest.Mocked<typeof AccessibilityInfo>;
    const focused = () => info.sendAccessibilityEvent.mock.calls.filter(([, type]) => type === 'focus')
      .map(([element]) => (element as unknown as { props: { accessibilityLabel?: string } }).props.accessibilityLabel);
    info.isScreenReaderEnabled.mockResolvedValue(true);
    try {
      const set = setOf([NAME, DATABASE]);
      serve([messageOf(set)], set);
      await show();
      await card();
      expect(focused()).toEqual([]);
      await write(1, 'Harbor');
      await next();
      expect(focused()).toEqual(['Question 2 of 2, Storage, Which database?']);
      await back();
      expect(focused()).toEqual(['Question 2 of 2, Storage, Which database?', 'Question 1 of 2, What is it called?']);
      await next();
      info.sendAccessibilityEvent.mockClear();
      await screen.unmount();
      await show();
      await card();
      expect(shown(2)).toEqual([2]);
      expect(focused()).toEqual([]);
    } finally {
      info.isScreenReaderEnabled.mockResolvedValue(false);
    }
  });

  it('the transcript keeps the card in view through Next and Back, and lets go of it when its height has settled', async () => {
    const nativeMethods = jest.requireActual('@react-native/jest-preset/jest/MockNativeMethods').default as { measureInWindow: jest.Mock };
    const scroll = jest.spyOn(FlatList.prototype, 'scrollToOffset').mockImplementation(() => undefined);
    // The pane is 100 to 700. The card is where `at` says.
    let at = { y: 300, height: 300 };
    nativeMethods.measureInWindow.mockImplementation(function measure(this: { props: { testID?: string } }, callback: (x: number, y: number, w: number, h: number) => void) {
      if (this.props.testID === `questions-${id}`) callback(0, at.y, 400, at.height);
      else callback(0, 100, 400, 600);
    });
    try {
      const set = setOf([NAME, DATABASE]);
      serve([messageOf(set)], set);
      await show();
      const shownCard = await card();
      const transcript = screen.getByTestId('ask-transcript');
      const height = (value: number) => act(async () => { await fireEvent(shownCard, 'layout', { nativeEvent: { layout: { x: 0, y: 0, width: 400, height: value } } }); });
      await act(async () => { await fireEvent.scroll(transcript, { nativeEvent: { contentOffset: { x: 0, y: 1000 }, contentSize: { width: 400, height: 5000 }, layoutMeasurement: { width: 400, height: 600 } } }); });
      await write(1, 'Harbor');

      // Question 2 is taller: its end comes into view.
      scroll.mockClear();
      at = { y: 300, height: 500 };
      await next();
      expect(scroll).toHaveBeenLastCalledWith({ offset: 1112, animated: false });
      // Measured again once the new height is laid out.
      at = { y: 300, height: 520 };
      await height(520);
      expect(scroll).toHaveBeenLastCalledWith({ offset: 1132, animated: false });
      // From then on the reader scrolls freely: nothing pulls them back to the card.
      scroll.mockClear();
      await height(530);
      await act(async () => { await fireEvent(transcript, 'contentSizeChange', 400, 5200); });
      expect(scroll).not.toHaveBeenCalled();

      // Question 1 is shorter and its start is above the top: it comes down.
      at = { y: 40, height: 200 };
      await back();
      expect(scroll).toHaveBeenLastCalledWith({ offset: 928, animated: false });
    } finally {
      nativeMethods.measureInWindow.mockReset();
      scroll.mockRestore();
    }
  });

  // React Native sends no layout event for a card whose height stays the same.
  it('the transcript lets go of the card after Next and Back between questions of the same height', async () => {
    const nativeMethods = jest.requireActual('@react-native/jest-preset/jest/MockNativeMethods').default as { measureInWindow: jest.Mock };
    const scroll = jest.spyOn(FlatList.prototype, 'scrollToOffset').mockImplementation(() => undefined);
    // The pane is 100 to 700. The card is where `at` says.
    let at = { y: 300, height: 500 };
    nativeMethods.measureInWindow.mockImplementation(function measure(this: { props: { testID?: string } }, callback: (x: number, y: number, w: number, h: number) => void) {
      if (this.props.testID === `questions-${id}`) callback(0, at.y, 400, at.height);
      else callback(0, 100, 400, 600);
    });
    try {
      const set = setOf([NAME, { ...NAME, question: 'Who owns it?' }]);
      serve([messageOf(set)], set);
      await show();
      const shownCard = await card();
      const transcript = screen.getByTestId('ask-transcript');
      const scrollTo = (y: number) => act(async () => { await fireEvent.scroll(transcript, { nativeEvent: { contentOffset: { x: 0, y }, contentSize: { width: 400, height: 5000 }, layoutMeasurement: { width: 400, height: 600 } } }); });
      await scrollTo(3000);
      await write(1, 'Harbor');

      for (const [step, grown] of [[next, 5200], [back, 5400]] as const) {
        // The step itself brings the card into view.
        at = { y: 300, height: 500 };
        scroll.mockClear();
        await step();
        expect(scroll).toHaveBeenLastCalledWith({ offset: expect.any(Number), animated: false });

        // The reader scrolls up, which moves the card below the pane, and older messages load.
        await scrollTo(1000);
        at = { y: 2300, height: 500 };
        scroll.mockClear();
        await act(async () => { await fireEvent(transcript, 'contentSizeChange', 400, grown); });
        expect(scroll).not.toHaveBeenCalled();

        // Much later the card gets another height for another reason, such as a turn of the phone.
        jest.setSystemTime(Date.now() + 60_000); // renderRouter uses fake timers
        await act(async () => { await fireEvent(shownCard, 'layout', { nativeEvent: { layout: { x: 0, y: 0, width: 800, height: grown / 10 } } }); });
        expect(scroll).not.toHaveBeenCalled();
        await scrollTo(3000);
      }
    } finally {
      nativeMethods.measureInWindow.mockReset();
      scroll.mockRestore();
    }
  });

  it('a person who types straight after Next keeps the text field in view, also when the height of the card settles then', async () => {
    const nativeMethods = jest.requireActual('@react-native/jest-preset/jest/MockNativeMethods').default as { measureInWindow: jest.Mock };
    const scroll = jest.spyOn(FlatList.prototype, 'scrollToOffset').mockImplementation(() => undefined);
    // The pane is 100 to 700. The card starts above it, and the text field ends below it.
    nativeMethods.measureInWindow.mockImplementation(function measure(this: { props: { testID?: string } }, callback: (x: number, y: number, w: number, h: number) => void) {
      if (this.props.testID === `questions-${id}`) callback(0, 40, 400, 900);
      else if (this.props.testID === `question-${id}-2-text`) callback(0, 680, 400, 60);
      else callback(0, 100, 400, 600);
    });
    try {
      const set = setOf([NAME, DATABASE]);
      serve([messageOf(set)], set);
      await show();
      const shownCard = await card();
      const transcript = screen.getByTestId('ask-transcript');
      await act(async () => { await fireEvent.scroll(transcript, { nativeEvent: { contentOffset: { x: 0, y: 1000 }, contentSize: { width: 400, height: 5000 }, layoutMeasurement: { width: 400, height: 600 } } }); });
      await write(1, 'Harbor');
      await next();
      const toCard = { offset: 928, animated: false };
      const toField = { offset: 1052, animated: false };
      expect(scroll).toHaveBeenLastCalledWith(toCard);

      await act(async () => { await fireEvent(screen.getByTestId(`question-${id}-2-text`), 'focus'); });
      expect(scroll).toHaveBeenLastCalledWith(toField);
      scroll.mockClear();
      await act(async () => { await fireEvent(shownCard, 'layout', { nativeEvent: { layout: { x: 0, y: 0, width: 400, height: 900 } } }); });
      expect(scroll).not.toHaveBeenCalled();
      // The list still holds the text field: it comes back into view when the content grows.
      await act(async () => { await fireEvent(transcript, 'contentSizeChange', 400, 5200); });
      expect(scroll).toHaveBeenLastCalledWith(toField);
    } finally {
      nativeMethods.measureInWindow.mockReset();
      scroll.mockRestore();
    }
  });
});

describe('the way to the card', () => {
  it('the Needs You item opens the conversation at the card, reading back to it when it is not on the first page', async () => {
    const set = setOf([DATABASE]);
    serve([text(20), text(21)], set, [messageOf(set)]);
    api.getInbox.mockResolvedValue([itemOf(set)] as never);
    const jump = jest.spyOn(FlatList.prototype, 'scrollToIndex').mockImplementation(() => undefined);
    const app = await show('/inbox');
    const row = await screen.findByTestId(`approval-question-${id}`);
    expect(row).toHaveTextContent(/Ada asks: Which database\?/);
    expect(within(row).queryByText('Approve')).toBeNull();
    await press(`question-open-${id}`);
    await waitFor(() => expect(app.getPathname()).toBe('/conversations/ath_1'));
    expect(app.getSearchParams()).toMatchObject({ question: id });
    await card();
    await waitFor(() => expect(jump).toHaveBeenCalledWith(expect.objectContaining({ index: 0, viewPosition: 0 })));
    const jumps = jump.mock.calls.length;
    await emit('conversation.message', { conversationId: 'ath_1', message: text(22) });
    expect(jump).toHaveBeenCalledTimes(jumps);
    jump.mockRestore();
  });

  it('a notification opens the conversation at the card and has no Approve or Deny', () => {
    const push = parsePushData({ url: '/conversations/ath_1', kind: 'question', entityId: 'cqs_abc', conversationId: 'ath_1', category: 'Proposal', deviceId: 'pdv_d1' });
    expect(push).toMatchObject({ kind: 'question', path: '/conversations/ath_1?question=cqs_abc', entityId: 'cqs_abc' });
    expect(parsePushData({ url: '/conversations/ath_1', kind: 'question', entityId: '../x', category: 'Proposal' })?.path).toBe('/conversations/ath_1');
    expect(parsePushData({ url: 'https://evil.example/x', kind: 'question', entityId: 'cqs_abc', category: 'Proposal' })?.path).toBeNull();
  });

  it('a new question raises a toast that leads to the card, but not over its own conversation', async () => {
    const item = itemOf(setOf([DATABASE]));
    expect(newApprovalItems(new Set(), [item], 'ath_1')).toEqual([]);
    expect(newApprovalItems(new Set(), [item], 'ath_2')).toEqual([item]);
    await show('/inbox');
    await screen.findByText('You are all caught up.');
    api.getInbox.mockResolvedValue([item] as never);
    await emit('question.asked', { conversationId: 'ath_1', questionSet: item.questionSet });
    expect(await screen.findByTestId('toast')).toHaveTextContent(`Ada asks: Which database? -> /conversations/ath_1?question=${id}`);
  });
});
