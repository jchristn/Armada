import { useState, type FormEvent } from 'react';
import { apiErrorMessage, changePassword, isApiStatus } from 'armada-ai-client';
import DialogShell from '../shared/DialogShell';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { MIN_PASSWORD_LENGTH } from '../../lib/password';

/** Lets the signed-in person, administrator or not, change their own password. */
export default function ChangePasswordDialog({ onClose }: { onClose: () => void }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const [again, setAgain] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  async function save(e: FormEvent) {
    e.preventDefault();
    if (next.length < MIN_PASSWORD_LENGTH) { setError(t('The new password must be at least 8 characters.')); return; }
    if (next !== again) { setError(t('The new passwords do not match.')); return; }
    setError('');
    setBusy(true);
    try {
      await changePassword({ CurrentPassword: current, NewPassword: next });
      pushToast('success', t('Your password is changed, and your other sessions are ended.'));
      onClose();
    } catch (err) {
      setError(isApiStatus(err, 403) ? t('Current password is incorrect.') : apiErrorMessage(err, t('The password could not be saved.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell
      open
      title={t('Change password')}
      subtitle={t('Your other sessions end and have to sign in again. This one and your tokens keep working.')}
      onClose={onClose}
      dismissible={!busy}
      footer={<>
        <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
        <button type="submit" form="change-password" className="btn btn-primary" disabled={busy}>{busy ? t('Saving...') : t('Change password')}</button>
      </>}
    >
      <form id="change-password" className="form-stack" onSubmit={save}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <label className="form-field"><span>{t('Current password')}</span><input type="password" autoComplete="current-password" value={current} onChange={(e) => setCurrent(e.target.value)} required /></label>
        <label className="form-field"><span>{t('New password')}</span><input type="password" autoComplete="new-password" value={next} onChange={(e) => setNext(e.target.value)} required /></label>
        <label className="form-field"><span>{t('Confirm new password')}</span><input type="password" autoComplete="new-password" value={again} onChange={(e) => setAgain(e.target.value)} required /></label>
      </form>
    </DialogShell>
  );
}
