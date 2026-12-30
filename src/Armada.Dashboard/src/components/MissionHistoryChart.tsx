import { useEffect, useMemo, useRef, useState } from 'react';
import { getMissionHistory } from 'armada-ai-client';
import type { MissionHistorySummaryResult, Vessel, Fleet } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';
import { useChartTooltip, type ChartTooltipContent } from './shared/ChartTooltip';
import LoadingIndicator from './shared/LoadingIndicator';
import LoadingValue from './shared/LoadingValue';
import {
  computeYTicks,
  formatBucketLabel,
  formatTooltipTime,
  historyBuckets,
  missionHistoryQuery,
  MISSION_HISTORY_RANGES as TIME_RANGES,
  type MissionHistoryBucketView as Bucket,
  type MissionHistoryRangeValue as TimeRangeValue,
} from '../lib/missionHistory';
import { atMost } from '../lib/numbers';

interface MissionHistoryChartProps {
  vessels: Vessel[];
  fleets: Fleet[];
  onRefresh?: () => void;
  /** Changes when the home page runs another refresh, so this chart loads history with that refresh. */
  refreshSignal?: number;
}

export default function MissionHistoryChart({ vessels, fleets, onRefresh, refreshSignal }: MissionHistoryChartProps) {
  const { t } = useLocale();
  const [timeRange, setTimeRange] = useState<TimeRangeValue>('week');
  const [fleetId, setFleetId] = useState('');
  const [vesselId, setVesselId] = useState('');
  const [hoveredBar, setHoveredBar] = useState<number | null>(null);
  const { tooltip, showAtPointer, hide } = useChartTooltip();
  const [history, setHistory] = useState<MissionHistorySummaryResult | null>(null);
  const [loading, setLoading] = useState(true);
  const historyRef = useRef<MissionHistorySummaryResult | null>(history);
  historyRef.current = history;

  const filteredVessels = useMemo(() => {
    if (!fleetId) return vessels;
    return vessels.filter(v => v.fleetId === fleetId);
  }, [vessels, fleetId]);

  const range = TIME_RANGES.find(r => r.value === timeRange)!;

  useEffect(() => {
    if (vesselId && !filteredVessels.some(v => v.id === vesselId)) {
      setVesselId('');
    }
  }, [filteredVessels, vesselId]);

  useEffect(() => {
    let cancelled = false;
    if (historyRef.current == null) setLoading(true);
    getMissionHistory(missionHistoryQuery(range, fleetId, vesselId, new Date()))
      .then((result) => {
        if (!cancelled) setHistory(result);
      })
      .catch(() => {
        if (!cancelled) setHistory(null);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [fleetId, range.hours, range.stepMinutes, timeRange, vesselId, refreshSignal]);

  const buckets = useMemo<Bucket[]>(() => historyBuckets(history), [history]);

  const totalComplete = history?.completeCount ?? 0;
  const totalFailed = history?.failedCount ?? 0;
  const totalOther = history?.otherCount ?? 0;
  const maxCount = Math.max(1, ...buckets.map(b => b.complete + b.failed + b.other));
  const yTicks = computeYTicks(maxCount);
  const yMax = yTicks[yTicks.length - 1] || 1;

  const chartHeight = 200;
  const padTop = 20, padBot = 40, padLeft = 50, padRight = 16;
  const barAreaHeight = chartHeight - padTop - padBot;
  const barAreaWidth = 800 - padLeft - padRight;

  const tooltipContent = (bucket: Bucket): ChartTooltipContent => ({
    title: formatTooltipTime(bucket.timestampMs),
    rows: [
      { label: t('Complete'), value: atMost(bucket.complete, 0), swatch: 'var(--green)' },
      { label: t('Failed'), value: atMost(bucket.failed, 0), swatch: 'var(--red)' },
      ...(bucket.other > 0 ? [{ label: t('Other'), value: atMost(bucket.other, 0), swatch: 'var(--text-dim)' }] : []),
    ],
    details: [{ label: t('Total'), value: atMost(bucket.complete + bucket.failed + bucket.other, 0) }],
  });

  const refresh = () => {
    onRefresh?.();
    // The home signal already reloads history. A second request here would duplicate that load.
    if (refreshSignal !== undefined) return;
    if (history == null) setLoading(true);
    getMissionHistory(missionHistoryQuery(range, fleetId, vesselId, new Date()))
      .then(setHistory)
      .catch(() => setHistory(null))
      .finally(() => setLoading(false));
  };

  return (
    <div className="mission-history-section">
      <div className="mission-history-header">
        <span className="mission-history-title" title={t('Missions created in each time slot, colored by their current status: Complete, Failed or Other. Hover a bar for its numbers.')}>{t('Mission History')}</span>
        <div className="mission-history-controls">
          <select aria-label={t('Filter by fleet')} value={fleetId} onChange={e => { setFleetId(e.target.value); setVesselId(''); }} title={t('Chart only missions on vessels in this fleet. Changing it resets the vessel filter.')}>
            <option value="">{t('All Fleets')}</option>
            {fleets.map(f => <option key={f.id} value={f.id}>{f.name}</option>)}
          </select>
          <select aria-label={t('Filter by vessel')} value={vesselId} onChange={e => setVesselId(e.target.value)} title={t('Chart only missions on this vessel.')}>
            <option value="">{t('All Vessels')}</option>
            {filteredVessels.map(v => <option key={v.id} value={v.id}>{v.name}</option>)}
          </select>
          <div className="mission-history-time-tabs" role="group" aria-label={t('Time range')}>
            {TIME_RANGES.map(r => (
              <button
                key={r.value}
                type="button"
                aria-pressed={timeRange === r.value}
                className={'mission-history-time-tab' + (timeRange === r.value ? ' active' : '')}
                onClick={() => setTimeRange(r.value)}
                title={t('Show the {{range}}. Each bar covers a shorter slot for short ranges and a longer one for long ranges.', { range: t(r.label).toLowerCase() })}
              >
                {t(r.label)}
              </button>
            ))}
          </div>
          <button className="mission-history-refresh-btn" onClick={refresh} title={t('Reload the chart and the rest of the dashboard now.')} aria-label={t('Refresh')}>
            &#x21bb;
          </button>
        </div>
      </div>

      <div className="mission-history-stats">
        <span title={t('All missions created in the selected range that match the filters.')}><span className="mission-history-stat-value"><LoadingValue loading={loading && history == null}>{history?.totalCount ?? 0}</LoadingValue></span> {t('Total')}</span>
        <span title={t('Missions whose work is done or landing: Complete, WorkProduced, PullRequestOpen, Testing or Review.')}><span className="mission-history-stat-value" style={{ color: 'var(--green)' }}><LoadingValue loading={loading && history == null}>{totalComplete}</LoadingValue></span> {t('Complete')}</span>
        <span title={t('Missions that are Failed or LandingFailed.')}><span className="mission-history-stat-value" style={{ color: 'var(--red)' }}><LoadingValue loading={loading && history == null}>{totalFailed}</LoadingValue></span> {t('Failed')}</span>
        {totalOther > 0 && <span title={t('Missions still waiting or running (Pending, Assigned, InProgress) or Cancelled.')}><span className="mission-history-stat-value" style={{ color: 'var(--text-dim)' }}>{totalOther}</span> {t('Other')}</span>}
      </div>

      {loading ? (
        <div className="mission-history-empty"><LoadingIndicator compact label={t('Loading mission history...')} /></div>
      ) : buckets.length === 0 ? (
        <div className="mission-history-empty">{t('No mission data for this time range')}</div>
      ) : (
        <div className="mission-history-chart-container">
          <svg width="100%" viewBox={`0 0 800 ${chartHeight}`} preserveAspectRatio="xMidYMid meet" style={{ display: 'block' }}>
            {yTicks.map(tick => {
              const y = padTop + barAreaHeight - (tick / yMax) * barAreaHeight;
              return (
                <g key={tick}>
                  <line x1={padLeft} y1={y} x2={800 - padRight} y2={y} stroke="var(--border)" strokeDasharray={tick === 0 ? 'none' : '4,4'} strokeWidth={0.5} />
                  <text x={padLeft - 8} y={y + 3} textAnchor="end" fontSize="6.5" fill="var(--text-dim)">{tick}</text>
                </g>
              );
            })}
            {(() => {
              const barGroupWidth = barAreaWidth / buckets.length;
              const barWidth = Math.max(2, Math.min(40, barGroupWidth * 0.7));
              const isLongLabel = range.hours > 48;
              const estLabelPx = isLongLabel ? 110 : 70;
              const maxLabels = Math.max(1, Math.floor(barAreaWidth / estLabelPx));
              const labelInterval = Math.max(1, Math.ceil(buckets.length / maxLabels));

              return buckets.map((bucket, i) => {
                const completeH = (bucket.complete / yMax) * barAreaHeight;
                const failedH = (bucket.failed / yMax) * barAreaHeight;
                const otherH = (bucket.other / yMax) * barAreaHeight;
                const x = padLeft + i * barGroupWidth + (barGroupWidth - barWidth) / 2;
                const completeY = padTop + barAreaHeight - completeH - failedH - otherH;
                const failedY = completeY + completeH;
                const otherY = failedY + failedH;
                const showLabel = i % labelInterval === 0;
                const isHovered = hoveredBar === i;

                return (
                  <g
                    key={i}
                    onMouseEnter={() => setHoveredBar(i)}
                    onMouseMove={(event) => showAtPointer(event, tooltipContent(bucket))}
                    onMouseLeave={() => { setHoveredBar(null); hide(); }}
                    style={{ cursor: 'default' }}
                  >
                    <rect x={padLeft + i * barGroupWidth} y={padTop} width={barGroupWidth} height={barAreaHeight + padBot} fill="transparent" />
                    {bucket.complete > 0 && <rect x={x} y={completeY} width={barWidth} height={completeH} rx={2} fill="var(--green)" opacity={isHovered ? 1 : 0.85} />}
                    {bucket.failed > 0 && <rect x={x} y={failedY} width={barWidth} height={failedH} rx={2} fill="var(--red)" opacity={isHovered ? 1 : 0.85} />}
                    {bucket.other > 0 && <rect x={x} y={otherY} width={barWidth} height={otherH} rx={2} fill="var(--text-dim)" opacity={isHovered ? 0.7 : 0.5} />}
                    {showLabel && (
                      <text x={padLeft + i * barGroupWidth + barGroupWidth / 2} y={chartHeight - 8} textAnchor="middle" fontSize="6.5" fill="var(--text-dim)">
                        {formatBucketLabel(bucket.timestampMs, range.stepMinutes, range.hours)}
                      </text>
                    )}
                  </g>
                );
              });
            })()}
          </svg>
          {tooltip}
        </div>
      )}

      <div className="mission-history-legend">
        <span><span className="mission-history-legend-color" style={{ backgroundColor: 'var(--green)' }} /> {t('Complete')}</span>
        <span><span className="mission-history-legend-color" style={{ backgroundColor: 'var(--red)' }} /> {t('Failed')}</span>
        <span><span className="mission-history-legend-color" style={{ backgroundColor: 'var(--text-dim)' }} /> {t('Other')}</span>
      </div>
    </div>
  );
}
