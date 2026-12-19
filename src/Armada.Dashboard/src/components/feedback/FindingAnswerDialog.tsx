import { useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, disposeFinding } from 'armada-ai-client';
import type { Finding, FindingDisposition } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { FINDING_DISPOSITION_HELP_TEXT, FINDING_DISPOSITION_TEXT, FINDING_DISPOSITIONS } from '../../lib/feedback';
import DialogShell from '../shared/DialogShell';

/** Answer a finding for whoever it is addressed to. */
export default function FindingAnswerDialog({ finding, onClose, onAnswered }: { finding: Finding; onClose: () => void; onAnswered: () => void }) {
  const { t } = useLocale();
  const id = useId();
  const [disposition, setDisposition] = useState<FindingDisposition | null>(finding.disputeUpheld ? 'Fixed' : null);
  const [reason, setReason] = useState('');
  const [commitHash, setCommitHash] = useState('');
  const [duplicateOf, setDuplicateOf] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  // The server takes nothing else once a manager upheld the finding, and a reason with every answer but Fixed.
  const choices = finding.disputeUpheld ? FINDING_DISPOSITIONS.filter((choice) => choice === 'Fixed') : FINDING_DISPOSITIONS;
  const needsReason = disposition !== null && disposition !== 'Fixed';
  const needsCommit = disposition === 'Fixed' && finding.subjectKind === 'Change';
  const ready = disposition !== null
    && (!needsCommit || !!commitHash.trim())
    && (disposition !== 'Duplicate' || !!duplicateOf.trim())
    && (!needsReason || !!reason.trim());

  async function send(event: FormEvent) {
    event.preventDefault();
    if (!disposition || !ready || busy) return;
    setBusy(true);
    setError('');
    try {
      await disposeFinding(finding.id, { disposition, reason: reason.trim() || null, commitHash: needsCommit ? commitHash.trim() : null, duplicateOfFindingId: disposition === 'Duplicate' ? duplicateOf.trim() : null });
      onAnswered();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={t('Answer this finding')} subtitle={t('You answer for whoever it is addressed to.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form={id} className="btn btn-primary" disabled={busy || !ready}>{busy ? t('Sending...') : t('Send the answer')}</button>
        </>
      )}>
      <form id={id} className="dialog-stack" onSubmit={(event) => void send(event)}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        {finding.disputeUpheld && <p className="alert alert-info" role="note">{t('A manager upheld this finding, so it must be fixed.')}</p>}
        <fieldset className="choice-list" disabled={busy}>
          <legend>{t('What is done about it')}</legend>
          {choices.map((choice) => (
            <label key={choice} className="choice">
              <input type="radio" name={`${id}-choice`} checked={disposition === choice} onChange={() => setDisposition(choice)} />
              <span className="choice-name">{t(FINDING_DISPOSITION_TEXT[choice])}</span>
              <span className="choice-help">{t(FINDING_DISPOSITION_HELP_TEXT[choice])}</span>
            </label>
          ))}
        </fieldset>
        {needsCommit && <div className="form-group"><label htmlFor={`${id}-commit`}>{t('Commit that fixes it')}</label><input id={`${id}-commit`} className="mono" required value={commitHash} onChange={(event) => setCommitHash(event.target.value)} /></div>}
        {disposition === 'Duplicate' && <div className="form-group"><label htmlFor={`${id}-duplicate`}>{t('Id of the finding that says the same')}</label><input id={`${id}-duplicate`} className="mono" required value={duplicateOf} placeholder="fnd_" onChange={(event) => setDuplicateOf(event.target.value)} /></div>}
        <div className="form-group">
          <label htmlFor={`${id}-reason`}>{needsReason ? t('Why') : t('Note (optional)')}</label>
          <textarea id={`${id}-reason`} rows={3} required={needsReason} value={reason} maxLength={8000} onChange={(event) => setReason(event.target.value)} />
        </div>
      </form>
    </DialogShell>
  );
}
