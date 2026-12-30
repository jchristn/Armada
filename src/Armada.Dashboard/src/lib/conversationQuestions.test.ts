import { ApiError, enumerateConversationMessages } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { DATABASE, NAME, PLATFORMS, questionMessage, questionSet, SHIP } from '../test/questionSets';
import { conversationReducer, initialConversation, questionSetForMessage, type ConversationState } from './askConversation';
import { parseAskEvent } from './askEvents';
import { answersOf, draftsFor, inboxItemHref, isAnswered, isQuestionClosedError, linkedQuestionSet, mergeQuestionSet, pickChoice, questionChoices, questionOutcome, readQuestionSet } from './conversationQuestions';
import { inboxActionLabel, INBOX_KINDS, inboxTier } from './inboxKinds';

vi.mock('armada-ai-client', async (importOriginal) => ({ ...await importOriginal<typeof import('armada-ai-client')>(), enumerateConversationMessages: vi.fn() }));

const t = (text: string) => `<${text}>`;
const detail = { conversation: { id: 'ath_1', title: 'Release', pinned: false, archived: false } as never };

function loaded(...sets: ReturnType<typeof questionSet>[]): ConversationState {
  return conversationReducer(initialConversation('ath_1'), { type: 'loaded', conversationId: 'ath_1', detail, messages: sets.map((set) => questionMessage(set)), hasMore: false });
}
function receive(state: ConversationState, type: string, data: unknown): ConversationState {
  const event = parseAskEvent({ type, data });
  if (!event) throw new Error(`unparsed ${type}`);
  return conversationReducer(state, { type: 'event', event });
}

describe('drafts and answers', () => {
  it('starts empty, without the recommended option', () => {
    expect(draftsFor(questionSet([DATABASE, SHIP]))).toEqual([{ choices: [], text: '' }, { choices: [], text: '' }]);
    expect(questionChoices(t, DATABASE).map((c) => [c.number, c.label, c.detail, c.recommended])).toEqual([[1, 'SQLite', null, false], [2, 'PostgreSQL', 'For several Admirals', true]]);
    expect(questionChoices(t, SHIP).map((c) => [c.label, c.recommended])).toEqual([['<Yes>', true], ['<No>', false]]);
    expect(questionChoices(t, NAME)).toEqual([]);
  });

  it('replaces a single choice and collects several', () => {
    const empty = { choices: [], text: 'x' };
    expect(pickChoice(DATABASE, pickChoice(DATABASE, empty, 1), 2)).toEqual({ choices: [2], text: 'x' });
    const two = pickChoice(PLATFORMS, pickChoice(PLATFORMS, empty, 3), 1);
    expect(two.choices).toEqual([1, 3]);
    expect(pickChoice(PLATFORMS, two, 3).choices).toEqual([1]);
  });

  it('counts a choice or words as an answer, and blanks as none', () => {
    expect([{ choices: [], text: ' \n' }, { choices: [1], text: '' }, { choices: [], text: 'own' }].map(isAnswered)).toEqual([false, true, true]);
    expect(answersOf([{ choices: [2], text: ' ' }, { choices: [], text: ' own ' }])).toEqual([{ question: 1, choices: [2], text: null }, { question: 2, choices: [], text: 'own' }]);
  });

  it('keeps only what still fits of a stored draft', () => {
    const set = questionSet([DATABASE, PLATFORMS, SHIP, NAME]);
    expect(draftsFor(set, [{ choices: [1, 2], text: 'a' }, { choices: [3, 9, 'x'], text: 4 }, { choices: [2] }, null])).toEqual([
      { choices: [1], text: 'a' }, { choices: [3], text: '' }, { choices: [2], text: '' }, { choices: [], text: '' },
    ]);
    expect(draftsFor(questionSet(), 'broken')).toEqual([{ choices: [], text: '' }]);
    expect(draftsFor(questionSet(), [{ choices: [1], text: '' }, { choices: [1], text: '' }])).toEqual([{ choices: [], text: '' }]);
  });
});

describe('states', () => {
  it('never opens a closed set again', () => {
    const closed = questionSet([DATABASE], { state: 'Answered', answers: [{ question: 1, choices: [1] }] });
    expect(mergeQuestionSet(closed, questionSet())).toBe(closed);
    expect(mergeQuestionSet(questionSet(), closed).state).toBe('Answered');
  });

  it('says how a set closed', () => {
    const say = (state: string, by: string) => questionOutcome(t, questionSet([DATABASE], { state, closedByUserId: by }), 'usr_1');
    expect(say('Answered', 'usr_1')).toBe('<You answered these questions.>');
    expect(say('Answered', 'usr_2')).toBe('<Somebody else answered these questions.>');
    expect(say('Dismissed', 'usr_1')).toContain('dismissed');
    expect(say('Superseded', 'usr_1')).toContain('A message was written instead');
  });

  it('tells a closed set from the other conflicts', () => {
    expect(isQuestionClosedError(new ApiError('', 409, { code: 'QuestionClosed' }))).toBe(true);
    expect(isQuestionClosedError(new ApiError('', 409, null))).toBe(false);
    expect(isQuestionClosedError(new ApiError('', 400, { code: 'QuestionClosed' }))).toBe(false);
    expect(isQuestionClosedError(new Error('QuestionClosed'))).toBe(false);
  });

  it('reads a set again with its message', async () => {
    const closed = questionSet([DATABASE], { state: 'Dismissed' });
    vi.mocked(enumerateConversationMessages).mockResolvedValueOnce({ messages: [questionMessage(closed)], hasMore: true });
    expect(await readQuestionSet(questionMessage(), 'cqs_1')).toEqual(closed);
    expect(enumerateConversationMessages).toHaveBeenCalledWith('ath_1', { beforeSequence: 10, maxResults: 1 });
    vi.mocked(enumerateConversationMessages).mockResolvedValueOnce({ messages: [], hasMore: false });
    expect(await readQuestionSet(questionMessage(), 'cqs_1')).toBeNull();
  });
});

describe('the open conversation', () => {
  const closed = questionSet([DATABASE], { state: 'Answered', answers: [{ question: 1, choices: [1] }] });

  it('closes a card by its event, and a page read before does not open it again', () => {
    let state = receive(loaded(questionSet()), 'question.closed', { questionSetId: 'cqs_1', conversationId: 'ath_1', messageId: 'amg_9', state: 'Answered', questionSet: closed });
    expect(questionSetForMessage(state, state.messages[0])?.state).toBe('Answered');
    state = conversationReducer(state, { type: 'latest', conversationId: 'ath_1', messages: [questionMessage()] });
    state = conversationReducer(state, { type: 'loaded', conversationId: 'ath_1', detail: { ...detail, openQuestions: questionSet() }, messages: [questionMessage()], hasMore: false });
    expect(questionSetForMessage(state, state.messages[0])?.state).toBe('Answered');
  });

  it('takes the questions from the message, its event, or the conversation', () => {
    const bare = questionMessage(questionSet(), { questionSet: null });
    let state = receive(initialConversation('ath_1'), 'conversation.message', { conversationId: 'ath_1', message: bare });
    expect(questionSetForMessage(state, state.messages[0])).toBeNull();
    state = conversationReducer(state, { type: 'detail', conversationId: 'ath_1', detail: { ...detail, openQuestions: questionSet() } });
    expect(questionSetForMessage(state, state.messages[0])?.id).toBe('cqs_1');
    state = receive(initialConversation('ath_1'), 'question.asked', { ConversationId: 'ath_1', QuestionSet: questionSet() });
    expect(questionSetForMessage(state, bare)?.id).toBe('cqs_1');
  });

  it('ignores other conversations and events without questions', () => {
    const state = loaded(questionSet());
    expect(receive(state, 'question.closed', { conversationId: 'ath_2', questionSet: { ...closed, conversationId: 'ath_2' } })).toBe(state);
    expect(conversationReducer(state, { type: 'questionSet', questionSet: { ...closed, conversationId: 'ath_2' } })).toBe(state);
    expect(parseAskEvent({ type: 'question.closed', data: { conversationId: 'ath_1' } })).toBeNull();
  });
});

describe('Needs You', () => {
  const item = { kind: INBOX_KINDS.question, entityId: 'cqs_1', href: '/conversations/ath_1' } as InboxItem;

  it('leads to the card, and other items to their page', () => {
    expect(inboxItemHref(item)).toBe('/conversations/ath_1?question=cqs_1');
    expect(linkedQuestionSet('?question=cqs_1')).toBe('cqs_1');
    expect(linkedQuestionSet('')).toBeNull();
    expect(inboxItemHref({ ...item, entityId: null })).toBe('/conversations/ath_1');
    expect(inboxItemHref({ ...item, kind: 'escalation' })).toBe('/conversations/ath_1');
  });

  it('is a decision with a button that opens the question', () => {
    expect(inboxTier(item)).toBe('Decision');
    expect(inboxActionLabel(t, item)).toBe('<Open the question>');
  });
});
