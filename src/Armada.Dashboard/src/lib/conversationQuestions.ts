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
