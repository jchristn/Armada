import { useLocale } from '../../context/LocaleContext';
import { grafanaUrl, prometheusUrl, tempoUrl } from '../../lib/observability';

/** Links to the bundled operations tools; deployments can override browser-facing endpoints at build time. */
export default function UsageObservabilityCard() {
  const { t } = useLocale();
  return (
    <section className="card usage-observability" aria-label={t('External services')}>
      <h3>{t('External services')}</h3>
      <p className="text-dim">{t('Operational metrics, traces and logs for the bundled observability stack. Sign in with your configured Grafana credentials.')}</p>
      <div className="usage-observability-links">
        <a href={`${grafanaUrl()}/d/armada-usage`} target="_blank" rel="noopener noreferrer">{t('Usage operations')} (Grafana)</a>
        <a href={`${grafanaUrl()}/d/armada-captain-selection`} target="_blank" rel="noopener noreferrer">{t('Captain Selection')} (Grafana)</a>
        <a href={prometheusUrl()} target="_blank" rel="noopener noreferrer">Prometheus</a>
        <a href={tempoUrl()} target="_blank" rel="noopener noreferrer">Tempo</a>
      </div>
    </section>
  );
}
