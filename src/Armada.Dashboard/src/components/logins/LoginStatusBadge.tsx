import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLoginStatus } from 'armada-ai-client/types/models';
import { LOGIN_STATUS_HINT, LOGIN_STATUS_TEXT, loginStatusTone } from '../../lib/runtimeLogins';
import './RuntimeLogins.css';

interface LoginStatusBadgeProps {
  status: RuntimeLoginStatus;
  /** Inactive (drained) logins show "Inactive" next to the status. */
  active?: boolean;
  /** Replaces the status hint as the tooltip, for example the observed StatusDetail. */
  title?: string | null;
}

/** A login's status as text plus a tone; the icon and words carry the meaning, so color is never the only signal. */
export default function LoginStatusBadge({ status, active = true, title }: LoginStatusBadgeProps) {
  const { t } = useLocale();
  const tone = loginStatusTone(status);
  const icon = tone === 'ok' ? '✓' : tone === 'danger' ? '✕' : tone === 'warning' ? '!' : '•';
  return (
    <span className="login-status-cell">
      <span className={`login-status login-status-${tone}`} title={title || t(LOGIN_STATUS_HINT[status] ?? '')}>
        <span className="login-status-icon" aria-hidden="true">{icon}</span>
        {t(LOGIN_STATUS_TEXT[status] ?? status)}
      </span>
      {!active && <span className="login-status login-status-neutral" title={t('Drained: no new missions start on this login. Edit it and turn Active on to resume.')}>{t('Inactive')}</span>}
    </span>
  );
}
