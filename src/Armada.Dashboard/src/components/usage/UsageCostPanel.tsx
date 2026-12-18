import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import { formatTokens } from '../../lib/tokenUsage';
import { API_EQUIVALENT_LABEL, API_EQUIVALENT_TOOLTIP, coveragePercent, formatCost } from '../../lib/usageCost';
import type { TokenUsageModelBreakdown, TokenUsageSummaryResult, UsageCost } from 'armada-ai-client/types/models';

interface UsageCostPanelProps {
  data: TokenUsageSummaryResult | null;
  /** Model rows as the page draws them (the top models plus the "(other)" aggregate). */
  modelRows: TokenUsageModelBreakdown[];
  /** Model key of the "(other)" aggregate, shown with its own label. */
  otherKey: string;
}

/** Cost cell: the amount, or a dim "Not priced" when nothing in the row could be priced. */
function CostCell({ cost }: { cost: UsageCost | null | undefined }) {
  const { t } = useLocale();
  const text = formatCost(cost);
  if (!text) return <span className="text-dim">{t('Not priced')}</span>;
  return (
    <span>
      {text}
      {cost?.partial && <span className="usage-chart-flag" title={t('Some of this usage could not be priced, so the cost is a lower bound.')}>{t('Partial')}</span>}
    </span>
  );
}

/**
 * Cost of the token usage window by provider and by model (Weathertop pricing on), or a short note pointing admins to
 * the setting (pricing off). The amounts come from the server, which prices every record locally at the rate in effect
 * on its day; a harness-reported USD cost wins over the estimate.
 */
export default function UsageCostPanel({ data, modelRows, otherKey }: UsageCostPanelProps) {
  const { t, formatDateTime } = useLocale();
  if (!data) return null;

  if (!data.pricing || !data.cost) {
    return (
      <p className="text-dim usage-cost-off" data-testid="usage-cost-off">
        {t('Cost is not shown. An administrator can turn on Weathertop pricing in Server settings to show the API-equivalent cost of this usage.')}{' '}
        <Link to="/server" title={t('Open Server settings, where the Weathertop section turns pricing on.')}>{t('Server settings')}</Link>
      </p>
    );
  }

  const pricing = data.pricing;
  const cost = data.cost;
  const waiting = !pricing.retrievedUtc;
  const providers = data.costByProvider ?? [];
  const unpriced = cost.unpricedModels ?? [];

  return (
    <section className="usage-cost-panel token-usage-chart-card" aria-labelledby="usage-cost-title">
      <div className="usage-cost-head">
        <h3 id="usage-cost-title" title={t(API_EQUIVALENT_TOOLTIP)}>{t(API_EQUIVALENT_LABEL)}</h3>
        <span className="text-dim usage-cost-attribution">
          {t('Prices from')}{' '}
          <a href={pricing.sourceUrl} target="_blank" rel="noreferrer noopener" title={t('Weathertop publishes AI provider rate cards. Armada fetches the rate cards and computes cost locally; usage is never sent to Weathertop.')}>Weathertop</a>
          {pricing.retrievedUtc && <>{' '}{t('refreshed {{time}}', { time: formatDateTime(pricing.retrievedUtc) })}</>}
          {pricing.state === 'Stale' && <span className="usage-chart-flag" title={t('The last refresh failed, so the previous rates are still in use.')}>{t('Stale')}</span>}
        </span>
      </div>

      {waiting ? (
        <p className="text-dim">{t('Waiting for Weathertop rates. Cost appears after the first refresh.')}</p>
      ) : (
        <>
          {cost.basis === 'Mixed' && <p className="text-dim usage-cost-basis">{t('Records whose harness reported a USD cost use that cost; the rest are estimated from published rates.')}</p>}
          {cost.basis === 'Reported' && <p className="text-dim usage-cost-basis">{t('Every priced record uses the USD cost its harness reported.')}</p>}
          {cost.partial && (
            <p className="usage-coverage-warning" role="status">
              {t('Partial: {{percent}}% of tokens could be priced. The total leaves out the rest rather than guessing.', { percent: coveragePercent(cost) })}
              {unpriced.length > 0 && <> {t('Not priced: {{models}}', { models: unpriced.join(', ') })}</>}
            </p>
          )}
          <div className="usage-cost-tables">
            <table className="data-table usage-cost-table" aria-label={t('Cost by provider')}>
              <caption>{t('Cost by provider')}</caption>
              <thead><tr><th scope="col">{t('Provider')}</th><th scope="col" className="usage-num">{t('Tokens')}</th><th scope="col" className="usage-num">{t('Cost')}</th></tr></thead>
              <tbody>
                {providers.map(row => (
                  <tr key={row.provider}>
                    <td>{row.provider === 'unknown' ? t('Unknown provider') : row.provider}</td>
                    <td className="usage-num">{formatTokens(row.totalTokens)}</td>
                    <td className="usage-num"><CostCell cost={row.cost} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <table className="data-table usage-cost-table" aria-label={t('Cost by model')}>
              <caption>{t('Cost by model')}</caption>
              <thead><tr><th scope="col">{t('Model')}</th><th scope="col" className="usage-num">{t('Tokens')}</th><th scope="col" className="usage-num">{t('Cost')}</th></tr></thead>
              <tbody>
                {modelRows.map(row => (
                  <tr key={row.model}>
                    <td>{row.model === otherKey ? t('Other models') : row.model}</td>
                    <td className="usage-num">{formatTokens(row.totalTokens)}</td>
                    <td className="usage-num"><CostCell cost={row.cost} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  );
}
