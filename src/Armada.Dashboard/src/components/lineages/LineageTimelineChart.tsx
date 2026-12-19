import { useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateLineageTimeline } from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import type { LineageTimelineEntry, LineageTimelineKind } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { copyOrDownloadSvgImage } from '../../lib/chartImage';
import { formatDurationMs } from '../../lib/fleetActionLabels';
import { LINEAGE_TIMELINE_CHART } from '../../lib/insights';
import { buildTimeline, PEOPLE_ROW, TIMELINE_KIND_TEXT, timelineHref, timelineLabel, timeTicks } from '../../lib/lineageTimeline';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useChartWidth, useTip } from '../insights/chartParts';
import ActionMenu from '../shared/ActionMenu';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';

const MAX_PAGES = 5;
const LANE = 16;

/** The shape of each kind of marker, around 0,0, so that none is told apart by color alone. */
const SHAPE: Partial<Record<LineageTimelineKind, { path: string; color: string }>> = {
  Finding: { path: 'M-5 5V-6H5L2 -2 5 2H-3V5Z', color: 'var(--insight-2)' },
  Escalation: { path: 'M0 -6 6 4H-6Z', color: 'var(--insight-7)' },
  Guard: { path: 'M-5 -5H5V5H-5Z', color: 'var(--insight-8)' },
  HumanAct: { path: 'M0 -6 6 0 0 6 -6 0Z', color: 'var(--insight-3)' },
};
const barColor = (kind: LineageTimelineKind) => (kind === 'Turn' ? 'var(--insight-shade-2)' : 'var(--insight-1)');

/** Who worked when: a row for each employee, a bar for each answer and mission, and markers for what stopped, found or decided something. */
export default function LineageTimelineChart({ lineageId }: { lineageId: string }) {
  const { t, locale, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const { ref, width } = useChartWidth();
  const { tip, show, hide } = useTip();
  const picture = useRef<SVGSVGElement>(null);
  const [read, setRead] = useState<{ entries: LineageTimelineEntry[]; total: number; at: number } | null>(null);
  const [error, setError] = useState('');
  const [asTable, setAsTable] = useState(false);
  const [turn, setTurn] = useState(0);
  useEffect(() => { setRead(null); }, [lineageId]);
  useEffect(() => {
    let current = true;
    fetchAllPages((page) => enumerateLineageTimeline(lineageId, page), { maxPages: MAX_PAGES })
      .then((found) => { if (current) { setRead({ entries: found.objects, total: found.totalRecords ?? found.objects.length, at: Date.now() }); setError(''); } })
      .catch((err: unknown) => { if (current) setError(apiErrorMessage(err, t('The timeline could not be read.'))); });
    return () => { current = false; };
  }, [lineageId, turn, t]);
  useLiveRefresh(['lineage.', 'mission.', 'finding.', 'escalation.', 'freeze.'], () => setTurn((count) => count + 1));

  const timeline = useMemo(() => buildTimeline(read?.entries ?? [], read?.at ?? 0), [read]);
  if (!error && (!read || read.entries.length === 0)) return null;

  const title = t('Who worked when');
  const narrow = width < 520;
  const left = narrow ? 0 : 150;
  const head = narrow ? 20 : 6;
  const plot = Math.max(width - left - 14, 60);
  const span = timeline.end - timeline.start;
  const x = (at: number) => left + 7 + ((at - timeline.start) / span) * (plot - 7);
  const sameDay = new Date(timeline.start).toDateString() === new Date(timeline.end).toDateString();
  const clock = (at: number) => new Date(at).toLocaleString(locale, span > 4 * 86400000 ? { month: 'short', day: 'numeric' } : sameDay ? { hour: 'numeric', minute: '2-digit' } : { weekday: 'short', hour: 'numeric', minute: '2-digit' });
  const tops: number[] = [];
  let height = 4;
  for (const row of timeline.rows) { tops.push(height); height += head + row.lanes * LANE + 10; }
  const name = (key: string, own: string | null) => (key === PEOPLE_ROW ? t('People') : own ?? key);
  const took = (entry: LineageTimelineEntry) => (entry.kind !== 'Turn' && entry.kind !== 'Mission' ? '-' : entry.endUtc ? formatDurationMs(t, locale, Date.parse(entry.endUtc) - Date.parse(entry.startUtc)) : t('Still running'));
  const say = (entry: LineageTimelineEntry) => (
    <>
      <div className="token-usage-tooltip-title">{t(TIMELINE_KIND_TEXT[entry.kind])}: {timelineLabel(t, entry)}</div>
      <div className="insight-tip-row"><span>{t('Employee')}</span><strong>{entry.employeeName ?? '-'}</strong></div>
      <div className="insight-tip-row"><span>{t('Started')}</span><strong>{formatDateTime(entry.startUtc)}</strong></div>
      {(entry.kind === 'Turn' || entry.kind === 'Mission') && <div className="insight-tip-row"><span>{t('Time taken')}</span><strong>{took(entry)}</strong></div>}
      {entry.hop != null && <div className="insight-tip-row"><span>{t('Hands it passed through')}</span><strong>{entry.hop}</strong></div>}
    </>
  );
  const kinds = new Set(read?.entries.map((entry) => entry.kind));
  const handed = timeline.rows.some((row) => row.bars.some((bar) => bar.handed != null));
  const columns: DataTableColumn<LineageTimelineEntry>[] = [
    { key: 'when', label: t('Time'), required: true, cellClassName: 'cell-nowrap', render: (entry) => formatDateTime(entry.startUtc) },
    { key: 'kind', label: t('Kind'), render: (entry) => t(TIMELINE_KIND_TEXT[entry.kind]) },
    { key: 'label', label: t('What'), render: (entry) => { const href = timelineHref(entry); return href ? <Link to={href}>{timelineLabel(t, entry)}</Link> : timelineLabel(t, entry); } },
    { key: 'who', label: t('Employee'), render: (entry) => (entry.employeeId ? <Link to={`/employees/${encodeURIComponent(entry.employeeId)}`}>{entry.employeeName ?? entry.employeeId}</Link> : '-') },
    { key: 'state', label: t('State'), render: (entry) => <StatusBadge status={entry.state} /> },
    { key: 'took', label: t('Time taken'), cellClassName: 'cell-nowrap', render: took },
    { key: 'hop', label: t('Hands it passed through'), defaultHidden: true, render: (entry) => entry.hop ?? '-' },
  ];
  const copy = () => {
    void copyOrDownloadSvgImage(picture.current, { background: 'var(--bg-card)', fileName: `armada-${LINEAGE_TIMELINE_CHART}.png`, altText: title })
      .then((result) => pushToast(result === 'failed' ? 'error' : 'success', result === 'copied' ? t('The chart was copied.') : result === 'downloaded' ? t('The chart was saved as a file.') : t('The chart could not be copied.')));
  };

  return (
    <section className="card insight-card lineage-chart" aria-label={title} data-chart={LINEAGE_TIMELINE_CHART}>
      <div className="insight-card-head">
        <h3>{title}<span className="insight-chart-id" title={t('The number of this chart in the reporting matrix.')}>{LINEAGE_TIMELINE_CHART}</span></h3>
        {!error && (
          <div className="insight-card-tools">
            <div className="segmented insight-switch" role="group" aria-label={t('Show as')}>
              <button type="button" className={`segmented-option${asTable ? '' : ' active'}`} aria-pressed={!asTable} onClick={() => setAsTable(false)}>{t('Chart')}</button>
              <button type="button" className={`segmented-option${asTable ? ' active' : ''}`} aria-pressed={asTable} onClick={() => setAsTable(true)}>{t('Table')}</button>
            </div>
            {!asTable && <ActionMenu id="lineage-timeline" items={[{ label: 'Copy as an image', onClick: copy }]} />}
          </div>
        )}
      </div>
      {error ? <ErrorState message={error} onRetry={() => setTurn((count) => count + 1)} /> : asTable ? (
        <DataTable tableKey="lineage-timeline" columns={columns} rows={read!.entries} rowKey={(entry) => `${entry.kind}|${entry.id}`} ariaLabel={title} recordCount={read!.total} />
      ) : (
        <div className="insight-chart" ref={ref}>
          <ul className="insight-legend">
            {(['Turn', 'Mission', 'Finding', 'Escalation', 'Guard', 'HumanAct'] as const).filter((kind) => kinds.has(kind)).map((kind) => (
              <li key={kind}>
                <svg width="16" height="14" viewBox="-8 -7 16 14" aria-hidden="true">{SHAPE[kind] ? <path d={SHAPE[kind].path} fill={SHAPE[kind].color} /> : <rect x="-8" y={kind === 'Turn' ? -3 : -5} width="16" height={kind === 'Turn' ? 6 : 10} rx="3" fill={barColor(kind)} />}</svg>
                {t(TIMELINE_KIND_TEXT[kind])}
              </li>
            ))}
            {handed && <li><span className="lineage-hop" aria-hidden="true">1</span>{t('Handed over, with the hands so far')}</li>}
          </ul>
          <svg ref={picture} width={width} height={height + 20} viewBox={`0 0 ${width} ${height + 20}`} role="img" aria-label={title}>
            {timeTicks(timeline.start, timeline.end, Math.max(2, Math.floor(plot / 84))).map((tick) => (
              <g key={tick}>
                <line x1={x(tick)} x2={x(tick)} y1="0" y2={height} stroke="var(--border)" />
                <text x={Math.min(Math.max(x(tick), 24), width - 26)} y={height + 14} textAnchor="middle" fontSize="11" fill="var(--text-dim)">{clock(tick)}</text>
              </g>
            ))}
            {timeline.rows.map((row, index) => {
              const middle = tops[index] + head + (row.lanes * LANE) / 2;
              const label = name(row.key, row.name);
              const most = narrow ? 40 : 22;
              return (
                <g key={row.key}>
                  {index > 0 && <line x1="0" x2={width} y1={tops[index] - 5} y2={tops[index] - 5} stroke="var(--border)" opacity="0.6" />}
                  <text x="0" y={narrow ? tops[index] + 12 : middle + 4} fontSize="12" fill="var(--text)"><title>{label}</title>{label.length > most ? `${label.slice(0, most - 1)}\u2026` : label}</text>
                  {row.bars.map((bar) => {
                    const high = bar.entry.kind === 'Turn' ? 6 : 12;
                    const y = tops[index] + head + bar.lane * LANE + (LANE - high) / 2;
                    const wide = Math.max(x(bar.end) - x(bar.start), 4);
                    return (
                      <g key={bar.entry.id} onPointerMove={(event) => show(event, say(bar.entry))} onPointerLeave={hide}>
                        <rect x={x(bar.start)} y={y} width={wide} height={high} rx="3" fill={barColor(bar.entry.kind)} stroke={bar.open ? 'var(--text)' : 'var(--bg-card)'} strokeDasharray={bar.open ? '3 2' : undefined} />
                        {bar.handed != null && <><circle cx={x(bar.start)} cy={y + high / 2} r="7" fill="var(--bg-card)" stroke="var(--text)" /><text x={x(bar.start)} y={y + high / 2 + 3.5} textAnchor="middle" fontSize="10" fontWeight="600" fill="var(--text)">{bar.handed}</text></>}
                      </g>
                    );
                  })}
                  {row.marks.map((mark) => (
                    <path key={mark.entry.id} d={SHAPE[mark.entry.kind]?.path} transform={`translate(${x(mark.at)} ${middle})`} fill={SHAPE[mark.entry.kind]?.color} stroke="var(--bg-card)" strokeWidth="1.5" onPointerMove={(event) => show(event, say(mark.entry))} onPointerLeave={hide} />
                  ))}
                </g>
              );
            })}
          </svg>
          {tip}
        </div>
      )}
      {read && read.total > read.entries.length && <p className="text-dim insight-note">{t('The first {{shown}} of {{total}} are shown.', { shown: read.entries.length.toLocaleString(locale), total: read.total.toLocaleString(locale) })}</p>}
    </section>
  );
}
