import type { Wake } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { intervalPoints, intervalText } from '../../lib/standingOrders';

const WIDTH = 600;
const HEIGHT = 140;
const TOP = 12;
const BOTTOM = 12;

interface IntervalChartProps {
  wakes: readonly Wake[];
  min: number;
  max: number;
}

/**
 * How long the order waits between wakes, over its past wakes. The scale is logarithmic, because each quiet wake doubles
 * the wait. The table of wakes holds the same values in words.
 */
export default function IntervalChart({ wakes, min, max }: IntervalChartProps) {
  const { t, formatDateTime } = useLocale();
  const points = intervalPoints(wakes);
  if (points.length < 2) return <p className="text-dim">{t('After two wakes you see here how the wait between them changes.')}</p>;

  const low = Math.max(1, Math.min(min, ...points.map((point) => point.minutes)));
  const high = Math.max(low * 2, max, ...points.map((point) => point.minutes));
  const y = (minutes: number) => TOP + (1 - Math.log(Math.max(low, minutes) / low) / Math.log(high / low)) * (HEIGHT - TOP - BOTTOM);
  const from = Date.parse(points[0].utc);
  const span = Math.max(1, Date.parse(points[points.length - 1].utc) - from);
  const x = (utc: string) => 8 + ((Date.parse(utc) - from) / span) * (WIDTH - 16);
  const path = points.map((point, index) => (index === 0 ? `M${x(point.utc).toFixed(1)},${y(point.minutes).toFixed(1)}` : `H${x(point.utc).toFixed(1)}V${y(point.minutes).toFixed(1)}`)).join('');
  const last = points[points.length - 1];
  const summary = t('The wait went from {{first}} to {{last}} over {{count}} wakes.', { first: intervalText(t, points[0].minutes), last: intervalText(t, last.minutes), count: points.length });

  return (
    <figure className="interval-chart">
      <div className="interval-chart-plot">
        <div className="interval-chart-scale text-dim" aria-hidden="true"><span>{intervalText(t, high)}</span><span>{intervalText(t, low)}</span></div>
        <svg viewBox={`0 0 ${WIDTH} ${HEIGHT}`} preserveAspectRatio="none" role="img" aria-label={summary}>
          <line className="interval-chart-bound" x1={0} x2={WIDTH} y1={y(high)} y2={y(high)} />
          <line className="interval-chart-bound" x1={0} x2={WIDTH} y1={y(low)} y2={y(low)} />
          <path className="interval-chart-line" d={path} fill="none" />
          {points.map((point) => (
            <g key={point.id}>
              <title>{`${formatDateTime(point.utc)}: ${intervalText(t, point.minutes)}${point.outcome ? `, ${t(point.outcome)}` : ''}`}</title>
              <line className={`interval-chart-point wake-${(point.outcome ?? 'open').toLowerCase()}`} x1={x(point.utc)} x2={x(point.utc)} y1={y(point.minutes)} y2={y(point.minutes)} />
            </g>
          ))}
        </svg>
      </div>
      <figcaption className="text-dim"><span>{formatDateTime(points[0].utc)}</span><span>{formatDateTime(last.utc)}</span></figcaption>
      <p className="text-dim">{summary}</p>
    </figure>
  );
}
