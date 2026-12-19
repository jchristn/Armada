import { Link } from 'react-router-dom';
import type { ReactNode } from 'react';
import type { InsightValue } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { insightShort } from '../../lib/insights';
import { useChartWidth } from './chartParts';

export interface BarRow {
  key: string;
  /** Already translated. */
  label: string;
  to?: string | null;
  value: InsightValue | undefined;
  /** Already translated, under the bar. */
  detail?: ReactNode;
}

/** Horizontal bars from one zero, longest first as the API sorts them. Each has its name and its number beside it. */
export default function BarRows({ rows, label, full, missing = [] }: { rows: readonly BarRow[]; label: string; full?: number; missing?: readonly string[] }) {
  const { t } = useLocale();
  const { ref, width } = useChartWidth();
  const highest = full ?? Math.max(0, ...rows.map((row) => row.value?.value ?? 0));
  return (
    <div ref={ref} className="insight-chart insight-bars" role="group" aria-label={label}>
      {rows.map((row) => {
        const part = row.value?.value != null && highest > 0 ? Math.min(row.value.value / highest, 1) * width : null;
        const short = insightShort(t, row.value);
        return (
          <div key={row.key} className="insight-bar">
            <div className="insight-whisker-text">{row.to ? <Link to={row.to}>{row.label}</Link> : <span>{row.label}</span>}<strong>{short ?? <span className="text-dim">{t('No number')}</span>}</strong></div>
            <svg width={width} height="14" viewBox={`0 0 ${width} 14`} role="img" aria-label={`${row.label}: ${short ?? t('No number')}`}>
              <rect width={width} height="14" rx="4" fill="var(--insight-track)" />
              {part != null && part > 0 && <rect width={Math.max(part, 3)} height="14" rx="4" fill="var(--insight-1)" />}
              {row.value?.unavailable && <rect x="0.5" y="0.5" width={width - 1} height="13" rx="4" fill="none" stroke="var(--border)" strokeDasharray="3 3" />}
            </svg>
            {row.detail && <div className="text-dim insight-bar-detail">{row.detail}</div>}
          </div>
        );
      })}
      {missing.map((line) => <p key={line} className="text-dim insight-note">{line}</p>)}
    </div>
  );
}
