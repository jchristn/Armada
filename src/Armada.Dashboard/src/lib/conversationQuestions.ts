import { ApiError, enumerateConversationMessages } from 'armada-ai-client';
import type { ConversationMessage, ConversationQuestion, ConversationQuestionAnswer, ConversationQuestionSet, InboxItem } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { INBOX_KINDS } from './inboxKinds';

/** The questions an executive asks in a conversation (docs/REST_API.md, "Questions in a conversation"). No React and no DOM: the mobile app and the VS Code extension can use it. */

/** The most characters the server takes as the text of one answer. */
export const ANSWER_TEXT_LIMIT = 4000;

/** What a person has filled in for one question and not sent. */
export interface QuestionDraft {
  /** Option numbers from 1. */
  choices: number[];
  text: string;
}

export interface QuestionChoice {
  /** From 1. */
  number: number;
  label: string;
  detail: string | null;
  recommended: boolean;
}

/** The options of a question. Yes and no are not in it and are in the reader's language. */
export function questionChoices(t: Translate, question: ConversationQuestion): QuestionChoice[] {
  const options = question.kind === 'YesNo' ? [{ label: t('Yes') }, { label: t('No') }] : question.options ?? [];
  return options.map((option: { label: string; detail?: string | null }, index) => ({
    number: index + 1, label: option.label, detail: option.detail || null, recommended: question.recommendation === index + 1,
  }));
}

export function isMultiple(question: ConversationQuestion): boolean {
  return question.kind === 'MultiChoice';
}

/** One draft for each question. Nothing is chosen, not even the recommendation; a kept draft counts where it still fits. */
export function draftsFor(set: ConversationQuestionSet, kept?: unknown): QuestionDraft[] {
  const list = Array.isArray(kept) && kept.length === set.questions.length ? kept as Partial<QuestionDraft | null>[] : [];
  return set.questions.map((question, index) => {
    const limit = question.kind === 'YesNo' ? 2 : question.options?.length ?? 0;
    const draft = list[index];
    const choices = Array.isArray(draft?.choices) ? draft.choices.filter((choice) => Number.isInteger(choice) && choice >= 1 && choice <= limit) : [];
    return { choices: isMultiple(question) ? choices : choices.slice(0, 1), text: typeof draft?.text === 'string' ? draft.text : '' };
  });
}

/** The draft after a person picks an option: it replaces the one before, or is added and taken off where several count. */
export function pickChoice(question: ConversationQuestion, draft: QuestionDraft, choice: number): QuestionDraft {
  if (!isMultiple(question)) return { ...draft, choices: [choice] };
  const choices = draft.choices.includes(choice) ? draft.choices.filter((other) => other !== choice) : [...draft.choices, choice].sort((a, b) => a - b);
  return { ...draft, choices };
}

export function isAnswered(draft: QuestionDraft): boolean {
  return draft.choices.length > 0 || !!draft.text.trim();
}

/** What a person has filled in and the question they are at. Kept together, in the same place. */
export interface QuestionProgress {
  drafts: QuestionDraft[];
  /** The number of the question, from 1. */
  step: number;
}

/*
 * The steps through a set, one question at a time. A step is the number of a question, from 1; one outside the set counts as
 * the nearest question. ConversationQuestionSteps in Armada.Core has the same rules, and both run the same table of tests.
 */

function stepInSet(set: ConversationQuestionSet, step: number): number {
  return Math.max(1, Math.min(step, set.questions.length));
}

/** The step a set starts at. */
export function startStep(): number {
  return 1;
}

/** Whether the question of this step has an answer that fits, so that Next, or Send on the last one, works. */
export function canGoOn(set: ConversationQuestionSet, drafts: QuestionDraft[], step: number): boolean {
  const index = stepInSet(set, step) - 1;
  const question = set.questions[index];
  const draft = drafts[index];
  if (!question || !draft || !isAnswered(draft) || draft.text.trim().length > ANSWER_TEXT_LIMIT) return false;
  const [fitting] = draftsFor({ ...set, questions: [question] }, [draft]);
  return fitting.choices.length === draft.choices.length;
}

export function isLastStep(set: ConversationQuestionSet, step: number): boolean {
  return stepInSet(set, step) >= set.questions.length;
}

/** The step after Next: the same one while its question has no answer, and on the last question. */
export function nextStep(set: ConversationQuestionSet, drafts: QuestionDraft[], step: number): number {
  const current = stepInSet(set, step);
  return canGoOn(set, drafts, current) && !isLastStep(set, current) ? current + 1 : current;
}

/** The step after Back: the same one on the first question. */
export function backStep(set: ConversationQuestionSet, step: number): number {
  return stepInSet(set, stepInSet(set, step) - 1);
}

/**
 * Where a person goes on with what was kept: at the kept question, but never past one without an answer.
 * `kept` is a QuestionProgress, or the list of drafts alone that was kept before there were steps; that starts at question 1.
 */
export function restoreQuestions(set: ConversationQuestionSet, kept: unknown): QuestionProgress {
  const progress = (Array.isArray(kept) ? { drafts: kept } : kept) as { drafts?: unknown; step?: unknown } | null | undefined;
  const drafts = draftsFor(set, progress?.drafts);
  const wanted = Number.isInteger(progress?.step) ? stepInSet(set, progress?.step as number) : startStep();
  let step = startStep();
  while (step < wanted && canGoOn(set, drafts, step)) step += 1;
  return { drafts, step };
}

/** The body of the answer. */
export function answersOf(drafts: QuestionDraft[]): ConversationQuestionAnswer[] {
  return drafts.map((draft, index) => ({ question: index + 1, choices: draft.choices, text: draft.text.trim() || null }));
}

export function isOpenSet(set: ConversationQuestionSet): boolean {
  return set.state === 'Open';
}

/** Merge two copies of a set. A closed set never opens again, so a copy read before it closed does not win. */
export function mergeQuestionSet(prev: ConversationQuestionSet | null | undefined, next: ConversationQuestionSet): ConversationQuestionSet {
  if (!prev || prev.id !== next.id) return next;
  return !isOpenSet(prev) && isOpenSet(next) ? prev : { ...prev, ...next };
}

export const QUESTION_STATE_TEXT: Record<string, string> = {
  Open: 'Waiting for an answer',
  Answered: 'Answered',
  Dismissed: 'Dismissed',
  Superseded: 'Superseded',
};

/** How the questions closed, in one sentence. */
export function questionOutcome(t: Translate, set: ConversationQuestionSet, me: string | null | undefined): string {
  if (set.state === 'Dismissed') return t('These questions were dismissed without an answer.');
  if (set.state === 'Superseded') return t('A message was written instead, so these questions are closed.');
  return me && set.closedByUserId === me ? t('You answered these questions.') : t('Somebody else answered these questions.');
}

/** Whether an answer was refused because the questions no longer wait. Other conflicts leave them open. */
export function isQuestionClosedError(err: unknown): boolean {
  return err instanceof ApiError && err.status === 409 && (err.data as { code?: string } | null | undefined)?.code === 'QuestionClosed';
}

/** The set as it is on the server now, read with the message that shows it. */
export async function readQuestionSet(message: Pick<ConversationMessage, 'conversationId' | 'sequence'>, setId: string): Promise<ConversationQuestionSet | null> {
  const page = await enumerateConversationMessages(message.conversationId, { beforeSequence: message.sequence + 1, maxResults: 1 });
  return page?.messages?.find((entry) => entry.questionSet?.id === setId)?.questionSet ?? null;
}

const QUESTION_PARAM = 'question';

/** Where a Needs You item leads: the questions of a conversation to their card in it, any other item to its page. */
export function inboxItemHref(item: Pick<InboxItem, 'kind' | 'entityId' | 'href'>): string {
  return item.kind === INBOX_KINDS.question && item.entityId ? `${item.href}?${QUESTION_PARAM}=${encodeURIComponent(item.entityId)}` : item.href;
}

/** The set a link to a conversation points at. */
export function linkedQuestionSet(search: string): string | null {
  return new URLSearchParams(search).get(QUESTION_PARAM);
}
