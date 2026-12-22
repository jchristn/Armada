import { useId, useState, type FormEvent } from 'react';
import { answerEscalation, apiErrorMessage } from 'armada-ai-client';
import { answeredDetail } from '../../lib/answeredElsewhere';
import type { Escalation } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import SnoozeButton from '../approvals/SnoozeButton';

interface EscalationAnswerFormProps {
  escalation: Escalation;
  /** Id of the question on screen, for screen readers. */
  describedBy?: string;
  /** Offered where the question waits in Needs You. */
  canSnooze?: boolean;
  onAnswered: (escalation: Escalation) => void;
  onSnoozed?: () => void;
  /** Somebody answered it first: the answer was not saved, and the list should read it again. */
  onGone?: () => void;
}

/** Answer a question with one of its options, with words, or with both. */
export default function EscalationAnswerForm({ escalation, describedBy, canSnooze, onAnswered, onSnoozed, onGone }: EscalationAnswerFormProps) {
  const { t } = useLocale();
  const id = useId();
  const [option, setOption] = useState<number | null>(null);
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [gone, setGone] = useState('');
  const hasOptions = escalation.options.length > 0;
  const ready = option !== null || !!text.trim();

  async function answer(event: FormEvent) {
    event.preventDefault();
    if (!ready || busy) return;
    setBusy(true);
    setError('');
    try {
      onAnswered(await answerEscalation(escalation.id, { option, answer: text.trim() || null }));
    } catch (err: unknown) {
      // Answered first by somebody else, or on another device: nothing is left to answer here.
      if (answeredDetail(err)) {
        setGone(apiErrorMessage(err, t('The answer was not saved. Try again.')));
        onGone?.();
        return;
      }
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
    } finally {
      setBusy(false);
    }
  }

  if (gone) return <p className="alert alert-info" role="status">{gone}</p>;

  return (
    <form onSubmit={(event) => void answer(event)} aria-describedby={describedBy}>
      {hasOptions && (
        <fieldset className="choice-list" disabled={busy}>
          <legend>{t('Choose an answer')}</legend>
          {escalation.options.map((choice, index) => (
            <label key={index} className="choice">
              <input type="radio" name={id} checked={option === index + 1} onChange={() => setOption(index + 1)} />
              <span className="choice-name">{index + 1}. {choice.label}{escalation.recommendation === index + 1 && <span className="tag complete">{t('Recommended')}</span>}</span>
              {choice.detail && <span className="choice-help">{choice.detail}</span>}
            </label>
          ))}
        </fieldset>
      )}
      <div className="form-group">
        <label htmlFor={`${id}-text`}>{hasOptions ? t('Say more, or answer something else (optional)') : t('Your answer')}</label>
        <textarea id={`${id}-text`} rows={hasOptions ? 2 : 4} value={text} maxLength={8000} disabled={busy} onChange={(event) => setText(event.target.value)} />
      </div>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="cli-perm-actions">
        <button type="submit" className="btn btn-sm btn-primary" disabled={busy || !ready}>{busy ? t('Sending...') : t('Send the answer')}</button>
        {option !== null && <button type="button" className="btn btn-sm" disabled={busy} onClick={() => setOption(null)}>{t('Clear the choice')}</button>}
        {canSnooze && <SnoozeButton itemId={escalation.id} describedBy={describedBy} disabled={busy} onSnoozed={onSnoozed} />}
      </div>
    </form>
  );
}
