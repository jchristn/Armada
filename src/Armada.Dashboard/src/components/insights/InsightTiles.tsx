import type { InsightsReport } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { comparisonOf, INSIGHT_VERDICT_HELP_TEXT, INSIGHT_VERDICT_TEXT, insightShort, insightText } from '../../lib/insights';
import type { InsightWords } from '../../lib/useInsights';

const SIGN: Record<string, string> = { Better: '\u25B2', Worse: '\u25BC' };

/** The headline values of a view, each with its counts and how it stands against the time before. */
export default function InsightTiles({ report, ids, words }: { report: InsightsReport; ids: readonly string[]; words: InsightWords }) {
  const { t } = useLocale();
  return (
    <div className="insight-tiles">
      {ids.filter((id) => report.values[id]).map((id) => {
        const value = report.values[id];
        const compared = comparisonOf(report, id);
        const short = insightShort(t, value);
        const full = insightText(t, value);
        const said = compared && !compared.before.unavailable && compared.verdict !== 'Unavailable';
        return (
          <div key={id} className="insight-tile" title={words.text(id) || undefined}>
            <div className="insight-tile-name">{words.name(id)}</div>
            <div className={short ? 'insight-tile-value' : 'insight-tile-none'}>{short ?? t('No number')}</div>
            {full !== short && <div className="insight-tile-full">{short && full.startsWith(`${short} (`) ? full.slice(short.length + 2, -1) : full}</div>}
            {said && (
              <div className={`insight-tile-before insight-verdict-${compared.verdict.toLowerCase()}`} title={t(INSIGHT_VERDICT_HELP_TEXT[compared.verdict])}>
                {t('Before: {{value}}', { value: insightShort(t, compared.before) ?? t('No number') })}
                {compared.verdict !== 'NotCompared' && <> <strong>{SIGN[compared.verdict] && <span aria-hidden="true">{SIGN[compared.verdict]} </span>}{t(INSIGHT_VERDICT_TEXT[compared.verdict])}</strong></>}
              </div>
            )}
          </div>
        );
      })}
    </div>
  );
}
