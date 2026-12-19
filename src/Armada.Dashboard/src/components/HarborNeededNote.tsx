import { useLocale } from '../context/LocaleContext';

/** Setup on a hosted server: agents run on the user's own computer, and none is connected yet. */
export default function HarborNeededNote({ portalUrl }: { portalUrl: string | null }) {
  const { t } = useLocale();
  return (
    <div className="wizard-result wizard-result-info" role="status">
      <strong>{t('Connect your computer first.')}</strong>{' '}
      {t('This server runs agents on your own computer, through an app named Harbor. None is connected yet, so no agent can answer. Install Harbor and pair it with your account; this note then goes away.')}{' '}
      {portalUrl && <a href={`${portalUrl.replace(/\/+$/, '')}/getting-started`} target="_blank" rel="noreferrer">{t('How to connect your computer')}</a>}
    </div>
  );
}
