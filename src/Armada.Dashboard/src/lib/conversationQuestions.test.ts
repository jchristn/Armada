import { ApiError, enumerateConversationMessages } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import catalogSource from '../test/catalogSource';
import { DATABASE, NAME, PLATFORMS, questionMessage, questionSet, SHIP } from '../test/questionSets';
import { conversationReducer, initialConversation, questionSetForMessage, type ConversationState } from './askConversation';
import { parseAskEvent } from './askEvents';
import {
  ANSWER_TEXT_LIMIT, answersOf, backStep, canGoOn, draftsFor, inboxItemHref, isAnswered, isLastStep, isQuestionClosedError, linkedQuestionSet, mergeQuestionSet, nextStep, pickChoice,
  questionChoices, questionOutcome, readQuestionSet, restoreQuestions, startStep, type QuestionDraft,
} from './conversationQuestions';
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

/*
 * case | questions | answers | step | can go on, next, back, is last, restored
 * The same rows are in ConversationQuestionsSuite.cs, which fails when the two tables differ. An answer is `-` for none, option
 * numbers joined by `+`, a word for text, or both joined by `&`. The step `none` is the start, and answers kept without a step.
 */
const STEPS = [
  'one_question_empty | 1 | - | 1 | no 1 1 yes 1',
  'one_question_answered | 1 | 2 | 1 | yes 1 1 yes 1',
  'first_waits_for_an_answer | 4 | - - - - | 1 | no 1 1 no 1',
  'first_answered | 4 | 2 - - - | 1 | yes 2 1 no 1',
  'second_waits_for_an_answer | 4 | 2 - - - | 2 | no 2 1 no 2',
  'second_with_several_choices | 4 | 2 1+3 - - | 2 | yes 3 1 no 2',
  'third_answered | 4 | 2 1+3 1 - | 3 | yes 4 2 no 3',
  'last_waits_for_an_answer | 4 | 2 1+3 1 - | 4 | no 4 3 yes 4',
  'last_answered | 4 | 2 1+3 1 words | 4 | yes 4 3 yes 4',
  'back_at_second_with_later_answers | 4 | 2 1+3 1 words | 2 | yes 3 1 no 2',
  'own_words_in_place_of_a_choice | 4 | words - - - | 1 | yes 2 1 no 1',
  'own_words_beside_a_choice | 4 | 2&words - - - | 1 | yes 2 1 no 1',
  'blank_words_are_no_answer | 4 | 2 blank - - | 2 | no 2 1 no 2',
  'longest_words | 4 | longest - - - | 1 | yes 2 1 no 1',
  'words_too_long | 4 | toolong - - - | 1 | no 1 1 no 1',
  'choice_outside_the_options | 4 | 3 - - - | 1 | no 1 1 no 1',
  'several_choices_where_one_counts | 4 | 1+2 - - - | 1 | no 1 1 no 1',
  'choice_for_open_text | 4 | 2 1+3 1 1 | 4 | no 4 3 yes 4',
  'restore_stops_at_an_unanswered_question | 4 | 2 - 1 words | 4 | yes 4 3 yes 2',
  'restore_without_a_step | 4 | 2 1+3 1 - | none | yes 2 1 no 1',
  'step_before_the_first | 4 | 2 - - - | 0 | yes 2 1 no 1',
  'step_after_the_last | 4 | 2 1+3 1 words | 9 | yes 4 3 yes 4',
  'one_choice_outside_among_several | 4 | 2 1+4 - - | 2 | no 2 1 no 2',
  'yes_or_no_outside_the_two | 4 | 2 1+3 3 - | 3 | no 3 2 no 3',
  'yes_or_no_in_own_words | 4 | 2 1+3 words - | 3 | yes 4 2 no 3',
  'back_from_an_unanswered_question | 4 | 2 1+3 - - | 3 | no 3 2 no 3',
  'restore_stops_at_words_too_long | 4 | 2 toolong 1 words | 3 | yes 4 2 no 2',
  'step_below_zero | 4 | - - - - | -3 | no 1 1 no 1',
];
const STEP_TEXT: Record<string, string> = { words: 'own words', blank: ' \n', longest: ` ${'t'.repeat(ANSWER_TEXT_LIMIT)} `, toolong: 't'.repeat(ANSWER_TEXT_LIMIT + 1) };

function stepDraft(cell: string): QuestionDraft {
  const parts = cell === '-' ? [] : cell.split('&');
  return { choices: parts.filter((part) => /^\d/.test(part)).flatMap((part) => part.split('+').map(Number)), text: parts.map((part) => STEP_TEXT[part] ?? '').join('') };
}

describe('steps', () => {
  const four = questionSet([DATABASE, PLATFORMS, SHIP, NAME]);

  it.each(STEPS.map((row) => row.split(' | ')))('steps_%s', (_name, questions, answers, at, expected) => {
    const set = questionSet(four.questions.slice(0, Number(questions)));
    const drafts = answers.split(' ').map(stepDraft);
    const step = at === 'none' ? startStep() : Number(at);
    const word = (value: boolean) => (value ? 'yes' : 'no');
    const restored = restoreQuestions(set, at === 'none' ? drafts : { drafts, step }).step;
    expect([word(canGoOn(set, drafts, step)), nextStep(set, drafts, step), backStep(set, step), word(isLastStep(set, step)), restored].join(' ')).toBe(expected);
  });

  it('steps_walk_through_four_questions', () => {
    const cells = ['2', '1+3', '1', 'words'];
    let drafts = draftsFor(four);
    let step = startStep();
    const seen = [step];
    for (const cell of cells) {
      expect(nextStep(four, drafts, step)).toBe(step);
      drafts = drafts.map((draft, index) => (index === step - 1 ? stepDraft(cell) : draft));
      expect(isLastStep(four, step)).toBe(step === 4);
      step = nextStep(four, drafts, step);
      seen.push(step);
    }
    expect(seen).toEqual([1, 2, 3, 4, 4]);
    expect(canGoOn(four, drafts, step)).toBe(true);
  });

  it('steps_back_change_and_go_on', () => {
    const before = ['2', '1+3', '1', 'words'].map(stepDraft);
    const copy = JSON.parse(JSON.stringify(before));
    const step = backStep(four, 3);
    expect(step).toBe(2);
    const cleared = before.map((draft, index) => (index === 1 ? stepDraft('-') : draft));
    expect(nextStep(four, cleared, step)).toBe(2);
    const changed = before.map((draft, index) => (index === 1 ? stepDraft('2') : draft));
    expect(nextStep(four, changed, step)).toBe(3);
    expect(restoreQuestions(four, { drafts: changed, step: 3 })).toEqual({ drafts: [copy[0], { choices: [2], text: '' }, copy[2], copy[3]], step: 3 });
    expect(before).toEqual(copy);
  });

  it('goes nowhere in a set without questions, and waits for an answer that has no draft', () => {
    const none = questionSet([]);
    expect([canGoOn(none, [], 1), nextStep(none, [], 1), backStep(none, 1), restoreQuestions(none, { drafts: [], step: 3 })]).toEqual([false, 1, 1, { drafts: [], step: 1 }]);
    expect([canGoOn(four, [], 2), nextStep(four, [], 2)]).toEqual([false, 2]);
  });

  it('drops a kept choice that no longer fits, and stops there', () => {
    const drafts = [{ choices: [2], text: '' }, { choices: [9], text: '' }, { choices: [1], text: '' }, { choices: [], text: 'x' }];
    expect(restoreQuestions(four, { drafts, step: 4 })).toEqual({ drafts: [drafts[0], { choices: [], text: '' }, drafts[2], drafts[3]], step: 2 });
  });

  it('brings a kept step outside the set back into it', () => {
    const drafts = ['2', '1+3', '1', 'words'].map(stepDraft);
    expect([-1, 0, 99].map((step) => restoreQuestions(four, { drafts, step }).step)).toEqual([1, 1, 4]);
  });

  it('has the position in every language, with both numbers', () => {
    const { defaultLocale, supportedLocales, locales } = JSON.parse(catalogSource) as { defaultLocale: string; supportedLocales: { code: string }[]; locales: Record<string, { phrases: Record<string, string> }> };
    const codes = supportedLocales.map(({ code }) => code).filter((code) => code !== defaultLocale);
    expect(codes).toHaveLength(13);
    for (const code of codes) {
      const text = locales[code]?.phrases['Question {{number}} of {{total}}'] ?? '';
      expect(text.match(/\{\{\w+\}\}/g), code).toEqual(['{{number}}', '{{total}}']);
      if (code !== 'fr') expect(text, code).not.toContain('Question');
    }
  });

  it('loads what was kept, in the new form and the old one', () => {
    const drafts = [{ choices: [2], text: '' }, { choices: [1, 3], text: 'a' }, { choices: [], text: '' }, { choices: [], text: 'later' }];
    expect(restoreQuestions(four, JSON.parse(JSON.stringify({ drafts, step: 3 })))).toEqual({ drafts, step: 3 });
    expect(restoreQuestions(four, drafts)).toEqual({ drafts, step: 1 });
  });

  it('starts at question 1 with what it cannot read', () => {
    const empty = { drafts: draftsFor(four), step: 1 };
    for (const kept of [undefined, null, 'broken', 7, {}, { step: 3 }, { drafts: [{ choices: [1], text: '' }], step: 2 }]) expect(restoreQuestions(four, kept)).toEqual(empty);
    const drafts = [DATABASE, PLATFORMS, SHIP, NAME].map(() => ({ choices: [], text: 'x' }));
    for (const step of ['3', 2.5, null, Number.NaN]) expect(restoreQuestions(four, { drafts, step })).toEqual({ drafts, step: 1 });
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
