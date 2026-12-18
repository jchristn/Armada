import { useCallback, useState, type FormEvent } from 'react';
import { apiErrorMessage, revealCredential } from 'armada-ai-client';
import type { Credential } from 'armada-ai-client/types/models';
import DialogShell from '../shared/DialogShell';
import TokenValueDialog from './TokenValueDialog';
import { useLocale } from '../../context/LocaleContext';

/** How long a revealed value stays on screen. */
export const REVEAL_SECONDS = 30;

/** Asks why a token is shown again, which the Admiral records, then shows it for a short time. */
export default function RevealDialog({ credential, onClose }: { credential: Credential; onClose: () => void }) {
  const { t } = useLocale();
  const [reason, setReason] = useState('');
  const [value, setValue] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const close = useCallback(() => {
    setValue(null);
    onClose();
  }, [onClose]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError('');
    try {
      setValue((await revealCredential(credential.id, reason.trim())).bearerToken);
    } catch (err) {
      setError(apiErrorMessage(err, t('The token could not be shown.')));
    } finally {
      setBusy(false);
    }
  }

  const name = credential.name || credential.id;
  if (value !== null) {
    return <TokenValueDialog title={`${t('Token')}: ${name}`} message={t('Whoever has this value can act as its owner. Share it only over a safe channel.')} value={value} seconds={REVEAL_SECONDS} onClose={close} />;
  }

  return (
    <DialogShell open title={t('Show token')} subtitle={name} onClose={onClose} dismissible={!busy}>
      <form onSubmit={submit}>
        <p>{t('The Admiral records who looked, when and why. Administrators see the list of reveals.')}</p>
        {error && <div className="alert alert-warning" role="alert">{error}</div>}
        <label>
          {t('Reason')}
          <input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={1000} title={t('Why you need to see this token again. It is kept with the record.')} required autoFocus />
        </label>
        <div className="modal-actions">
          <button type="submit" className="btn btn-primary" disabled={busy || !reason.trim()}>{t('Show token')}</button>
          <button type="button" className="btn" onClick={onClose}>{t('Cancel')}</button>
        </div>
      </form>
    </DialogShell>
  );
}
