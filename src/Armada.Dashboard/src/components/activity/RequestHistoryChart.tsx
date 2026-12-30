import { useMemo } from 'react';
import type { RequestHistorySummaryBucket, RequestHistorySummaryResult } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { formatChartTime } from '../../lib/chartTime';
import { normalizeSummaryBuckets, type ActivityRangeId } from '../../lib/requestHistory';
import { atMost, fixed } from '../../lib/numbers';
import { useChartTooltip, type ChartTooltipContent } from '../shared/ChartTooltip';

/*
 * The API request chart: requests per time bucket over a range, split into successes and failures, with a tooltip per
 * bucket. Shown on Request History and on the Overview.
 */

function formatChartLabel(value: string, rangeId: ActivityRangeId) {
  const date = new Date(value);
  if (rangeId === 'lastHour' || rangeId === 'lastDay') {
    return date.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' });
  }
  if (rangeId === 'lastWeek') {
    return date.toLocaleString([], { weekday: 'short', hour: 'numeric' });
  }
  return date.toLocaleString([], { month: 'short', day: 'numeric' });
}

export default function RequestHistoryChart({
  summary,
  rangeId,
  t,
}: {
  summary: RequestHistorySummaryResult | null;
  rangeId: ActivityRangeId;
  t: (text: string, params?: Record<string, string | number | null | undefined>) => string;
}) {
  const { locale } = useLocale();
  const { tooltip, showAtPointer, hide, describedBy } = useChartTooltip();
  const buckets = normalizeSummaryBuckets(summary, rangeId);
  const windowTotal = buckets.reduce((sum, bucket) => sum + bucket.totalCount, 0);
  const maxCount = Math.max(...buckets.map((bucket) => bucket.totalCount), 1);
  const labels = useMemo(() => {
    if (buckets.length === 0) return [];
    const labelCount = Math.min(8, buckets.length);
    const indices = new Set<number>();
    if (labelCount === 1) {
      indices.add(0);
    } else {
      for (let index = 0; index < labelCount; index += 1) {
        indices.add(Math.round((index * (buckets.length - 1)) / (labelCount - 1)));
      }
    }

    return Array.from(indices)
      .sort((left, right) => left - right)
      .map((index, position, values) => ({
        key: buckets[index].bucketStartUtc,
        label: formatChartLabel(buckets[index].bucketStartUtc, rangeId),
        left: values.length === 1 ? 0 : (position / (values.length - 1)) * 100,
        align: position === 0 ? 'start' : position === values.length - 1 ? 'end' : 'center',
      }));
  }, [buckets, rangeId]);

  if (windowTotal === 0) {
    return (
      <div className="request-history-empty">
        {t('No requests in this time range. Widen the range above to see older traffic.')}
      </div>
    );
  }

  const tooltipContent = (bucket: RequestHistorySummaryBucket): ChartTooltipContent => ({
    title: formatChartTime(locale, bucket.bucketStartUtc, bucket.bucketEndUtc),
    rows: [
      { label: t('Total'), value: atMost(bucket.totalCount, 0) },
      { label: t('Success'), value: atMost(bucket.successCount, 0), swatch: 'color-mix(in srgb, var(--green) 78%, #ffffff)' },
      { label: t('Failed'), value: atMost(bucket.failureCount, 0), swatch: 'color-mix(in srgb, var(--red) 76%, #ffffff)' },
    ],
    note: t('{{ms}} ms avg', { ms: fixed(bucket.averageDurationMs, 2) }),
  });

  return (
    <>
      <div className="request-chart-shell">
        <div className="request-chart-axis-label">{t('Requests')}</div>
        <div className="request-chart-main">
          <div className="request-chart-axis-values">
            {[maxCount, Math.round(maxCount / 2), 0]
              .filter((value, index, values) => values.indexOf(value) === index)
              .map((value) => (
                <span key={value}>{value}</span>
              ))}
          </div>
          <div className="request-chart-plot">
            {buckets.map((bucket) => {
              const totalHeight = `${Math.max((bucket.totalCount / maxCount) * 100, bucket.totalCount > 0 ? 6 : 2)}%`;
              const successHeight = bucket.totalCount > 0 ? `${(bucket.successCount / bucket.totalCount) * 100}%` : '0%';
              const failureHeight = bucket.totalCount > 0 ? `${(bucket.failureCount / bucket.totalCount) * 100}%` : '0%';
              return (
                <div
                  key={bucket.bucketStartUtc}
                  className={`request-chart-column${describedBy(bucket.bucketStartUtc) ? ' is-hovered' : ''}`}
                  onMouseEnter={(event) => showAtPointer(event, tooltipContent(bucket), bucket.bucketStartUtc)}
                  onMouseMove={(event) => showAtPointer(event, tooltipContent(bucket), bucket.bucketStartUtc)}
                  onMouseLeave={hide}
                >
                  <div className="request-chart-track">
                    <div className="request-chart-bar" style={{ height: totalHeight }}>
                      <span className="request-chart-success" style={{ height: successHeight }} />
                      <span className="request-chart-failure" style={{ height: failureHeight }} />
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
          <div className="request-chart-label-row">
            {labels.map((label) => (
              <span
                key={label.key}
                className={`request-chart-label request-chart-label-${label.align}`}
                style={{ left: `${label.left}%` }}
              >
                {label.label}
              </span>
            ))}
          </div>
        </div>
      </div>
      {tooltip}
    </>
  );
}
