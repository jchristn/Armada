import type { InsightTable, InsightValue } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { axisLabel, axisTicks, labelEvery } from '../../lib/insightCharts';
import { insightText, NOTHING_TIMED } from '../../lib/insights';
import { ChartLegend, useBucketLabel, useChartWidth, usePatterns, useTip, type LegendItem } from './chartParts';

export interface TrendPanel {
  measure: string;
  /** Already translated. */
  label: string;
  form: 'line' | 'columns';
}

interface TrendPanelsProps {
  table: InsightTable;
  panels: readonly TrendPanel[];
  /** Already translated. */
  label: string;
  panelHeight?: number;
}

const LEFT = 46;
const HEAD = 22;
const GAP = 14;

/**
 * Measures over the same days, each with a scale of its own in a panel of its own. Two scales in one plot would suggest a link
 * that is not there. A line stops where there is no number; a day with too few cases is an open dot with its counts in the tooltip.
 */
export default function TrendPanels({ table, panels, label, panelHeight = 84 }: TrendPanelsProps) {
  const { t, locale } = useLocale();
  const { ref, width } = useChartWidth();
  const { tip, show, hide } = useTip();
  const { defs, noData } = usePatterns();
  const bucketLabel = useBucketLabel();
  const rows = table.rows;
  const plot = Math.max(width - LEFT - 8, 60);
  const step = plot / Math.max(rows.length, 1);
  const block = HEAD + panelHeight + GAP;
  const height = block * panels.length + 14;
  const every = labelEvery(rows.length, plot, 52);
  // A day on which nothing had a time is a gap. A day that was not counted is hatched.
  const uncounted = (value: InsightValue | undefined) => !!value?.unavailable && value.unavailableReason !== NOTHING_TIMED;
  const all = panels.flatMap((panel) => rows.map((row) => row.values[panel.measure])).filter((value): value is InsightValue => !!value);
  const legend: LegendItem[] = [
    ...(panels.some((panel) => panel.form === 'line' && rows.some((row) => row.values[panel.measure]?.lower != null)) ? [{ key: 'range', label: t('Where the true value most likely lies'), mark: 'range' as const }] : []),
    ...(all.some((value) => value.withheld) ? [{ key: 'few', label: t('Too few cases for a rate'), mark: 'few' as const }] : []),
    ...(all.some(uncounted) ? [{ key: 'none', label: t('Not counted'), mark: 'noData' as const }] : []),
  ];

  return (
    <div ref={ref} className="insight-chart">
      <svg width={width} height={height} viewBox={`0 0 ${width} ${height}`} role="img" aria-label={label}>
        {defs([])}
        {panels.map((panel, index) => {
          const values = rows.map((row) => row.values[panel.measure]);
          const unit = values.find(Boolean)?.unit ?? 'Count';
          const highest = Math.max(0, ...values.map((value) => value?.value ?? 0));
          // A wide interval does not press the line flat: above twice the highest value it is cut off.
          const ticks = axisTicks(Math.max(highest, Math.min(2 * highest, Math.max(0, ...values.map((value) => value?.upper ?? 0)))), unit);
          const top = ticks[ticks.length - 1];
          const start = block * index + HEAD;
          const y = (value: number) => start + panelHeight - Math.min(value / top, 1) * panelHeight;
          const x = (at: number) => LEFT + step * (at + 0.5);
          const bar = Math.min(24, Math.max(3, step - 3));
          let line = '';
          values.forEach((value, at) => { if (value?.value != null) line += `${values[at - 1]?.value != null ? 'L' : 'M'}${x(at)} ${y(value.value)}`; });
          return (
            <g key={panel.measure}>
              <text x={0} y={start - 9} fontSize="12" fontWeight="600" fill="var(--text)">{panel.label}</text>
              {ticks.filter((_, at) => at === 0 || at === ticks.length - 1 || ticks.length < 4 || at % 2 === 0).map((tick) => (
                <g key={tick}>
                  <line x1={LEFT} x2={LEFT + plot} y1={y(tick)} y2={y(tick)} stroke="var(--border)" />
                  <text x={LEFT - 6} y={y(tick) + 4} textAnchor="end" fontSize="11" fill="var(--text-dim)">{axisLabel(tick, unit, locale)}</text>
                </g>
              ))}
              {values.map((value, at) => (uncounted(value) ? <rect key={at} x={LEFT + step * at} y={start} width={step} height={panelHeight} fill={noData} /> : null))}
              {panel.form === 'line' && values.map((value, at) => (value?.lower != null && value.upper != null ? <path key={at} d={`M${x(at)} ${y(value.lower)}V${y(value.upper)}`} stroke="var(--insight-1)" strokeWidth={Math.min(6, step * 0.5)} opacity="0.22" /> : null))}
              {panel.form === 'line' && <path d={line} fill="none" stroke="var(--insight-1)" strokeWidth="2" strokeLinejoin="round" />}
              {values.map((value, at) => {
                if (value?.withheld) return <circle key={at} cx={x(at)} cy={start + panelHeight - 5} r="3.5" fill="none" stroke="var(--text-dim)" strokeDasharray="2 2" />;
                if (value?.value == null) return null;
                if (panel.form === 'line') return <circle key={at} cx={x(at)} cy={y(value.value)} r={step < 9 ? 2.5 : 4} fill="var(--insight-1)" stroke={step < 9 ? 'none' : 'var(--bg-card)'} strokeWidth="1.5" />;
                const head = y(value.value);
                const round = Math.min(4, start + panelHeight - head, bar / 2);
                return value.value > 0 ? <path key={at} d={`M${x(at) - bar / 2} ${start + panelHeight}V${head + round}q0 ${-round} ${round} ${-round}h${bar - 2 * round}q${round} 0 ${round} ${round}V${start + panelHeight}Z`} fill="var(--insight-1)" /> : null;
              })}
            </g>
          );
        })}
        {rows.map((row, at) => (
          <g key={row.key}>
            {at % every === 0 && <text x={LEFT + step * (at + 0.5)} y={height - 4} textAnchor="middle" fontSize="11" fill="var(--text-dim)">{bucketLabel(row.bucket ?? row.key)}</text>}
            <rect
              className="insight-hit" x={LEFT + step * at} y={HEAD} width={step} height={height - HEAD - 16} onPointerLeave={hide}
              onPointerMove={(event) => show(event, (
                <>
                  <div className="token-usage-tooltip-title">{bucketLabel(row.bucket ?? row.key)}</div>
                  {panels.map((panel) => <div key={panel.measure} className="insight-tip-row"><span>{panel.label}</span><strong>{insightText(t, row.values[panel.measure])}</strong></div>)}
                </>
              ))}
            />
          </g>
        ))}
      </svg>
      {legend.length > 0 && <ChartLegend items={legend} noData={noData} />}
      {tip}
    </div>
  );
}
