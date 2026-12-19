import type { Wake } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { wasCancelled, WAKE_OUTCOME_NAME, WAKE_OUTCOME_TEXT, WAKE_STATE_TEXT } from '../../lib/standingOrders';
import StatusBadge from '../shared/StatusBadge';

/** How a wake ended, or where it is while it runs. */
export default function OutcomeBadge({ wake }: { wake: Pick<Wake, 'state' | 'outcome' | 'source' | 'startedUtc' | 'endedUtc' | 'dueUtc'> }) {
  const { t } = useLocale();
  if (!wake.outcome) return <StatusBadge status={wake.state} title={t(WAKE_STATE_TEXT[wake.state] ?? '')} />;
  if (wasCancelled(wake)) return <StatusBadge status="Skipped" text="Cancelled" />;
  return <StatusBadge status={wake.outcome} text={WAKE_OUTCOME_NAME[wake.outcome]} title={t(WAKE_OUTCOME_TEXT[wake.outcome] ?? '')} />;
}
