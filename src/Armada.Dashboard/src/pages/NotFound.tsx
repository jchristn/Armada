import { Link } from 'react-router-dom';
import PageHeader from '../components/shared/PageHeader';
import { NAVIGATION_MAP_URL } from '../lib/navTargets';
import { useLocale } from '../context/LocaleContext';

/** Unknown or retired deep links always have a visible recovery path inside the dashboard shell. */
export default function NotFound() {
  const { t } = useLocale();
  return (
    <section>
      <PageHeader title={t('Page not found')} subtitle={t('This page does not exist or has moved. Choose a destination from the navigation or return to the dashboard.')} />
      <p>{t('Armada 2.0.0 dropped the addresses that 1.2.0 had replaced. The navigation map lists every page and where the old ones went.')}</p>
      <div className="inline-actions">
        <Link className="btn btn-primary" to="/">{t('Return to Dashboard')}</Link>
        <a className="btn" href={NAVIGATION_MAP_URL} target="_blank" rel="noreferrer">{t('Open the navigation map')}</a>
      </div>
    </section>
  );
}
