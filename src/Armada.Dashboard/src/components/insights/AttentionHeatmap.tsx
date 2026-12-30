import type { InsightTable } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { shade } from '../../lib/insightCharts';
import { insightText } from '../../lib/insights';
import { shadeColor, useChartWidth } from './chartParts';
import { useChartTooltip } from '../shared/ChartTooltip';

const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
const LEFT = 40;

/** Acts of people by day of the week and hour. The busiest hour is the darkest, and its number is said in words. */
export default function AttentionHeatmap({ table, label }: { table: InsightTable; label: string }) {
  const { t, locale } = useLocale();
  const { ref, width } = useChartWidth();
  const { tooltip, showAtPointer, hide } = useChartTooltip();
  const step = Math.max((width - LEFT) / 24, 6);
  const high = Math.min(26, Math.max(step, 18));
  // 2024-01-01 was a Monday.
  const dayName = (name: string | null, form: 'short' | 'long') => new Date(Date.UTC(2024, 0, 1 + DAYS.indexOf(name ?? 'Monday'))).toLocaleDateString(locale, { weekday: form, timeZone: 'UTC' });
  const hourName = (hour: string) => new Date(Date.UTC(2024, 0, 1, Number(hour))).toLocaleTimeString(locale, { hour: 'numeric', timeZone: 'UTC' });
  const most = Math.max(0, ...table.rows.map((row) => row.values.attentionActs?.value ?? 0));
  const busiest = table.rows.find((row) => most > 0 && row.values.attentionActs?.value === most);
  return (
    <div ref={ref} className="insight-chart">
      <svg width={width} height={high * 7 + 20} viewBox={`0 0 ${width} ${high * 7 + 20}`} role="img" aria-label={label}>
        {DAYS.map((day, index) => <text key={day} x="0" y={high * index + high / 2 + 4} fontSize="11" fill="var(--text-dim)">{dayName(day, 'short')}</text>)}
        {table.rows.map((row) => {
          const amount = row.values.attentionActs?.value ?? 0;
          const x = LEFT + Number(row.key) * step;
          const y = DAYS.indexOf(row.group ?? '') * high;
          return (
            <rect
              key={`${row.group}-${row.key}`} x={x} y={y} width={step - 2} height={high - 2} rx="3" fill={amount > 0 ? shadeColor(shade(amount / most)) : 'var(--insight-track)'} onPointerLeave={hide}
              onPointerMove={(event) => showAtPointer(event, { title: `${dayName(row.group, 'long')}, ${hourName(row.key)}`, rows: [{ label: t('Acts'), value: insightText(t, row.values.attentionActs) }] })}
            />
          );
        })}
        {[0, 6, 12, 18].map((hour) => <text key={hour} x={LEFT + hour * step} y={high * 7 + 14} fontSize="11" fill="var(--text-dim)">{hourName(String(hour))}</text>)}
      </svg>
      <p className="text-dim insight-note">
        <span className="insight-ramp" aria-hidden="true">{t('Few')} {[1, 2, 3, 4, 5].map((item) => <svg key={item} width="14" height="14"><rect width="14" height="14" rx="3" fill={shadeColor(item)} /></svg>)} {t('Many')}</span>
        {busiest && <> {t('Most acts: {{day}}, {{hour}}, with {{count}}.', { day: dayName(busiest.group, 'long'), hour: hourName(busiest.key), count: insightText(t, busiest.values.attentionActs) })}</>}
      </p>
      {tooltip}
    </div>
  );
}
