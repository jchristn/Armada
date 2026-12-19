import { Link } from 'react-router-dom';
import type { InsightValue } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { axisLabel, axisTicks } from '../../lib/insightCharts';
import { insightShort, insightText } from '../../lib/insights';
import { ChartLegend, useChartWidth } from './chartParts';

export interface WhiskerRow {
  key: string;
  /** Already translated. */
  label: string;
  to?: string | null;
  value: InsightValue | undefined;
  /** Drawn as an open dot above the other one. */
  before?: InsightValue;
}

interface DotWhiskersProps {
  rows: readonly WhiskerRow[];
  /** Everybody together, drawn as a band across all rows. */
  overall?: InsightValue;
  /** Already translated. */
  label: string;
}

/** A dot for each value and a line for where the true one most likely lies. Too few cases show their counts and no dot. */
export default function DotWhiskers({ rows, overall, label }: DotWhiskersProps) {
  const { t, locale } = useLocale();
  const { ref, width } = useChartWidth();
  const unit = rows.map((row) => row.value?.unit).find(Boolean) ?? 'Rate';
  const highest = Math.max(0, ...rows.flatMap((row) => [row.value, row.before]).map((value) => value?.upper ?? value?.value ?? 0));
  const ticks = axisTicks(highest, unit);
  const top = ticks[ticks.length - 1];
  const paired = rows.some((row) => row.before);
  const plot = Math.max(width - 16, 60);
  const x = (value: number) => 8 + Math.min(value / top, 1) * plot;
  const mark = (value: InsightValue | undefined, y: number, open: boolean) => value?.value != null && (
    <g>
      {value.lower != null && value.upper != null && <path d={`M${x(value.lower)} ${y}H${x(value.upper)}M${x(value.lower)} ${y - 4}V${y + 4}M${x(value.upper)} ${y - 4}V${y + 4}`} stroke={open ? 'var(--text-dim)' : 'var(--insight-1)'} strokeWidth="2" fill="none" strokeDasharray={open ? '4 3' : undefined} />}
      <circle cx={x(value.value)} cy={y} r="5" fill={open ? 'var(--bg-card)' : 'var(--insight-1)'} stroke={open ? 'var(--text-dim)' : 'var(--bg-card)'} strokeWidth="2" />
    </g>
  );
  const high = paired ? 36 : 20;

  return (
    <div className="insight-chart insight-whiskers" role="group" aria-label={label}>
      {paired && <div className="insight-legend"><span>&#9675; {t('Before')}</span><span>&#9679; {t('After')}</span></div>}
      <div ref={ref}>
        {rows.map((row) => (
          <div key={row.key} className="insight-whisker">
            <div className="insight-whisker-text">
              {row.to ? <Link to={row.to} data-i18n-skip="true">{row.label}</Link> : <span>{row.label}</span>}
              <span className={row.value?.value == null ? 'text-dim' : undefined}>{paired ? <>{insightShort(t, row.before) ?? t('No number')} {'\u2192'} <strong>{insightShort(t, row.value) ?? t('No number')}</strong></> : insightText(t, row.value)}</span>
            </div>
            <svg width={width} height={high} viewBox={`0 0 ${width} ${high}`} role="img" aria-label={`${row.label}: ${row.before ? `${t('Before')} ${insightText(t, row.before)}, ${t('After')} ` : ''}${insightText(t, row.value)}`}>
              {ticks.map((tick) => <line key={tick} x1={x(tick)} x2={x(tick)} y1="0" y2={high} stroke="var(--border)" />)}
              {overall?.lower != null && overall.upper != null && <rect x={x(overall.lower)} width={Math.max(x(overall.upper) - x(overall.lower), 2)} y="0" height={high} fill="var(--text-dim)" opacity="0.14" />}
              {overall?.value != null && <line x1={x(overall.value)} x2={x(overall.value)} y1="0" y2={high} stroke="var(--text-dim)" strokeDasharray="3 3" />}
              {row.before && mark(row.before, 10, true)}
              {mark(row.value, paired ? 26 : 10, false)}
            </svg>
          </div>
        ))}
        <svg width={width} height="16" aria-hidden="true">
          {ticks.map((tick, index) => <text key={tick} x={x(tick)} y="12" fontSize="11" fill="var(--text-dim)" textAnchor={index === 0 ? 'start' : index === ticks.length - 1 ? 'end' : 'middle'}>{axisLabel(tick, unit, locale)}</text>)}
        </svg>
      </div>
      {overall?.value != null && <p className="text-dim insight-note">{t('The dashed line and its band are everybody together: {{value}}.', { value: insightText(t, overall) })}</p>}
      {!paired && rows.some((row) => row.value?.lower != null) && <ChartLegend items={[{ key: 'range', label: t('Where the true value most likely lies'), mark: 'range' }]} />}
    </div>
  );
}
