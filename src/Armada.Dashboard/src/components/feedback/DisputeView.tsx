import { useId, useState, type FormEvent, type ReactNode } from 'react';
import { apiErrorMessage, decideDispute } from 'armada-ai-client';
import { answeredDetail } from '../../lib/answeredElsewhere';
import type { Dispute, DisputeDecision, DisputePosition } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DISPUTE_CHOICES, disputeDecisionText } from '../../lib/feedback';
import SnoozeButton from '../approvals/SnoozeButton';
import Actor, { useActorNames, type ActorNames } from './Actor';

function Side({ role, position, names }: { role: string; position: DisputePosition; names: ActorNames }) {
  const { t } = useLocale();
  return (
    <section className="dispute-side" aria-label={role}>
      <span className="dispute-side-role">{role}</span>
      <h3><Actor employeeId={position.employeeId} names={names} empty={t('A person')} /></h3>
      <p className="feedback-text">{position.text || t('Gave no reason.')}</p>
      {position.evidence && <details className="ask-confirm-details"><summary>{t('What it points to')}</summary><pre className="feedback-text is-code">{position.evidence}</pre></details>}
    </section>
  );
}

interface DisputeViewProps {
  dispute: Dispute;
  /** Offered where the dispute waits in Needs You. */
  canSnooze?: boolean;
  onDecided: (dispute: Dispute) => void;
  onSnoozed?: () => void;
  /** Somebody decided it first: the decision was not saved, and the list should read it again. */
  onGone?: () => void;
  /** More about it, between the two sides and the decision. */
  children?: ReactNode;
}

/** Both positions side by side, and below them the decision: the one that was taken, or the way to take it. */
export default function DisputeView({ dispute, canSnooze, onDecided, onSnoozed, onGone, children }: DisputeViewProps) {
  const { t, formatDateTime } = useLocale();
  const id = useId();
  const names = useActorNames([dispute.author.employeeId, dispute.addressee.employeeId, dispute.holderEmployeeId, dispute.decidedByEmployeeId]);
  const [decision, setDecision] = useState<DisputeDecision | null>(null);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [gone, setGone] = useState('');
  const ready = decision !== null && !!reason.trim();

  async function decide(event: FormEvent) {
    event.preventDefault();
    if (!decision || !ready || busy) return;
    setBusy(true);
    setError('');
    try {
      onDecided(await decideDispute(dispute.id, { decision, reason: reason.trim() }));
    } catch (err: unknown) {
      // Decided first by somebody else, or on another device: nothing is left to decide here.
      if (answeredDetail(err)) {
        setGone(apiErrorMessage(err, t('The decision was not saved. Try again.')));
        onGone?.();
        return;
      }
      setError(apiErrorMessage(err, t('The decision was not saved. Try again.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <div className="dispute-sides">
        <Side role={t('Raised the finding')} position={dispute.author} names={names} />
        <Side role={t('Does not agree')} position={dispute.addressee} names={names} />
      </div>
      {children}
      {dispute.state === 'Decided' && (
        <div className="dispute-decision" role="status">
          <strong>{t('Decision: {{decision}}', { decision: t(disputeDecisionText(dispute.decision) ?? 'Decided') })}</strong>
          <p className="feedback-text">{dispute.decisionReason}</p>
          <span className="text-dim">{t('Decided by')} <Actor employeeId={dispute.decidedByEmployeeId} userId={dispute.decidedByUserId} names={names} />{dispute.decidedUtc && `, ${formatDateTime(dispute.decidedUtc)}`}</span>
        </div>
      )}
      {dispute.state === 'Cancelled' && <p className="text-dim">{t('It was settled without a decision.')}</p>}
      {gone && <p className="alert alert-info" role="status">{gone}</p>}
      {dispute.state === 'Open' && !gone && (
        <form className="dispute-decision" onSubmit={(event) => void decide(event)}>
          {dispute.holderEmployeeId && <p className="text-dim">{t('It waits for')} <Actor employeeId={dispute.holderEmployeeId} names={names} />. {t('You can decide first.')}</p>}
          <fieldset className="choice-list" disabled={busy}>
            <legend>{t('Your decision counts for both, and it is final')}</legend>
            {DISPUTE_CHOICES.map((choice) => (
              <label key={choice.decision} className="choice">
                <input type="radio" name={id} checked={decision === choice.decision} onChange={() => setDecision(choice.decision)} />
                <span className="choice-name">{t(choice.label)}</span>
                <span className="choice-help">{t(choice.help)}</span>
              </label>
            ))}
          </fieldset>
          <div className="form-group">
            <label htmlFor={`${id}-reason`}>{t('Why? Both read this.')}</label>
            <textarea id={`${id}-reason`} rows={2} required value={reason} maxLength={8000} disabled={busy} onChange={(event) => setReason(event.target.value)} />
          </div>
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <div className="cli-perm-actions">
            <button type="submit" className="btn btn-sm btn-primary" disabled={busy || !ready}>{busy ? t('Sending...') : t('Decide')}</button>
            {canSnooze && <SnoozeButton itemId={dispute.id} disabled={busy} onSnoozed={onSnoozed} />}
          </div>
        </form>
      )}
    </>
  );
}
