import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, listReveals, revealSecret } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Reveal, Secret } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import TokenValueDialog from '../credentials/TokenValueDialog';
import DialogShell from '../shared/DialogShell';

/** How long a revealed value stays on the screen. */
export const SECRET_SECONDS = 30;
const SHOWN = 10;

interface SecretRevealDialogProps {
  secret: Secret;
  userName: (id: string) => string;
  tokenName: (id: string) => string;
  onClose: () => void;
}

/** Ask for a reason, show the value of a secret for thirty seconds, and say who read it before. */
export default function SecretRevealDialog({ secret, userName, tokenName, onClose }: SecretRevealDialogProps) {
  const { t, formatDateTime } = useLocale();
  const [reason, setReason] = useState('');
  const [value, setValue] = useState<string | null>(null);
  const [before, setBefore] = useState<Reveal[] | null>(null);
  const [historyError, setHistoryError] = useState('');
  const [all, setAll] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const close = useCallback(() => { setValue(null); onClose(); }, [onClose]);
  useEffect(() => {
    let active = true;
    listAll(listReveals).then((page) => { if (active) setBefore(page.objects.filter((reveal) => reveal.subjectId === secret.id)); })
      .catch((err: unknown) => { if (active) setHistoryError(apiErrorMessage(err, t('The list could not be loaded.'))); });
    return () => { active = false; };
  }, [secret.id, t]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    try {
      setBusy(true);
      setError('');
      setValue((await revealSecret(secret.id, reason.trim())).value);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The secret could not be shown.')));
    } finally {
      setBusy(false);
    }
  }

  if (value !== null) return <TokenValueDialog title={t('Secret: {{name}}', { name: secret.name })} message={t('Whoever has this value can use it as you can. Share it only over a safe channel.')} value={value} seconds={SECRET_SECONDS} onClose={close} />;
  const rows = all ? before ?? [] : (before ?? []).slice(0, SHOWN);
  return (
    <DialogShell open title={t('Show {{name}}', { name: secret.name })} onClose={onClose} dismissible={!busy}
      subtitle={t('The value is shown for {{seconds}} seconds. Armada records who looked, when and why.', { seconds: SECRET_SECONDS })}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="secret-reveal" className="btn btn-primary" disabled={busy || !reason.trim()}>{t('Show the value')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="secret-reveal" className="form-stack" onSubmit={(event) => void submit(event)}>
        <label className="form-field"><span>{t('Reason')}</span><input type="text" value={reason} onChange={(event) => setReason(event.target.value)} maxLength={1000} required autoFocus disabled={busy} /></label>
      </form>
      <h4>{t('Who read it before')}</h4>
      {historyError ? <p className="text-dim">{historyError}</p> : before === null ? <p className="text-dim">{t('Loading...')}</p> : before.length === 0 ? <p className="text-dim">{t('Nobody has read it.')}</p> : (
        <table className="token-list">
          <thead><tr><th scope="col">{t('Time')}</th><th scope="col">{t('Who')}</th><th scope="col">{t('Reason')}</th></tr></thead>
          <tbody>
            {rows.map((item) => (
              <tr key={item.id}>
                <td>{formatDateTime(item.createdUtc)}</td>
                <td>{item.tokenId ? t('Token {{name}}', { name: tokenName(item.tokenId) }) : userName(item.revealedByUserId)}</td>
                <td>{item.reason || '-'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {before && before.length > SHOWN && !all && <button type="button" className="btn btn-sm" onClick={() => setAll(true)}>{t('Show all {{count}}', { count: before.length })}</button>}
    </DialogShell>
  );
}
