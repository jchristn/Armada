import { useState, type FormEvent } from 'react';
import { apiErrorMessage, changePassword } from 'armada-ai-client';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';

/**
 * Shown instead of the dashboard after a sign-in with a one-time code to an account that has no password yet. The
 * Admiral lets that session do nothing else until it sets one. Also shown after the first sign-in with the password
 * that Armada made, which may stay: the file that held it is gone, so this is the moment to replace it.
 */
export default function PasswordChangeRequired() {
  const { refresh, logout, generatedPassword, passwordSettled } = useAuth();
  const { t } = useLocale();
  const [next, setNext] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    if (next.length < 8) {
      setError(t('The new password must be at least 8 characters.'));
      return;
    }
    if (next !== confirm) {
      setError(t('The new passwords do not match.'));
      return;
    }
    setBusy(true);
    try {
      await changePassword(generatedPassword ? { CurrentPassword: generatedPassword, NewPassword: next } : { NewPassword: next });
      await refresh();
      passwordSettled();
    } catch (err) {
      setError(apiErrorMessage(err, t('The password could not be saved.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="login-container">
      <div className="login-card">
        <h1>{t('Choose a password')}</h1>
        <p className="password-change-explainer">
          {generatedPassword
            ? t('You signed in with a password that Armada made. It is stored nowhere any more, so nobody can look it up for you. Choose your own now, or keep the one you have written down.')
            : t('This account has no password yet. Choose one to continue. You sign in with it from now on.')}
        </p>
        {error && <div className="login-error" role="alert">{error}</div>}
        <form onSubmit={handleSubmit}>
          <label>
            {t('New password')}
            <input type="password" autoComplete="new-password" value={next} onChange={e => setNext(e.target.value)} required minLength={8} autoFocus />
          </label>
          <label>
            {t('Confirm new password')}
            <input type="password" autoComplete="new-password" title={t('Type the new password again to catch typos.')} value={confirm} onChange={e => setConfirm(e.target.value)} required minLength={8} />
          </label>
          <button type="submit" disabled={busy}>{busy ? t('Saving...') : t('Save')}</button>
        </form>
        <div className="login-actions">
          {generatedPassword && <button type="button" className="link-btn" onClick={passwordSettled}>{t('Keep the password I used')}</button>}
          <button type="button" className="link-btn" onClick={logout} title={t('End this session and return to the sign-in screen without changing anything.')}>{t('Sign out')}</button>
        </div>
      </div>
    </div>
  );
}
