import type { InsightTable } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { axisLabel, axisTicks, labelEvery, OTHER_PART, stackOf } from '../../lib/insightCharts';
import { insightPart, insightRowName, insightSentence, insightText } from '../../lib/insights';
import { ChartLegend, useBucketLabel, useChartWidth, usePatterns, useTip } from './chartParts';

interface StackedColumnsProps {
  table: InsightTable;
  measure: string;
  /** Already translated. */
  label: string;
  /** Names of the columns, when they are not points of time. */
  columnName?: (key: string) => string;
  height?: number;
}

const LEFT = 46;
const BOTTOM = 24;
const TOP = 8;

/** Stacked columns over time, or over a few named groups. A day with no number is hatched, never empty. */
export default function StackedColumns({ table, measure, label, columnName, height = 210 }: StackedColumnsProps) {
  const { t, locale } = useLocale();
  const { ref, width } = useChartWidth();
  const { tip, show, hide } = useTip();
  const { defs, fill, noData } = usePatterns();
  const bucketLabel = useBucketLabel();
  const data = stackOf(columnName ? { ...table, rows: table.rows.map((row) => ({ ...row, bucket: row.group, group: row.key, name: null })) } : table, measure);
  const names = new Map(table.rows.filter((row) => row.name).map((row) => [row.group ?? row.key, insightRowName(t, table, row)]));
  const partName = (part: string) => (part === OTHER_PART ? t('Everything else') : names.get(part) ?? insightPart(t, measure, part));
  const unit = table.rows[0]?.values[measure]?.unit ?? 'Count';
  const ticks = axisTicks(data.highest, unit);
  const top = ticks[ticks.length - 1];
  const plot = Math.max(width - LEFT - 4, 60);
  const inner = height - TOP - BOTTOM;
  const step = plot / Math.max(data.points.length, 1);
  const bar = Math.min(24, Math.max(3, step - 3));
  const y = (value: number) => TOP + inner - (value / top) * inner;
  const every = columnName ? 1 : labelEvery(data.points.length, plot, 52);
  const title = (bucket: string) => (columnName ? columnName(bucket) : bucketLabel(bucket));
  const gaps = data.points.some((point) => point.unavailable !== null);

  return (
    <div ref={ref} className="insight-chart">
      <ChartLegend fill={fill} noData={noData} items={[...data.series.map((item) => ({ key: item.key, label: partName(item.key), slot: item.color })), ...(gaps ? [{ key: 'none', label: t('Not counted'), mark: 'noData' as const }] : [])]} />
      <svg width={width} height={height} viewBox={`0 0 ${width} ${height}`} role="img" aria-label={label}>
        {defs(data.series.map((item) => item.color))}
        {ticks.map((tick) => (
          <g key={tick}>
            <line x1={LEFT} x2={LEFT + plot} y1={y(tick)} y2={y(tick)} stroke="var(--border)" />
            <text x={LEFT - 6} y={y(tick) + 4} textAnchor="end" fontSize="11" fill="var(--text-dim)">{axisLabel(tick, unit, locale)}</text>
          </g>
        ))}
        {data.points.map((point, index) => {
          const x = LEFT + step * index + (step - bar) / 2;
          let from = 0;
          const tall = data.series.map((item) => ({ item, amount: item.parts.reduce((sum, part) => sum + (point.parts.get(part)?.value ?? 0), 0) })).filter((segment) => segment.amount > 0);
          return (
            <g key={point.bucket}>
              {point.unavailable !== null && <rect x={LEFT + step * index + 1} y={TOP} width={Math.max(step - 2, 1)} height={inner} fill={noData} />}
              {tall.map(({ item, amount }, order) => {
                const base = y(from);
                from += amount;
                const high = Math.max(base - y(from) - (order === tall.length - 1 ? 0 : 2), 1);
                const round = order === tall.length - 1 ? Math.min(4, high, bar / 2) : 0;
                const head = base - high;
                return <path key={item.key} d={`M${x} ${base}V${head + round}Q${x} ${head} ${x + round} ${head}H${x + bar - round}Q${x + bar} ${head} ${x + bar} ${head + round}V${base}Z`} fill={fill(item.color)} />;
              })}
              {index % every === 0 && <text x={LEFT + step * (index + 0.5)} y={height - 8} textAnchor="middle" fontSize="11" fill="var(--text-dim)">{title(point.bucket)}</text>}
              <rect
                x={LEFT + step * index} y={TOP} width={step} height={inner} fill="transparent" onPointerLeave={hide}
                onPointerMove={(event) => show(event, (
                  <>
                    <div className="token-usage-tooltip-title">{title(point.bucket)}</div>
                    {point.unavailable !== null ? <div>{t('Not counted')}: {insightSentence(t, point.unavailable)}</div>
                      : tall.length === 0 ? <div>{t('Nothing')}</div>
                        : [...data.series].reverse().flatMap((item) => item.parts.filter((part) => (point.parts.get(part)?.value ?? 0) > 0).map((part) => (
                          <div key={part} className="insight-tip-row"><svg width="10" height="10" aria-hidden="true"><rect width="10" height="10" rx="2" fill={fill(item.color)} /></svg><span>{partName(part)}</span><strong>{insightText(t, point.parts.get(part))}</strong></div>
                        )))}
                  </>
                ))}
              />
            </g>
          );
        })}
      </svg>
      {tip}
    </div>
  );
}
