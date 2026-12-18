import { useLocale } from '../../context/LocaleContext';
import { formatCountdown, useCountdown } from '../../lib/cliPermissions';

interface CliPermissionCountdownProps {
  expiresUtc: string | null | undefined;
  /** Tick only while the request is pending. */
  active: boolean;
  /** What the clock answers (review gates, and runs approved by the clock); absent when the run stops and waits instead. */
  timeoutDecision?: 'Approve' | 'Deny' | null;
  /** When the run was stopped to wait for the answer, or null while it still runs. */
  parkedUtc?: string | null;
}

/** "Expires in 4:59" for a pending request, ticking every second, or a note that the stopped run waits for the answer. */
export default function CliPermissionCountdown({ expiresUtc, active, timeoutDecision, parkedUtc }: CliPermissionCountdownProps) {
  const { t, formatDateTime } = useLocale();
  const remaining = useCountdown(expiresUtc, active && !parkedUtc);
  if (!active) return null;
  if (parkedUtc) return <span className="cli-perm-countdown" title={formatDateTime(parkedUtc)}>{t('Waiting for an answer. The run was stopped and its work is kept.')}</span>;
  if (remaining === null || !expiresUtc) return null;
  const title = timeoutDecision
    ? t('Default answer: {{decision}}. Expires at {{time}}.', { decision: t(timeoutDecision), time: formatDateTime(expiresUtc) })
    : t('If nobody answers by {{time}}, the run is stopped with its work kept and the request stays open.', { time: formatDateTime(expiresUtc) });
  return (
    <span className={`cli-perm-countdown${remaining <= 60 ? ' is-urgent' : ''}`} title={title}>
      <span>{remaining > 0 ? t('Expires in {{time}}', { time: formatCountdown(remaining) }) : t('Expiring now')}</span>
      {timeoutDecision && <> · <span>{t('Default: {{decision}}', { decision: t(timeoutDecision) })}</span></>}
    </span>
  );
}
