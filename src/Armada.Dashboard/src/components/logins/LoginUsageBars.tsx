import { Fragment } from 'react';
import { useLocale } from '../../context/LocaleContext';
import type { UsageWindow } from 'armada-ai-client/types/models';
import { USAGE_LEVEL_TEXT, usageLevel } from '../../lib/usage';
import { remainingPercent, type LoginUsageHeadline } from '../../lib/runtimeLogins';
import './RuntimeLogins.css';

interface LoginUsageBarsProps {
  headline: LoginUsageHeadline | null;
  /** True while the usage request is in flight (the bars keep their space so the row does not shift). */
  loading?: boolean;
  /** True when the usage request failed. */
  failed?: boolean;
  /** Compact rows (tables) hide the reset line and show it in the tooltip instead. */
  compact?: boolean;
}

function UsageBar({ label, group, window, compact }: { label: string; group?: string; window: UsageWindow | null; compact: boolean }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const known = !!window && window.usedPercent !== null && window.usedPercent !== undefined && !Number.isNaN(window.usedPercent);
  const used = known ? Math.max(0, Math.min(100, window!.usedPercent as number)) : 0;
  const left = remainingPercent(window);
  const level = known ? usageLevel(used) : 'normal';
  const pct = (value: number) => `${new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 }).format(value)}%`;
  const reset = window?.resetsUtc
    ? t('Resets {{time}} ({{countdown}})', { time: formatDateTime(window.resetsUtc), countdown: formatRelativeTime(window.resetsUtc) })
    : t('Reset time not reported');
  // The group is a heading above the two bars; the tooltip and the screen-reader name repeat it.
  const fullLabel = group ? `${label} (${group})` : label;
  const valueText = known ? t('{{used}} used, {{left}} left', { used: pct(used), left: pct(left ?? 0) }) : t('Unknown');
  return (
    <div className="login-usage-row" title={`${fullLabel}: ${valueText}. ${reset}`}>
      <span className="login-usage-label">{label}</span>
      {known ? (
        <span
          className={`login-usage-track usage-level-${level}`}
          role="progressbar"
          aria-label={t('{{window}} usage', { window: fullLabel })}
          aria-valuemin={0}
          aria-valuemax={100}
          aria-valuenow={Math.round(used)}
          aria-valuetext={`${valueText}, ${t(USAGE_LEVEL_TEXT[level])}`}
        >
          {/* The bar fills with what is left, like the text beside it: a full green bar is plenty, a short red one is near the limit. */}
          <span className="login-usage-fill" style={{ width: `${left ?? 0}%` }} />
        </span>
      ) : (
        <span className="login-usage-track login-usage-unknown" aria-hidden="true" />
      )}
      <span className={`login-usage-value usage-level-${known ? level : 'unknown'}`}>
        {known ? t('{{percent}} left', { percent: pct(left ?? 0) }) : t('Unknown')}
        {known && level !== 'normal' && <span className="login-usage-level"> {t(USAGE_LEVEL_TEXT[level])}</span>}
      </span>
      {!compact && <span className="login-usage-reset text-dim">{reset}</span>}
    </div>
  );
}

/**
 * The five-hour and weekly windows of a login as two bars on one 0 to 100 scale, each with remaining percent as
 * text and a level word, and the snapshot's freshness. An account with limits per model group shows the pair of each group
 * under the group's name. Unknown usage is shown as unknown, never as zero.
 */
export default function LoginUsageBars({ headline, loading = false, failed = false, compact = false }: LoginUsageBarsProps) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  if (failed) return <span className="login-usage login-usage-note text-dim">{t('Usage could not be loaded')}</span>;
  if (loading && !headline) return <span className="login-usage login-usage-note text-dim" aria-busy="true">{t('Loading usage...')}</span>;
  if (!headline || headline.status === null) {
    return (
      <span className="login-usage login-usage-note text-dim" title={t('No captain on this login has reported usage yet. Usage appears after a captain bound to it runs or a usage check completes.')}>
        {headline?.apiKey ? t('API key: no plan limits') : t('No usage yet')}
      </span>
    );
  }
  return (
    <div className={`login-usage${compact ? ' login-usage-compact' : ''}`}>
      {(headline.groups ?? [{ key: '', name: undefined, fiveHour: headline.fiveHour, weekly: headline.weekly }]).map((g) => (
        <Fragment key={g.key}>
          {g.name && <span className="login-usage-label">{g.name}</span>}
          <UsageBar label={t('5-hour')} group={g.name} window={g.fiveHour} compact={compact} />
          <UsageBar label={t('Weekly')} group={g.name} window={g.weekly} compact={compact} />
        </Fragment>
      ))}
      {/* Table rows show the check time only when it is stale (the tooltip has it otherwise), to keep rows short. */}
      {headline.capturedUtc && (!compact || headline.stale) && (
        <span className="login-usage-fresh text-dim" title={formatDateTime(headline.capturedUtc)}>
          {headline.stale ? t('Stale, checked {{time}}', { time: formatRelativeTime(headline.capturedUtc) }) : t('Checked {{time}}', { time: formatRelativeTime(headline.capturedUtc) })}
        </span>
      )}
    </div>
  );
}
