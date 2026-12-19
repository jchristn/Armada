import type { NextWake } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { nextWakeText } from '../../lib/standingOrders';

/** One line: when an employee wakes by itself next and why, or that nothing wakes it. */
export default function NextWakeLine({ next, className = 'text-dim' }: { next: NextWake; className?: string }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  return <span className={className} title={next.dueUtc ? formatDateTime(next.dueUtc) : undefined}>{nextWakeText(t, next, formatRelativeTime)}</span>;
}
