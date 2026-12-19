import { useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, reopenFinding, verifyFinding } from 'armada-ai-client';
import type { Finding } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';

/** Accept the answer to a finding, or say what is still wrong. */
export default function FindingCheckDialog({ finding, accept, onClose, onChecked }: { finding: Finding; accept: boolean; onClose: () => void; onChecked: () => void }) {
  const { t } = useLocale();
  const id = useId();
  const [evidence, setEvidence] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const ready = accept || !!evidence.trim();

  async function send(event: FormEvent) {
    event.preventDefault();
    if (!ready || busy) return;
    setBusy(true);
    setError('');
    try {
      await (accept ? verifyFinding(finding.id, { evidence: evidence.trim() || null }) : reopenFinding(finding.id, { evidence: evidence.trim() }));
      onChecked();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The answer was not saved. Try again.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={accept ? t('Accept the answer?') : t('What is still wrong?')} onClose={onClose} dismissible={!busy}
      subtitle={accept ? t('The finding is settled.') : finding.disposition === 'Fixed' ? t('It goes back to whoever made the work.') : t('It becomes a dispute, and their manager or a person decides.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form={id} className="btn btn-primary" disabled={busy || !ready}>{busy ? t('Sending...') : accept ? t('Accept') : t('Send it back')}</button>
        </>
      )}>
      <form id={id} className="dialog-stack" onSubmit={(event) => void send(event)}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <div className="form-group">
          <label htmlFor={`${id}-evidence`}>{accept ? t('What you checked (optional)') : t('What shows that it is still wrong')}</label>
          <textarea id={`${id}-evidence`} rows={4} value={evidence} required={!accept} maxLength={8000} onChange={(event) => setEvidence(event.target.value)} />
        </div>
      </form>
    </DialogShell>
  );
}
