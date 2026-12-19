import { Link } from 'react-router-dom';
import type { Wake, WakeOutcome } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { WAKE_OUTCOME_NAME, wakeHref } from '../../lib/standingOrders';

/** A mark for each outcome, so that the strip does not depend on color. Quiet is a small dot: there are many of them. */
const MARKS: Record<WakeOutcome, string> = { Quiet: '\u00b7', Acted: '\u2713', Attention: '!', Escalated: '\u2191', Failed: '\u00d7', Skipped: '\u2013', Unreported: '?' };

interface WakeStripProps {
  /** Newest first, as the server sends them. */
  wakes: readonly Wake[];
  /** Each mark opens its wake. Without it the strip is one picture with a description, as in a table row. */
  links?: boolean;
}

/** The outcomes of the latest wakes, oldest on the left. */
export default function WakeStrip({ wakes, links = false }: WakeStripProps) {
  const { t, formatRelativeTime } = useLocale();
  const shown = [...wakes].reverse();
  if (shown.length === 0) return <span className="text-dim">{t('No wakes yet')}</span>;
  const nameOf = (wake: Wake) => t(wake.outcome ? WAKE_OUTCOME_NAME[wake.outcome] ?? wake.outcome : wake.state);
  const mark = (wake: Wake) => (wake.outcome ? MARKS[wake.outcome] : '\u2026');
  const kind = (wake: Wake) => `wake-mark wake-${(wake.outcome ?? 'open').toLowerCase()}`;
  if (links) {
    return (
      <ul className="wake-strip" aria-label={t('Recent outcomes, oldest first')}>
        {shown.map((wake) => {
          const label = [`${nameOf(wake)}, ${formatRelativeTime(wake.endedUtc ?? wake.createdUtc)}`, wake.summary].filter(Boolean).join(': ');
          return <li key={wake.id}><Link className={kind(wake)} to={wakeHref(wake.id)} aria-label={label} title={label}>{mark(wake)}</Link></li>;
        })}
      </ul>
    );
  }
  const counts = new Map<string, number>();
  for (const wake of wakes) counts.set(nameOf(wake), (counts.get(nameOf(wake)) ?? 0) + 1);
  const label = t('The last {{count}} wakes: {{outcomes}}', { count: wakes.length, outcomes: [...counts].map(([name, count]) => `${name} ${count}`).join(', ') });
  return (
    <span className="wake-strip" role="img" aria-label={label} title={label}>
      {shown.map((wake) => <span key={wake.id} className={kind(wake)} aria-hidden="true">{mark(wake)}</span>)}
    </span>
  );
}
