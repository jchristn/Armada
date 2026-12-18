import { formatCountdown, useCountdown } from '@dashboard/lib/cliPermissions';
import { useLocale } from '../../i18n/LocaleContext';
import { AppText } from '../ui/AppText';

interface CliPermissionCountdownProps {
  expiresUtc: string | null | undefined;
  active: boolean;
  /** What the clock answers; absent when the run stops and waits instead. */
  timeoutDecision?: 'Deny' | 'Approve' | null;
  /** When the run was stopped to wait for the answer, or null while it still runs. */
  parkedUtc?: string | null;
}

/** "Expires in 4:59" for a pending request, ticking every second, or a note that the stopped run waits for the answer. */
export function CliPermissionCountdown({ expiresUtc, active, timeoutDecision, parkedUtc }: CliPermissionCountdownProps) {
  const { t } = useLocale();
  const remaining = useCountdown(expiresUtc, active && !parkedUtc);
  if (!active) return null;
  if (parkedUtc) return <AppText variant="caption" color="textMuted" testID="cli-permission-parked">{t('Waiting for an answer. The run was stopped and its work is kept.')}</AppText>;
  if (remaining === null || !expiresUtc) return null;
  return (
    <AppText variant="caption" color={remaining <= 60 ? 'danger' : 'textMuted'} testID="cli-permission-countdown">
      {remaining > 0 ? t('Expires in {{time}}', { time: formatCountdown(remaining) }) : t('Expiring now')}{timeoutDecision ? ` · ${t('Default: {{decision}}', { decision: t(timeoutDecision) })}` : ''}
    </AppText>
  );
}
