import { useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { localeOptionLabel } from '../../i18n/runtime';
import { ACCOUNT_LANGUAGE_HELP, ACCOUNT_LANGUAGE_LABEL, ACCOUNT_LANGUAGE_NONE, saveAccountLanguage } from '../../lib/accountLanguage';

/** The signed-in person's language, stored on their account. Nothing is shown for a session without a user. */
export default function AccountLanguageField() {
  const { user, refresh } = useAuth();
  const { t, supportedLocales } = useLocale();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const account = user?.user;
  if (!account) return null;

  async function change(locale: string) {
    setBusy(true);
    setError(null);
    try {
      await saveAccountLanguage(account!, locale);
      await refresh();
    } catch (err) {
      setError(err instanceof Error ? err.message : t('Save failed.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="card" style={{ padding: '1rem', marginBottom: '1rem' }}>
      <div className="form-group" style={{ margin: 0 }}>
        <label title={t(ACCOUNT_LANGUAGE_HELP)}>{t(ACCOUNT_LANGUAGE_LABEL)}</label>
        <select aria-label={t(ACCOUNT_LANGUAGE_LABEL)} title={t(ACCOUNT_LANGUAGE_HELP)} value={account.locale ?? ''} disabled={busy} onChange={(e) => void change(e.target.value)}>
          <option value="">{t(ACCOUNT_LANGUAGE_NONE)}</option>
          {supportedLocales.map((item) => <option key={item.code} value={item.code}>{localeOptionLabel(item)}</option>)}
        </select>
        <small className="text-dim">{t(ACCOUNT_LANGUAGE_HELP)}</small>
        {error && <small className="text-danger" role="alert">{error}</small>}
      </div>
    </div>
  );
}
