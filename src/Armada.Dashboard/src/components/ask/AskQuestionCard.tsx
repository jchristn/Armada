import { useEffect, useId, useLayoutEffect, useRef, useState, type FocusEvent, type FormEvent } from 'react';
import { answerConversationQuestions, apiErrorMessage, dismissConversationQuestions } from 'armada-ai-client';
import type { ConversationMessage, ConversationQuestion, ConversationQuestionAnswerResult, ConversationQuestionSet } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import {
  ANSWER_TEXT_LIMIT, answersOf, draftsFor, isAnswered, isMultiple, isOpenSet, isQuestionClosedError, pickChoice, questionChoices, questionOutcome, QUESTION_STATE_TEXT, readQuestionSet,
  type QuestionDraft,
} from '../../lib/conversationQuestions';
import ApprovalFrame from '../approvals/ApprovalFrame';
import './AskQuestionCard.css';

interface AskQuestionCardProps {
  message: ConversationMessage;
  set: ConversationQuestionSet;
  /** Who asks. */
  askedBy?: string | null;
  /** The signed-in person. */
  me?: string | null;
  highlighted?: boolean;
  /** The set changed here. `result` says what the answer started. */
  onChanged: (set: ConversationQuestionSet, result?: ConversationQuestionAnswerResult) => void;
}

// What is filled in is kept for this tab, because the card goes away with its page of messages and on a reload.
const DRAFT_KEY = 'armada_ask_questions:';

function readDraft(setId: string): unknown {
  try { return JSON.parse(sessionStorage.getItem(DRAFT_KEY + setId) ?? 'null'); } catch { return null; }
}

function storeDraft(setId: string, drafts: QuestionDraft[] | null) {
  try {
    if (drafts) sessionStorage.setItem(DRAFT_KEY + setId, JSON.stringify(drafts));
    else sessionStorage.removeItem(DRAFT_KEY + setId);
  } catch { /* storage unavailable: the card itself still holds it */ }
}

/** The questions an executive asks in a conversation: a form while they wait, then what was answered. */
export default function AskQuestionCard({ message, set, askedBy, me, highlighted, onChanged }: AskQuestionCardProps) {
  const { t } = useLocale();
  const open = isOpenSet(set);
  const [notice, setNotice] = useState('');
  const outcomeRef = useRef<HTMLParagraphElement>(null);
  const wasOpenRef = useRef(open);
  // The form goes away under whoever sent it or was filling it in, and the focus with it: go on at what became of it.
  // A click counts too, because Safari gives a clicked button no focus.
  const focusInsideRef = useRef(false);

  useLayoutEffect(() => {
    if (open || !wasOpenRef.current) return;
    wasOpenRef.current = false;
    const active = document.activeElement;
    if (focusInsideRef.current && (!active || active === document.body)) outcomeRef.current?.focus();
  }, [open]);

  useEffect(() => { if (!open) storeDraft(set.id, null); }, [open, set.id]);

  function onBlur(event: FocusEvent<HTMLDivElement>) {
    // Without a next element the window lost the focus, or a button was disabled while its request runs.
    if (event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) focusInsideRef.current = false;
  }

  return (
    <div onFocus={() => { focusInsideRef.current = true; }} onClick={() => { focusInsideRef.current = true; }} onBlur={onBlur}>
      <ApprovalFrame
        name={askedBy ? t('Questions from {{name}}', { name: askedBy }) : t('Question')}
        label={t('Question')}
        status={open ? 'pending' : String(set.state).toLowerCase()}
        statusLabel={t(QUESTION_STATE_TEXT[set.state] ?? set.state)}
        pending={open}
        highlighted={highlighted}
      >
        {open
          ? <QuestionForm message={message} set={set} me={me} onChanged={onChanged} onNotice={setNotice} />
          : (
            <>
              <p ref={outcomeRef} tabIndex={-1} className="ask-question-outcome">{notice && <>{notice} </>}{questionOutcome(t, set, me)}</p>
              <QuestionAnswers set={set} />
            </>
          )}
      </ApprovalFrame>
    </div>
  );
}

interface QuestionFormProps extends Pick<AskQuestionCardProps, 'message' | 'set' | 'me' | 'onChanged'> {
  /** Shown above the outcome when the questions were closed by somebody else first. */
  onNotice: (notice: string) => void;
}

function QuestionForm({ message, set, me, onChanged, onNotice }: QuestionFormProps) {
  const { t } = useLocale();
  const id = useId();
  const [drafts, setDrafts] = useState(() => draftsFor(set, readDraft(set.id)));
  const [busy, setBusy] = useState<'answer' | 'dismiss' | null>(null);
  const [error, setError] = useState('');
  const errorRef = useRef<HTMLDivElement>(null);
  const done = drafts.filter(isAnswered).length;
  const total = set.questions.length;
  const ready = done === total;

  // The button that had the focus was disabled meanwhile.
  useEffect(() => { if (error) errorRef.current?.focus(); }, [error]);

  function change(index: number, draft: QuestionDraft) {
    const next = drafts.map((other, i) => (i === index ? draft : other));
    setDrafts(next);
    storeDraft(set.id, next);
  }

  async function run(action: 'answer' | 'dismiss') {
    if (busy || (action === 'answer' && !ready)) return;
    setBusy(action);
    setError('');
    try {
      if (action === 'dismiss') onChanged(await dismissConversationQuestions(set.conversationId, set.id));
      else {
        const result = await answerConversationQuestions(set.conversationId, set.id, answersOf(drafts));
        onChanged(result.questionSet, result);
      }
    } catch (err: unknown) {
      // Closed first by somebody else or on another device: show what became of the questions.
      const closed = isQuestionClosedError(err) ? await readQuestionSet(message, set.id).catch(() => null) : null;
      if (closed && !isOpenSet(closed)) {
        // The person's own request can have arrived although its response was lost; then nothing needs saying.
        const own = !!me && closed.closedByUserId === me && closed.state === (action === 'answer' ? 'Answered' : 'Dismissed');
        if (!own) onNotice(t('Nothing was sent, because the questions were already closed.'));
        onChanged(closed);
      } else {
        setError(apiErrorMessage(err, action === 'answer' ? t('The answer was not saved. Try again.') : t('The questions could not be dismissed. Try again.')));
      }
    } finally {
      setBusy(null);
    }
  }

  return (
    <form className="ask-question-form" onSubmit={(event: FormEvent) => { event.preventDefault(); void run('answer'); }}>
      {set.questions.map((question, index) => (
        <QuestionField key={index} name={`${id}-${index}`} question={question} draft={drafts[index]} disabled={!!busy} onChange={(draft) => change(index, draft)} />
      ))}
      {error && <div ref={errorRef} tabIndex={-1} className="alert alert-error" role="alert">{error}</div>}
      <div className="cli-perm-actions">
        <button type="submit" className="btn btn-sm btn-primary" disabled={!!busy || !ready}>{busy === 'answer' ? t('Sending...') : t('Send the answer')}</button>
        <button type="button" className="btn btn-sm" disabled={!!busy} onClick={() => void run('dismiss')} title={t('Close these questions without an answer. The executive goes on when you write to it.')}>{t('Dismiss')}</button>
        {total > 1 && <span className="text-dim" role="status">{t('{{done}} of {{total}} questions answered', { done, total })}</span>}
      </div>
    </form>
  );
}

function QuestionTitle({ question }: { question: ConversationQuestion }) {
  return (
    <>
      {question.header && <span className="ask-question-header" data-i18n-skip="true">{question.header}</span>}
      <span className="ask-question-text" data-i18n-skip="true">{question.question}</span>
    </>
  );
}

interface QuestionFieldProps {
  name: string;
  question: ConversationQuestion;
  draft: QuestionDraft;
  disabled: boolean;
  onChange: (draft: QuestionDraft) => void;
}

function QuestionField({ name, question, draft, disabled, onChange }: QuestionFieldProps) {
  const { t } = useLocale();
  const choices = questionChoices(t, question);
  const multiple = isMultiple(question);
  const fieldRef = useRef<HTMLFieldSetElement>(null);
  function clear() {
    onChange({ ...draft, choices: [] });
    fieldRef.current?.querySelector('input')?.focus();
  }
  return (
    <fieldset ref={fieldRef} className="choice-list" disabled={disabled}>
      <legend>
        <QuestionTitle question={question} />
        {choices.length > 0 && <span className="ask-question-hint">{multiple ? t('Choose one or more') : t('Choose one')}</span>}
      </legend>
      {choices.map((choice) => (
        <label key={choice.number} className="choice">
          <input type={multiple ? 'checkbox' : 'radio'} name={name} checked={draft.choices.includes(choice.number)} onChange={() => onChange(pickChoice(question, draft, choice.number))} />
          <span className="choice-name"><span data-i18n-skip="true">{choice.label}</span>{choice.recommended && <> <span className="tag complete">{t('Recommended')}</span></>}</span>
          {' '}
          {choice.detail && <span className="choice-help" data-i18n-skip="true">{choice.detail}</span>}
        </label>
      ))}
      {!multiple && draft.choices.length > 0 && <button type="button" className="btn btn-sm ask-question-clear" onClick={clear}>{t('Clear the choice')}</button>}
      <div className="form-group">
        <label htmlFor={`${name}-text`}>{choices.length > 0 ? t('Other: answer in your own words, or add to your choice') : t('Your answer')}</label>
        <textarea id={`${name}-text`} rows={choices.length > 0 ? 2 : 4} value={draft.text} maxLength={ANSWER_TEXT_LIMIT} onChange={(event) => onChange({ ...draft, text: event.target.value })} />
      </div>
    </fieldset>
  );
}

/** The questions with the chosen answers, or with all their options when nobody answered. */
function QuestionAnswers({ set }: { set: ConversationQuestionSet }) {
  const { t } = useLocale();
  return (
    <dl className="ask-question-answers">
      {set.questions.map((question, index) => {
        const answer = set.answers?.find((entry) => entry.question === index + 1);
        const choices = questionChoices(t, question).filter((choice) => !answer || answer.choices?.includes(choice.number));
        return (
          <div key={index}>
            <dt><QuestionTitle question={question} /></dt>
            <dd className={answer ? undefined : 'text-dim'}>
              {choices.length > 0 && <ul>{choices.map((choice) => <li key={choice.number} data-i18n-skip="true">{choice.label}</li>)}</ul>}
              {answer?.text && <p className="ask-question-said" data-i18n-skip="true">{answer.text}</p>}
            </dd>
          </div>
        );
      })}
    </dl>
  );
}
