import { useState } from 'react';
import { useLocale } from '../../context/LocaleContext';
import './LoginsPages.css';

interface ApiKeyInputProps {
  id: string;
  value: string;
  onChange: (value: string) => void;
  label?: string;
  disabled?: boolean;
}

/** Write-only API key field: a password input with a reveal toggle. The value is never prefilled from the server. */
export default function ApiKeyInput({ id, value, onChange, label, disabled = false }: ApiKeyInputProps) {
  const { t } = useLocale();
  const [revealed, setRevealed] = useState(false);
  return (
    <div className="login-field">
      <label htmlFor={id}>{label ?? t('API key')}</label>
      <div className="login-secret">
        <input
          id={id}
          type={revealed ? 'text' : 'password'}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          autoComplete="off"
          spellCheck={false}
          disabled={disabled}
          placeholder={t('Paste the key')}
        />
        <button
          type="button"
          className="btn btn-sm"
          onClick={() => setRevealed((r) => !r)}
          aria-pressed={revealed}
          aria-controls={id}
          title={revealed ? t('Hide the key') : t('Show the key while you check it')}
        >
          {revealed ? t('Hide') : t('Show')}
        </button>
      </div>
      <small className="text-dim">{t('Sent once to the login\'s host and written with owner-only access. Armada shows only the last four characters after this.')}</small>
    </div>
  );
}
