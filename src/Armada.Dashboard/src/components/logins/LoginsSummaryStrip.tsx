import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import type { LoginClosestToLimit, LoginsSummary } from '../../lib/loginsTab';
import { LOGIN_ATTENTION_TEXT, loginIdentity } from '../../lib/runtimeLogins';
import './LoginsPages.css';

interface LoginsSummaryStripProps {
  summary: LoginsSummary;
  /** Filter the table to signed-out logins (the strip's "Needs attention" action). */
  onShowSignedOut?: () => void;
}

/** Most logins named in the attention card; the rest are counted. */
const NAMED_ATTENTION = 3;

/**
 * The line above the Logins table that answers the daily questions at a glance: how many logins are signed in,
 * which ones need attention and why, and which one is closest to its weekly and its five-hour limit. Each account
 * links to its login page, where the sign-in command and Verify are.
 */
export default function LoginsSummaryStrip({ summary, onShowSignedOut }: LoginsSummaryStripProps) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const pct = (value: number) => `${new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 }).format(value)}%`;
  const loginLink = (id: string, text: string) => <Link className="logins-summary-account" to={`/captains/logins/${encodeURIComponent(id)}`}>{text}</Link>;
  const signedOut = summary.attention.filter((a) => a.reason === 'signedOut').length;

  function closest(label: string, leftText: (percent: string) => string, value: LoginClosestToLimit | null, testId: string) {
    const level = value ? (value.leftPercent <= 10 ? 'danger' : value.leftPercent <= 30 ? 'warning' : 'normal') : 'normal';
    return (
      <div className="logins-summary-card" data-testid={testId}>
        <span className="logins-summary-label">{label}</span>
        {value ? (
          <>
            <span className="logins-summary-value" data-i18n-skip="true">{loginLink(value.login.id, loginIdentity(value.login))}</span>
            <span className={`logins-summary-note usage-level-${level}`}>
              {leftText(pct(value.leftPercent))}
            </span>
            {value.resetsUtc && <span className="logins-summary-note text-dim" title={formatDateTime(value.resetsUtc)}>{t('Resets {{time}}', { time: formatRelativeTime(value.resetsUtc) })}</span>}
          </>
        ) : <span className="logins-summary-value text-dim">{t('No usage reported yet')}</span>}
      </div>
    );
  }

  return (
    <section className="logins-summary" aria-label={t('Logins at a glance')}>
      <div className="logins-summary-card" data-testid="logins-summary-signed-in">
        <span className="logins-summary-label">{t('Signed in')}</span>
        <span className="logins-summary-value">{t('{{count}} of {{total}}', { count: summary.signedIn, total: summary.total })}</span>
        <span className="logins-summary-note text-dim">{t('Logins captains can run as now')}</span>
      </div>
      <div className={`logins-summary-card${summary.attention.length > 0 ? ' logins-summary-attention' : ''}`} data-testid="logins-summary-attention">
        <span className="logins-summary-label">{t('Needs attention')}</span>
        {summary.attention.length === 0 ? (
          <span className="logins-summary-value">{t('None')}</span>
        ) : (
          <>
            <ul className="logins-summary-list">
              {summary.attention.slice(0, NAMED_ATTENTION).map(({ login, reason }) => (
                <li key={login.id}>
                  <span data-i18n-skip="true">{loginLink(login.id, loginIdentity(login))}</span>
                  <span className="text-dim"> {t(LOGIN_ATTENTION_TEXT[reason])}</span>
                </li>
              ))}
            </ul>
            {summary.attention.length > NAMED_ATTENTION && <span className="logins-summary-note text-dim">{t('and {{count}} more', { count: summary.attention.length - NAMED_ATTENTION })}</span>}
            {signedOut > 1 && onShowSignedOut && (
              <button type="button" className="btn btn-sm logins-summary-action" onClick={onShowSignedOut}>{t('Show signed-out logins')}</button>
            )}
          </>
        )}
      </div>
      {closest(t('Closest to its weekly limit'), (percent) => t('{{percent}} of the weekly limit left', { percent }), summary.closestWeekly, 'logins-summary-weekly')}
      {closest(t('Closest to its 5-hour limit'), (percent) => t('{{percent}} of the 5-hour limit left', { percent }), summary.closestFiveHour, 'logins-summary-five-hour')}
    </section>
  );
}
