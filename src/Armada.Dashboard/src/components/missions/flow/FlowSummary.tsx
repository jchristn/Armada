import type { FlowStats, FlowTimeline } from '../../../lib/missionFlow';
import { formatTokens } from '../../../lib/tokenUsage';
import { formatUsd } from '../../../lib/usageCost';
import type { VoyageStats } from '../../../lib/voyageFlow';
import type { FlowWords } from './useFlowWords';

interface Stat { key: string; label: string; value: string; note?: string | null; title: string }

function StatsList({ items, words }: { items: readonly Stat[]; words: FlowWords }) {
  const { t, unknown } = words;
  return (
    <dl className="mflow-stats" data-testid="flow-stats">
      {items.map((item) => (
        <div key={item.key} data-stat={item.key} title={t(item.title)}>
          <dt>{t(item.label)}</dt>
          <dd className={item.value === unknown ? 'is-unknown' : undefined}>{item.value}</dd>
          {item.note && <dd className="mflow-stat-note">{item.note}</dd>}
        </div>
      ))}
    </dl>
  );
}

/** Tokens and cost. A number that is not the whole says so. */
function usageItems(stats: FlowStats, words: FlowWords): Stat[] {
  const { t, unknown } = words;
  const partial = stats.stagesWithoutTokens > 0 ? t('{count, plural, one {# stage has no token record} other {# stages have no token record}}', { count: stats.stagesWithoutTokens }) : null;
  const tokens = (value: number | null) => (value === null ? unknown : `${stats.tokensEstimated ? '~' : ''}${formatTokens(value)}`);
  return [
    { key: 'tokensIn', label: 'Tokens in', value: tokens(stats.inputTokens), note: partial, title: 'Input tokens of every recorded run. A leading ~ means that some were estimated.' },
    { key: 'tokensOut', label: 'Tokens out', value: tokens(stats.outputTokens), note: partial, title: 'Output tokens of every recorded run. A leading ~ means that some were estimated.' },
    { key: 'cost', label: 'Cost', value: formatUsd(stats.cost) ?? unknown, note: stats.cost === null ? null : [stats.costEstimated ? t('Estimated from published rates') : null, stats.costPartial ? t('Not all usage has a price') : null].filter(Boolean).join('. ') || null, title: 'Reported by the runtime, or worked out from published rates while pricing is on. A subscription does not pay per token.' },
  ];
}

/** The numbers of the whole journey in one strip. */
export function FlowStatsStrip({ stats, words }: { stats: FlowStats; words: FlowWords }) {
  const { t, unknown } = words;
  return <StatsList words={words} items={[
    { key: 'elapsed', label: 'Elapsed', value: words.duration(stats.elapsedMs), title: 'From the first mission of the journey to its end, or to now while it goes on. Stages that overlap count once.' },
    { key: 'working', label: 'Working', value: words.duration(stats.workingMs), title: 'Time in which at least one captain worked on it.' },
    { key: 'waiting', label: 'Waiting', value: words.duration(stats.waitingMs), title: 'Time in which nobody worked on it: waiting for a captain, a person or another mission.' },
    ...usageItems(stats, words),
    { key: 'employees', label: 'Employees', value: stats.employees === null ? unknown : String(stats.employees), title: 'Different employees with a stage in this journey.' },
    { key: 'rework', label: 'Rework rounds', value: String(stats.reworkRounds), title: 'How many times a review sent the work back.' },
    { key: 'change', label: 'Change', value: stats.diff ? t('{count, plural, one {# file} other {# files}}', { count: stats.diff.files }) : unknown, note: stats.diff ? `+${stats.diff.added} \u2212${stats.diff.removed}` : null, title: 'Files and lines changed on the branch, from the newest saved diff.' },
  ]} />;
}

/** The numbers of a whole voyage: how its missions stand, and what they took together. */
export function VoyageStatsStrip({ stats, words }: { stats: VoyageStats; words: FlowWords }) {
  const { t } = words;
  return <StatsList words={words} items={[
    { key: 'done', label: 'Missions done', value: t('{{done}} of {{total}}', { done: stats.done, total: stats.total }), title: 'Missions whose work is finished.' },
    { key: 'running', label: 'Running', value: String(stats.running), title: 'Missions with a captain at work now.' },
    { key: 'failed', label: 'Failed', value: String(stats.failed), title: 'Missions that ended in a failure.' },
    { key: 'waiting', label: 'Waiting', value: String(stats.waiting), title: 'Missions that wait for a captain, a person or another mission, and those that have not started.' },
    ...(stats.cancelled > 0 ? [{ key: 'cancelled', label: 'Cancelled', value: String(stats.cancelled), title: 'Missions that were cancelled.' }] : []),
    { key: 'elapsed', label: 'Elapsed', value: words.duration(stats.flow.elapsedMs), title: 'From the start of the voyage to its end, or to now while it goes on.' },
    ...usageItems(stats.flow, words),
  ]} />;
}

/** Where the time went: a row per stage on one scale, solid while a captain worked and hatched while it waited. */
export function FlowTimeBars({ timeline, words, selectedStageId, onSelect }: { timeline: FlowTimeline; words: FlowWords; selectedStageId: string | null; onSelect: (missionId: string) => void }) {
  const { t } = words;
  const span = Math.max(1, timeline.end - timeline.start);
  const totals = timeline.rows.map((row) => (row.workMs ?? 0) + row.waitMs).sort((a, b) => b - a);
  // Only one stage can be the slow part; two that took the same are not marked.
  const longest = totals.length > 1 && totals[0] > totals[1] ? totals[0] : null;
  return (
    <div className="mflow-time" data-testid="flow-time">
      <div className="mflow-time-head">
        <h4>{t('Where the time went')}</h4>
        <span className="mflow-key"><i className="is-work" aria-hidden="true" />{t('Working')}</span>
        <span className="mflow-key"><i className="is-wait" aria-hidden="true" />{t('Waiting')}</span>
      </div>
      <ul>
        {timeline.rows.map((row) => {
          const total = (row.workMs ?? 0) + row.waitMs;
          const slowest = total === longest;
          const numbers = row.workMs === null && row.waitMs === 0
            ? (row.stage.startedUtc || row.stage.completedUtc ? words.unknown : t('Not started'))
            : t('{{working}} working, {{waiting}} waiting', { working: words.duration(row.workMs), waiting: words.duration(row.waitMs) });
          return (
            <li key={row.stage.missionId}>
              <button type="button" className={row.stage.missionId === selectedStageId ? 'is-selected' : undefined} onClick={() => onSelect(row.stage.missionId)} title={`${row.stage.title}\n${numbers}`}>
                <span className="mflow-time-name" data-i18n-skip={row.stage.employeeName ? 'true' : undefined}>{words.employee(row.stage)}</span>
                <span className="mflow-track" aria-hidden="true">
                  {row.segments.map((segment) => (
                    <i key={`${segment.kind}${segment.from}`} className={`is-${segment.kind}`} data-segment={segment.kind}
                      style={{ insetInlineStart: `${((segment.from - timeline.start) / span) * 100}%`, width: `${((segment.to - segment.from) / span) * 100}%` }} />
                  ))}
                </span>
                <span className="mflow-time-value">{numbers}{slowest && <strong> {t('Longest')}</strong>}</span>
              </button>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
