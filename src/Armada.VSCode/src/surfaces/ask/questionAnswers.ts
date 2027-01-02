/*
 * The questions an executive asks in a conversation (docs/REST_API.md, "Questions in a conversation"): what the chat's
 * card shows, and sending or dismissing an answer. The first answer counts, so when somebody else was faster the card
 * shows theirs. An open set shows one question at a time. The rules are the dashboard's own, also for the steps
 * (@dashboard/lib/conversationQuestions).
 */

import { answerConversationQuestions, apiErrorMessage, dismissConversationQuestions } from 'armada-ai-client';
import {
  ANSWER_TEXT_LIMIT, answersOf, backStep, canGoOn, draftsFor, isAnswered, isLastStep, isMultiple, isOpenSet, isQuestionClosedError, nextStep, questionChoices, questionOutcome,
  QUESTION_STATE_TEXT, readQuestionSet, restoreQuestions,
} from '@dashboard/lib/conversationQuestions';
import type { QuestionProgress } from '@dashboard/lib/conversationQuestions';
import type { ConversationMessage, ConversationQuestionAnswerResult, ConversationQuestionSet } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';
import { translate } from './proposalAnswers';

/** What the person did with the card. */
export type QuestionsAct = 'answer' | 'dismiss';

/** What a card shows besides its questions: a request under way, why the last one failed, what a refused one means. */
export interface QuestionsProgress {
  busy?: QuestionsAct | null;
  error?: string;
  notice?: string;
}

/** One question as the card draws it. */
export interface QuestionView {
  header: string;
  text: string;
  multiple: boolean;
  /** The options; on a closed card the chosen ones, or all of them when nobody answered. */
  choices: Array<{ number: number; label: string; detail: string | null; recommended: boolean }>;
  /** Whether a closed card holds an answer to it. */
  answered: boolean;
  /** The answer in the person's own words. */
  said: string;
}

/** The card of a question set. */
export interface QuestionsView {
  id: string;
  title: string;
  status: string;
  open: boolean;
  questions: QuestionView[];
  /** The most characters of one answer in words. */
  textLimit: number;
  /** How the questions closed; empty while they wait. */
  outcome: string;
  busy: QuestionsAct | null;
  error: string;
}

/** Builds the card of a question set. */
export function questionsView(set: ConversationQuestionSet, speaker: string, me: string | null, progress: QuestionsProgress = {}): QuestionsView {
  const open = isOpenSet(set);
  return {
    id: set.id,
    title: speaker ? tf('Questions from {{name}}', { name: speaker }) : t('Question'),
    status: t(QUESTION_STATE_TEXT[set.state] ?? set.state),
    open,
    questions: set.questions.map((question, index) => {
      const answer = open ? undefined : set.answers?.find((entry) => entry.question === index + 1);
      return {
        header: question.header ?? '',
        text: question.question,
        multiple: isMultiple(question),
        choices: questionChoices(translate, question).filter((choice) => !answer || answer.choices?.includes(choice.number)),
        answered: !!answer,
        said: answer?.text ?? '',
      };
    }),
    textLimit: ANSWER_TEXT_LIMIT,
    outcome: open ? '' : [progress.notice, questionOutcome(translate, set, me)].filter(Boolean).join(' '),
    busy: progress.busy ?? null,
    error: progress.error ?? '',
  };
}

/** Where a person goes from the question they are at. */
export type QuestionsMove = 'next' | 'back';

/** The question a person is at, and what the card offers there. */
export interface QuestionStepView extends QuestionProgress {
  /** Whether a question comes before it. */
  back: boolean;
  /** Whether it has an answer, so that Next or Send works. */
  ready: boolean;
  /** Whether Next is Send. */
  last: boolean;
}

/**
 * The question to show.
 * @param kept What the page keeps for the card: the answers and the step, or the answers alone from a version without steps.
 * @param move Where the person goes from there; nothing when the card opens or its answers change.
 */
export function questionStep(set: ConversationQuestionSet, kept: unknown, move?: QuestionsMove): QuestionStepView {
  const { drafts, step: at } = restoreQuestions(set, kept);
  const step = move === 'next' ? nextStep(set, drafts, at) : move === 'back' ? backStep(set, at) : at;
  return { drafts, step, back: backStep(set, step) !== step, ready: canGoOn(set, drafts, step), last: isLastStep(set, step) };
}

/** What became of a request: the set as it is now, what the answer started, and what to say. */
export interface QuestionsResult {
  set: ConversationQuestionSet | null;
  result?: ConversationQuestionAnswerResult;
  progress: QuestionsProgress;
}

/**
 * Sends what the card holds, or dismisses the questions.
 * @param drafts What the page has filled in, one entry for each question.
 * @returns Null when a question has no answer yet, so nothing was sent.
 */
export async function closeQuestions(message: ConversationMessage, set: ConversationQuestionSet, act: QuestionsAct, drafts: unknown, me: string | null): Promise<QuestionsResult | null> {
  const filled = draftsFor(set, drafts);
  if (act === 'answer' && !filled.every(isAnswered)) return null;
  try {
    if (act === 'dismiss') return { set: await dismissConversationQuestions(set.conversationId, set.id), progress: {} };
    const result = await answerConversationQuestions(set.conversationId, set.id, answersOf(filled));
    return { set: result.questionSet, result, progress: {} };
  } catch (err) {
    // Closed first by somebody else or on another device: show what became of the questions.
    const closed = isQuestionClosedError(err) ? await readQuestionSet(message, set.id).catch(() => null) : null;
    if (closed && !isOpenSet(closed)) {
      // The person's own request can have arrived although its response was lost; then nothing needs saying.
      const own = !!me && closed.closedByUserId === me && closed.state === (act === 'answer' ? 'Answered' : 'Dismissed');
      return { set: closed, progress: own ? {} : { notice: t('Nothing was sent, because the questions were already closed.') } };
    }
    return { set: null, progress: { error: apiErrorMessage(err, act === 'answer' ? t('The answer was not saved. Try again.') : t('The questions could not be dismissed. Try again.')) } };
  }
}
