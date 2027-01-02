import { useEffect, useId, useLayoutEffect, useRef, useState, type FocusEvent, type FormEvent, type MouseEvent, type Ref } from 'react';
import { answerConversationQuestions, apiErrorMessage, dismissConversationQuestions } from 'armada-ai-client';
import type { ConversationMessage, ConversationQuestion, ConversationQuestionAnswerResult, ConversationQuestionSet } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import {
  ANSWER_TEXT_LIMIT, answersOf, backStep, canGoOn, isLastStep, isMultiple, isOpenSet, isQuestionClosedError, nextStep, pickChoice, questionChoices, questionOutcome, QUESTION_STATE_TEXT,
  readQuestionSet, restoreQuestions, startStep,
  type QuestionDraft, type QuestionProgress,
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

// What is filled in, and the question the person is at, are kept for this tab, because the card goes away with its page of messages and on a reload.
const DRAFT_KEY = 'armada_ask_questions:';

function readDraft(setId: string): unknown {
  try { return JSON.parse(sessionStorage.getItem(DRAFT_KEY + setId) ?? 'null'); } catch { return null; }
}

function storeDraft(setId: string, progress: QuestionProgress | null) {
  try {
    if (progress) sessionStorage.setItem(DRAFT_KEY + setId, JSON.stringify(progress));
    else sessionStorage.removeItem(DRAFT_KEY + setId);
  } catch { /* storage unavailable: the card itself still holds it */ }
}

/** The questions an executive asks in a conversation: one at a time while they wait, then what was answered. */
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
  const [progress, setProgress] = useState(() => restoreQuestions(set, readDraft(set.id)));
  const [busy, setBusy] = useState<'answer' | 'dismiss' | null>(null);
  const [error, setError] = useState('');
  const errorRef = useRef<HTMLDivElement>(null);
  const fieldRef = useRef<HTMLFieldSetElement>(null);
  const { drafts, step } = progress;
  const shownStepRef = useRef(step);
  const total = set.questions.length;
  const last = isLastStep(set, step);
  const ready = canGoOn(set, drafts, step);

  // The button that had the focus was disabled meanwhile.
  useEffect(() => { if (error) errorRef.current?.focus(); }, [error]);

  // Go on at the new question. The card itself takes no focus when it appears.
  useLayoutEffect(() => {
    if (shownStepRef.current === step) return;
    shownStepRef.current = step;
    fieldRef.current?.focus();
  }, [step]);

  function keep(next: QuestionProgress) {
    setProgress(next);
    storeDraft(set.id, next);
  }

  function change(draft: QuestionDraft) {
    keep({ drafts: drafts.map((other, index) => (index === step - 1 ? draft : other)), step });
  }

  function goTo(next: number) {
    if (busy || next === step) return;
    setError('');
    keep({ drafts, step: next });
  }

  function submit(event: FormEvent) {
    event.preventDefault();
    if (last) void run('answer');
    else goTo(nextStep(set, drafts, step));
  }

  // Send takes the place of Next, so the second click of a double click on Next would send answers nobody looked at again.
  function onSubmitClick(event: MouseEvent) {
    if (last && total > 1 && event.detail > 1) event.preventDefault();
  }

  async function run(action: 'answer' | 'dismiss') {
    if (busy || (action === 'answer' && !(last && ready))) return;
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
    <form className="ask-question-form" onSubmit={submit}>
      <QuestionField
        key={step}
        fieldRef={fieldRef}
        name={`${id}-${step}`}
        question={set.questions[step - 1]}
        position={total > 1 ? t('Question {{number}} of {{total}}', { number: step, total }) : null}
        draft={drafts[step - 1]}
        disabled={!!busy}
        onChange={change}
      />
      {error && <div ref={errorRef} tabIndex={-1} className="alert alert-error" role="alert">{error}</div>}
      <div className="cli-perm-actions">
        {/* First and never hidden, so that no other button comes under the pointer when the question changes. */}
        {total > 1 && <button type="button" className="btn btn-sm" disabled={!!busy || step === startStep()} onClick={() => goTo(backStep(set, step))}>{t('Back')}</button>}
        <button type="submit" className="btn btn-sm btn-primary" disabled={!!busy || !ready} onClick={onSubmitClick}>{busy === 'answer' ? t('Sending...') : last ? t('Send the answer') : t('Next')}</button>
        <button type="button" className="btn btn-sm" disabled={!!busy} onClick={() => void run('dismiss')} title={t('Close these questions without an answer. The executive goes on when you write to it.')}>{t('Dismiss')}</button>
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
  fieldRef: Ref<HTMLFieldSetElement>;
  name: string;
  question: ConversationQuestion;
  /** Where the question is in its set. It is part of the name of the field. Null when it is the only one. */
  position: string | null;
  draft: QuestionDraft;
  disabled: boolean;
  onChange: (draft: QuestionDraft) => void;
}

function QuestionField({ fieldRef, name, question, position, draft, disabled, onChange }: QuestionFieldProps) {
  const { t } = useLocale();
  const choices = questionChoices(t, question);
  const multiple = isMultiple(question);
  function clear(event: MouseEvent<HTMLButtonElement>) {
    onChange({ ...draft, choices: [] });
    event.currentTarget.closest('fieldset')?.querySelector('input')?.focus();
  }
  return (
    <fieldset ref={fieldRef} tabIndex={-1} className="choice-list" disabled={disabled}>
      <legend>
        {position && <><span className="ask-question-position">{position}</span>{' '}</>}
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
