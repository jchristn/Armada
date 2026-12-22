import { useLocale } from '../../context/LocaleContext';

interface CloseButtonProps {
  onClick: () => void;
  /** Already-localized hover text that says what closing does; the accessible name is always "Close". */
  title?: string;
  disabled?: boolean;
  className?: string;
}

/** The X in the upper right of every dialog, viewer and drawer. A dialog has this and no "Close" button with words. */
export default function CloseButton({ onClick, title, disabled, className }: CloseButtonProps) {
  const { t } = useLocale();
  return (
    <button type="button" className={`btn btn-sm dialog-close${className ? ` ${className}` : ''}`} onClick={onClick} disabled={disabled} aria-label={t('Close')} title={title ?? t('Close')}>
      <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" aria-hidden="true"><path d="M18 6 6 18" /><path d="m6 6 12 12" /></svg>
    </button>
  );
}
