import { Link } from 'react-router-dom';
import type { InsightTable } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { shade, treeOrder } from '../../lib/insightCharts';
import { insightRowHref, insightRowName, insightText } from '../../lib/insights';
import { shadeColor } from './chartParts';

/** The tree of employees. A circle's size is the missions it finished and its shade the first-pass rate; both are written beside it. */
export default function OrganizationHealth({ table, label }: { table: InsightTable; label: string }) {
  const { t } = useLocale();
  const most = Math.max(1, ...table.rows.map((row) => row.values.missionsFinished?.value ?? 0));
  return (
    <div className="insight-chart">
      <ul className="insight-tree" aria-label={label}>
        {treeOrder(table.rows).map(({ row, depth }) => {
          const missions = row.values.missionsFinished;
          const rate = row.values.firstPassRate;
          const radius = 4 + Math.sqrt((missions?.value ?? 0) / most) * 9;
          const step = shade(rate?.value);
          const href = insightRowHref('by_employee', row.key);
          return (
            <li key={row.key} style={{ paddingInlineStart: `calc(${Math.min(depth, 8)} * var(--insight-indent))` }}>
              <svg width="28" height="28" viewBox="0 0 28 28" aria-hidden="true"><circle cx="14" cy="14" r={radius} fill={shadeColor(step)} stroke={step == null ? 'var(--text-dim)' : 'var(--insight-shade-5)'} strokeWidth="1.5" strokeDasharray={step == null ? '3 2' : undefined} /></svg>
              <span className="insight-tree-name">{href ? <Link to={href}>{insightRowName(t, table, row)}</Link> : insightRowName(t, table, row)}</span>
              <span className="insight-tree-numbers">
                {rate && rate.denominator !== 0 && !rate.unavailable ? t('First-pass rate: {{value}}', { value: insightText(t, rate) }) : t('Nothing reviewed')}
                <span className="text-dim"> {missions?.unavailable ? insightText(t, missions) : t('{count, plural, one {# mission} other {# missions}}', { count: missions?.value ?? 0 })}</span>
              </span>
            </li>
          );
        })}
      </ul>
      <p className="text-dim insight-note">
        <span className="insight-ramp" aria-hidden="true">{t('Low rate')} {[1, 2, 3, 4, 5].map((item) => <svg key={item} width="14" height="14"><circle cx="7" cy="7" r="6" fill={shadeColor(item)} /></svg>)} {t('High rate')}</span>
      </p>
    </div>
  );
}
