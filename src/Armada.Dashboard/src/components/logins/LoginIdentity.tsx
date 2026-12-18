import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLogin, RuntimeLoginSummary } from 'armada-ai-client/types/models';
import { loginIdentity, loginSecondary } from '../../lib/runtimeLogins';
import CopyButton from '../shared/CopyButton';
import './RuntimeLogins.css';

interface LoginIdentityProps {
  login: Pick<RuntimeLogin, 'id' | 'name' | 'accountEmail'> | Pick<RuntimeLoginSummary, 'id' | 'name' | 'accountEmail'>;
  /** Link the account to the login's page. */
  link?: boolean;
  /** Extra text under the identity (for example the harness and host). */
  detail?: string | null;
}

/** The account a login runs as, as the most prominent text, with a copy control and the login name under it. */
export default function LoginIdentity({ login, link = false, detail }: LoginIdentityProps) {
  const { t } = useLocale();
  const identity = loginIdentity(login);
  const secondary = loginSecondary(login);
  const account = link
    ? <Link className="login-identity-account" title={identity} to={`/captains/logins/${encodeURIComponent(login.id)}`}>{identity}</Link>
    : <span className="login-identity-account" title={identity}>{identity}</span>;
  return (
    <span className="login-identity" data-i18n-skip="true">
      <span className="login-identity-main">
        {account}
        {login.accountEmail && <CopyButton text={login.accountEmail} title="Copy account" onClick={(e) => e.stopPropagation()} />}
      </span>
      {(secondary || detail) && <span className="login-identity-sub">{[secondary, detail].filter(Boolean).join(' · ')}</span>}
    </span>
  );
}
