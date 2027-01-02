import { act, fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { ConversationMessage, ConversationQuestion, ConversationQuestionSet } from 'armada-ai-client/types/models';
import AskLayout from '../app/(app)/(ask)/_layout';
import AskThreadRoute from '../app/(app)/(ask)/conversations/[conversationId]';
import AskIndexRoute from '../app/(app)/(ask)/executives/index';
import { QuestionCard } from '../components/ask/QuestionCard';
import { LocaleProvider } from '../i18n/LocaleContext';
import { resetAskSessionForTests } from '../screens/AskScreen';
import { PREF_KEYS, writePref } from '../storage/prefs';
import { expectAccessible } from '../test/a11y';
import { emit, renderW4Routes, resetW4, type W4Harness } from '../test/w4';
import { ThemeProvider } from '../theme/ThemeContext';

/*
 * The question card when things go wrong: a lost response, a refusal that cannot be explained, a slow request, events
 * missed while the phone was away, and links to questions that are gone. The person is signed in as usr_1.
 */

jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
jest.mock('@dashboard/lib/askPaging', () => require('../test/askFixtures').askPagingMockFactory());

const api = client as jest.Mocked<typeof client>;

const DATABASE: ConversationQuestion = { question: 'Which database?', kind: 'SingleChoice', recommendation: 2, options: [{ label: 'SQLite' }, { label: 'PostgreSQL', detail: 'For several Admirals' }] };
const PLATFORMS: ConversationQuestion = { question: 'Which platforms?', kind: 'MultiChoice', options: [{ label: 'Linux' }, { label: 'macOS' }, { label: 'Windows' }] };
const SHIP: ConversationQuestion = { question: 'Ship today?', kind: 'YesNo', options: [], recommendation: 1 };
const NAME: ConversationQuestion = { question: 'What is it called?', kind: 'OpenText', options: [] };

// Drafts are kept by set id while the app runs, so every test asks its own set.
let id = 'cqf_0';
let turn = 0;
const setOf = (questions: ConversationQuestion[], extra: Partial<ConversationQuestionSet> = {}): ConversationQuestionSet =>
  ({ id, conversationId: 'ath_1', messageId: 'amg_9', employeeId: 'emp_1', state: 'Open', questions, answers: [], createdUtc: '2026-12-29T12:00:00Z', ...extra });
const messageOf = (set: ConversationQuestionSet): ConversationMessage =>
  ({ id: 'amg_9', conversationId: 'ath_1', sequence: 9, role: 'Assistant', kind: 'Question', contentText: 'Listed as text', questionSet: set });
const text = (sequence: number): ConversationMessage => ({ id: `amg_${sequence}`, conversationId: 'ath_1', sequence, role: 'Assistant', kind: 'Text', contentText: `message ${sequence}` });
const closedError = () => new client.ApiError('These questions were answered.', 409, { code: 'QuestionClosed' });

function serve(messages: ConversationMessage[], openQuestions: ConversationQuestionSet | null = null, hasMore = false) {
  (api.getConversation as unknown as jest.Mock).mockResolvedValue({ conversation: { id: 'ath_1', title: 'Release', employeeId: 'emp_1', userId: 'usr_1' }, trackedWork: [], pendingProposals: [], openQuestions });
  api.enumerateConversationMessages.mockImplementation(async (_id, options) => (options?.beforeSequence
    ? { messages: messages.filter((m) => m.sequence < options.beforeSequence!).slice(-(options.maxResults ?? 30)), hasMore: false }
    : { messages, hasMore }) as never);
}
const show = (url = '/conversations/ath_1'): Promise<W4Harness> => renderW4Routes({
  '(ask)/_layout': AskLayout as never, '(ask)/executives/index': AskIndexRoute, '(ask)/conversations/[conversationId]': AskThreadRoute,
}, url);
const press = (testID: string) => act(async () => { await fireEvent.press(screen.getByTestId(testID)); });
const write = (question: number, value: string) => act(async () => { await fireEvent.changeText(screen.getByTestId(`question-${id}-${question}-text`), value); });
const option = (question: number, number: number) => `question-${id}-${question}-option-${number}`;
const stateOf = (testID: string) => screen.getByTestId(testID).props.accessibilityState as { checked?: boolean; disabled?: boolean };
const card = () => screen.findByTestId(`questions-${id}`);
const outcome = () => screen.findByTestId(`questions-outcome-${id}`);
const settle = () => act(async () => { await new Promise((resolve) => setTimeout(resolve, 20)); });

beforeEach(async () => {
  id = `cqf_${++turn}`;
  await resetW4();
  jest.clearAllMocks();
  resetAskSessionForTests();
  api.answerConversationQuestions.mockReset();
  api.dismissConversationQuestions.mockReset();
  api.getExecutiveReadiness.mockResolvedValue(undefined as never);
  api.listCaptains.mockResolvedValue({ objects: [] } as never);
  api.getConversationActions.mockResolvedValue([]);
  api.enumerateConversations.mockResolvedValue({ objects: [] } as never);
});

describe('a question card when a request goes wrong', () => {
  it('the own answer arrived although its response was lost: says so without "Nothing was sent"', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    serve([messageOf({ ...set, state: 'Answered', closedByUserId: 'usr_1', answers: [{ question: 1, choices: [1] }] })]);
    api.answerConversationQuestions.mockRejectedValue(closedError());
    await press(`questions-send-${id}`);
    expect(await outcome()).toHaveTextContent('You answered these questions.', { exact: true });
  });

  it('closed, but what became of it cannot be read: the reason shows, the input stays, and Send works again', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    await write(1, 'for now');
    api.enumerateConversationMessages.mockRejectedValue(new Error('offline'));
    api.answerConversationQuestions.mockRejectedValueOnce(closedError());
    await press(`questions-send-${id}`);
    const error = await screen.findByTestId(`questions-error-${id}`);
    expect(error.props.accessibilityRole).toBe('alert');
    expect([stateOf(option(1, 1)).checked, screen.getByTestId(`question-${id}-1-text`).props.value]).toEqual([true, 'for now']);
    api.answerConversationQuestions.mockResolvedValueOnce({ questionSet: { ...set, state: 'Answered', closedByUserId: 'usr_1', answers: [{ question: 1, choices: [1], text: 'for now' }] }, messageId: 'amg_10', turnId: 'trn_2', queuePosition: null } as never);
    await press(`questions-send-${id}`);
    await outcome();
    // A choice and words together, and the second try sends what the first one did.
    const body = ['ath_1', id, [{ question: 1, choices: [1], text: 'for now' }]];
    expect(api.answerConversationQuestions.mock.calls).toEqual([body, body]);
    expect(screen.queryByTestId(`questions-error-${id}`)).toBeNull();
  });

  it('a request that fails on the last question: the question, its reason and every answer stay, and Send works again', async () => {
    const set = setOf([DATABASE, PLATFORMS, NAME]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    await press(`questions-next-${id}`);
    await press(option(2, 3));
    await press(`questions-next-${id}`);
    await write(3, 'Harbor');
    api.answerConversationQuestions.mockRejectedValueOnce(new client.ApiError('The database is locked.', 500, null));
    await press(`questions-send-${id}`);
    expect(await screen.findByTestId(`questions-error-${id}`)).toHaveTextContent('The database is locked.');
    expect(screen.getByTestId(`questions-position-${id}`)).toHaveTextContent('Question 3 of 3');
    expect(screen.getByTestId(`question-${id}-3-text`).props.value).toBe('Harbor');
    expect(['send', 'back', 'dismiss'].map((name) => stateOf(`questions-${name}-${id}`).disabled)).toEqual([false, false, false]);
    // The reason belongs to that try: it does not follow the person to another question.
    await press(`questions-back-${id}`);
    expect(screen.queryByTestId(`questions-error-${id}`)).toBeNull();
    expect(stateOf(option(2, 3)).checked).toBe(true);
    await press(`questions-next-${id}`);
    api.answerConversationQuestions.mockResolvedValueOnce({ questionSet: { ...set, state: 'Answered', closedByUserId: 'usr_1' }, messageId: 'amg_10', turnId: 'trn_2', queuePosition: null } as never);
    await press(`questions-send-${id}`);
    await outcome();
    const body = ['ath_1', id, [{ question: 1, choices: [1], text: null }, { question: 2, choices: [3], text: null }, { question: 3, choices: [], text: 'Harbor' }]];
    expect(api.answerConversationQuestions.mock.calls).toEqual([body, body]);
  });

  it('while the answer is on its way, Back cannot be used either', async () => {
    const set = setOf([SHIP, NAME]);
    serve([messageOf(set)], set);
    api.answerConversationQuestions.mockReturnValue(new Promise(() => undefined));
    await show();
    await card();
    await press(option(1, 1));
    await press(`questions-next-${id}`);
    await write(2, 'Harbor');
    await press(`questions-send-${id}`);
    expect(stateOf(`questions-back-${id}`).disabled).toBe(true);
    await press(`questions-back-${id}`);
    expect(screen.getByTestId(`question-${id}-2`)).toBeTruthy();
  });

  it('a dismissal that fails on question 2: that question and every answer stay, the reason goes with the next step, and Dismiss works again', async () => {
    const set = setOf([DATABASE, PLATFORMS, NAME]);
    serve([messageOf(set)], set);
    api.dismissConversationQuestions.mockRejectedValueOnce(new client.ApiError('The database is locked.', 500, null));
    api.dismissConversationQuestions.mockResolvedValueOnce({ ...set, state: 'Dismissed', closedByUserId: 'usr_1' });
    await show();
    await card();
    await press(option(1, 1));
    await press(`questions-next-${id}`);
    await press(option(2, 3));
    await press(`questions-dismiss-${id}`);
    expect(await screen.findByTestId(`questions-error-${id}`)).toHaveTextContent('The database is locked.');
    expect(screen.getByTestId(`questions-position-${id}`)).toHaveTextContent('Question 2 of 3');
    expect(stateOf(option(2, 3)).checked).toBe(true);
    await press(`questions-next-${id}`);
    expect(screen.queryByTestId(`questions-error-${id}`)).toBeNull();
    expect(screen.getByTestId(`questions-position-${id}`)).toHaveTextContent('Question 3 of 3');
    await press(`questions-dismiss-${id}`);
    expect(await outcome()).toHaveTextContent('These questions were dismissed without an answer.', { exact: true });
    expect(api.dismissConversationQuestions.mock.calls).toEqual([['ath_1', id], ['ath_1', id]]);
    expect(api.answerConversationQuestions).not.toHaveBeenCalled();
  });

  it.each([
    ['Dismiss on question 2', 'dismiss'],
    ['Send on the last question', 'send'],
  ])('Q5 without the event: %s after somebody else answered says that nothing was sent and shows their answers', async (_name, action) => {
    const set = setOf([DATABASE, NAME]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    await press(`questions-next-${id}`);
    await write(2, 'Harbor');
    serve([messageOf({ ...set, state: 'Answered', closedByUserId: 'usr_2', answers: [{ question: 1, choices: [2] }, { question: 2, choices: [], text: 'Quay' }] })]);
    api.answerConversationQuestions.mockRejectedValue(closedError());
    api.dismissConversationQuestions.mockRejectedValue(closedError());
    await press(`questions-${action}-${id}`);
    expect(await outcome()).toHaveTextContent('Nothing was sent, because the questions were already closed. Somebody else answered these questions.', { exact: true });
    expect(screen.getByTestId(`questions-answers-${id}`)).toHaveTextContent(/PostgreSQL.*Quay/);
    expect(screen.getByTestId(`questions-answers-${id}`)).not.toHaveTextContent(/SQLite|Harbor/);
    expect(screen.queryByTestId(`questions-position-${id}`)).toBeNull();
    expect(api.answerConversationQuestions.mock.calls.length + api.dismissConversationQuestions.mock.calls.length).toBe(1);
  });

  it('a dismissal that comes after an answer shows that answer', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    await show();
    await card();
    serve([messageOf({ ...set, state: 'Answered', closedByUserId: 'usr_2', answers: [{ question: 1, choices: [2] }] })]);
    api.dismissConversationQuestions.mockRejectedValue(closedError());
    await press(`questions-dismiss-${id}`);
    expect(await outcome()).toHaveTextContent('Nothing was sent, because the questions were already closed. Somebody else answered these questions.');
    expect(screen.getByTestId(`questions-answers-${id}`)).toHaveTextContent(/PostgreSQL/);
  });

  it('sends once: while the answer is on its way nothing on the card can be used, and an event that overtakes the 409 is explained', async () => {
    const set = setOf([DATABASE]);
    serve([messageOf(set)], set);
    let refuse: (reason: unknown) => void = () => undefined;
    api.answerConversationQuestions.mockReturnValue(new Promise((_resolve, reject) => { refuse = reject; }));
    const app = await show();
    await card();
    await press(option(1, 1));
    await press(`questions-send-${id}`);
    expect(screen.getByTestId(`questions-send-${id}`)).toHaveTextContent('Sending...');
    expect([`questions-send-${id}`, `questions-dismiss-${id}`, option(1, 2)].map((testID) => stateOf(testID).disabled)).toEqual([true, true, true]);
    expect(screen.getByTestId(`question-${id}-1-text`).props.editable).toBe(false);
    await press(`questions-send-${id}`);
    await press(`questions-dismiss-${id}`);
    expect(api.answerConversationQuestions).toHaveBeenCalledTimes(1);
    expect(api.dismissConversationQuestions).not.toHaveBeenCalled();
    const theirs: ConversationQuestionSet = { ...set, state: 'Answered', closedByUserId: 'usr_2', answers: [{ question: 1, choices: [2] }] };
    serve([messageOf(theirs)]);
    await emit(app, { type: 'question.closed', data: { conversationId: 'ath_1', questionSet: theirs } });
    expect(await outcome()).toHaveTextContent('Somebody else answered these questions.', { exact: true });
    await act(async () => { refuse(closedError()); });
    await waitFor(() => expect(screen.getByTestId(`questions-outcome-${id}`)).toHaveTextContent('Nothing was sent, because the questions were already closed. Somebody else answered these questions.'));
  });
});

describe('what counts as an answer, and what a closed card shows', () => {
  it('blanks are no answer, nor are several choices that were all taken back', async () => {
    const set = setOf([PLATFORMS, NAME]);
    serve([messageOf(set)], set);
    await show();
    await card();
    expect(stateOf(`questions-next-${id}`).disabled).toBe(true);
    await press(option(1, 1));
    expect(stateOf(`questions-next-${id}`).disabled).toBe(false);
    await press(option(1, 1));
    expect(stateOf(`questions-next-${id}`).disabled).toBe(true);
    await press(option(1, 1));
    await press(`questions-next-${id}`);
    await write(2, 'Harbor');
    expect(stateOf(`questions-send-${id}`).disabled).toBe(false);
    await write(2, ' \n ');
    expect(stateOf(`questions-send-${id}`).disabled).toBe(true);
    await press(`questions-send-${id}`);
    expect(api.answerConversationQuestions).not.toHaveBeenCalled();
  });

  it('an answered card reads each kind of answer back, and only what was chosen', async () => {
    serve([messageOf(setOf([DATABASE, PLATFORMS, SHIP, NAME], {
      state: 'Answered', closedByUserId: 'usr_1',
      answers: [{ question: 4, choices: [], text: 'Harbor' }, { question: 1, choices: [], text: 'Whatever you run' }, { question: 2, choices: [1, 3], text: 'Linux first' }, { question: 3, choices: [2] }],
    }))]);
    await show();
    await card();
    const answers = screen.getByTestId(`questions-answers-${id}`);
    expect(answers).toHaveTextContent(/Which database\?.*Whatever you run.*Which platforms\?.*Linux.*Windows.*Linux first.*Ship today\?.*No.*What is it called\?.*Harbor/);
    expect(answers).not.toHaveTextContent(/SQLite|PostgreSQL|macOS|Yes/);
    expect(screen.queryAllByRole('checkbox')).toHaveLength(0);
    expect(screen.queryByTestId(`question-${id}-1-text`)).toBeNull();
  });
});

describe('after being away', () => {
  it('a person who took back answer 1 and left comes back to question 1, and answer 2 is still there', async () => {
    const set = setOf([DATABASE, NAME]);
    serve([messageOf(set)], set);
    await show();
    await card();
    await press(option(1, 1));
    await press(`questions-next-${id}`);
    await write(2, 'Harbor');
    await press(`questions-back-${id}`);
    await press(`question-${id}-1-clear`);
    await screen.unmount();
    await show();
    await card();
    expect(screen.getByTestId(`questions-position-${id}`)).toHaveTextContent('Question 1 of 2');
    expect([stateOf(option(1, 1)).checked, stateOf(`questions-next-${id}`).disabled]).toEqual([false, true]);
    await press(option(1, 2));
    await press(`questions-next-${id}`);
    expect(screen.getByTestId(`question-${id}-2-text`).props.value).toBe('Harbor');
  });

  it('questions closed while the connection was down are closed after the reconnect', async () => {
    const set = setOf([NAME]);
    serve([messageOf(set)], set);
    const app = await show();
    await card();
    await write(1, 'half an ans');
    serve([messageOf({ ...set, state: 'Superseded', closedByUserId: 'usr_2' }), text(10)]);
    jest.useFakeTimers();
    await act(async () => { app.sockets[0].drop(); });
    await act(async () => { jest.advanceTimersByTime(60000); });
    jest.useRealTimers();
    expect(app.sockets.length).toBeGreaterThan(1);
    await act(async () => { app.sockets[app.sockets.length - 1].open(); });
    expect(await outcome()).toHaveTextContent('A message was written instead, so these questions are closed.');
    expect(screen.queryByTestId(`questions-send-${id}`)).toBeNull();
  });

  it('a link to questions that are gone opens the conversation and does not page through its history', async () => {
    serve([text(20), text(21)], null, true);
    await show(`/conversations/ath_1?question=${id}`);
    expect(await screen.findByText('message 21')).toBeTruthy();
    await settle();
    expect(api.enumerateConversationMessages.mock.calls.filter(([, options]) => options?.beforeSequence)).toHaveLength(0);
  });

  it('a link to open questions whose page fails to load asks for that page once', async () => {
    const set = setOf([NAME]);
    serve([text(20), text(21)], set, true);
    const failing = api.enumerateConversationMessages.getMockImplementation()!;
    api.enumerateConversationMessages.mockImplementation(async (thread, options) => {
      if (options?.beforeSequence) throw new Error('offline');
      return failing(thread, options);
    });
    await show(`/conversations/ath_1?question=${id}`);
    expect(await screen.findByText('message 21')).toBeTruthy();
    await settle();
    await settle();
    expect(api.enumerateConversationMessages.mock.calls.filter(([, options]) => options?.beforeSequence)).toHaveLength(1);
  });
});

describe('the card in Arabic, read from right to left', () => {
  it('translates everything but the words of the executive, open and closed', async () => {
    await writePref(PREF_KEYS.locale, 'ar');
    const english = /Questions from|Waiting for|Recommended|Choose|Yes|No\b|Other|Dismiss|Send|Next|Back|Question \d|Your answer|answered|closed/;
    const set = setOf([SHIP, NAME]);
    const ui = (shown: ConversationQuestionSet) => <ThemeProvider><LocaleProvider serverUrl={null}><QuestionCard message={messageOf(shown)} set={shown} askedBy="Ada" me="usr_1" /></LocaleProvider></ThemeProvider>;
    await render(ui(set));
    await waitFor(() => expect(screen.getByTestId(`questions-${id}`)).not.toHaveTextContent(english));
    expect(screen.getByTestId(`questions-${id}`)).toHaveTextContent(/Ship today\?/);
    const radios = screen.getAllByRole('radio');
    expect(radios).toHaveLength(2);
    for (const radio of radios) expect(String(radio.props.accessibilityLabel)).toMatch(/[\u0600-\u06ff]/);
    expect(screen.getByTestId(`question-${id}-1-text`).props.accessibilityLabel).not.toMatch(english);
    expectAccessible(screen.root);
    await press(option(1, 1));
    await press(`questions-next-${id}`);
    expect(screen.getByTestId(`questions-${id}`)).toHaveTextContent(/What is it called\?/);
    expect(screen.getByTestId(`questions-${id}`)).not.toHaveTextContent(english);
    await screen.rerender(ui({ ...set, state: 'Dismissed', closedByUserId: 'usr_2' }));
    expect(screen.getByTestId(`questions-${id}`)).not.toHaveTextContent(/Dismissed|without an answer|Yes/);
  });
});

