import { useEffect, useState } from 'react';
import DialogShell from '../shared/DialogShell';
import { copyToClipboard } from '../shared/CopyButton';
import { useLocale } from '../../context/LocaleContext';

interface TokenValueDialogProps {
  /** Already-localized title. */
  title: string;
  /** Already-localized explanation. */
  message: string;
  /** The token or code. Held by the caller only while the dialog is open. */
  value: string;
  /** Close by itself after this many seconds. */
  seconds?: number;
  onClose: () => void;
}

/** Shows the value of a token or code, offers a copy, and keeps it nowhere. */
export default function TokenValueDialog({ title, message, value, seconds, onClose }: TokenValueDialogProps) {
  const { t } = useLocale();
  const [copyState, setCopyState] = useState<'idle' | 'copied' | 'failed'>('idle');
  const [left, setLeft] = useState(seconds ?? 0);

  useEffect(() => {
    if (!seconds) return undefined;
    if (left <= 0) {
      onClose();
      return undefined;
    }
    const timer = setTimeout(() => setLeft(left - 1), 1000);
    return () => clearTimeout(timer);
  }, [left, seconds, onClose]);

  return (
    <DialogShell
      open
      title={title}
      onClose={onClose}
      dismissible={false}
      footer={<button type="button" className="btn btn-primary" onClick={onClose}>{t('Done')}</button>}
    >
      <p>{message}</p>
      <div className="token-value">
        <input type="text" className="mono" value={value} readOnly aria-label={title} autoComplete="off" spellCheck={false} onFocus={(e) => e.currentTarget.select()} />
        <button
          type="button"
          className="btn btn-sm"
          onClick={() => { copyToClipboard(value).then(() => setCopyState('copied')).catch(() => setCopyState('failed')); }}
        >
          {copyState === 'copied' ? t('Copied!') : t('Copy')}
        </button>
      </div>
      {copyState === 'failed' && <p className="text-dim" role="status">{t('Copy failed. Select the value and copy it manually.')}</p>}
      {seconds ? <p className="text-dim">{t('Hidden again in {{seconds}} seconds.', { seconds: left })}</p> : null}
    </DialogShell>
  );
}
