import { useLocale } from '../../context/LocaleContext';

interface LanguageSelectorProps {
  className?: string;
  compact?: boolean;
  showLabel?: boolean;
}

export default function LanguageSelector({
  className = '',
  compact = false,
  showLabel = false,
}: LanguageSelectorProps) {
  const { locale, setLocale, supportedLocales, t } = useLocale();
  const wrapClassName = [
    'locale-select-wrap',
    compact ? 'compact' : '',
    showLabel ? 'with-label' : '',
    className,
  ].filter(Boolean).join(' ');

  return (
    <label className={wrapClassName} title={t('Language of the dashboard. Applies right away and is remembered in this browser; it does not change what captains write.')}>
      {showLabel && <span className="locale-select-label">{t('Language')}</span>}
      <select
        className="locale-select"
        value={locale}
        onChange={(e) => setLocale(e.target.value)}
        aria-label={t('Language')}
        title={t('Language of the dashboard. Applies right away and is remembered in this browser; it does not change what captains write.')}
      >
        {supportedLocales.map((item) => (
          <option key={item.code} value={item.code}>
            {item.nativeLabel}
          </option>
        ))}
      </select>
    </label>
  );
}
