import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import type { Harbor, RuntimeLogin } from 'armada-ai-client/types/models';
import { isHarnessRuntime, loginBlocksCaptains, loginHostLabel, loginIdentity, loginSecondary, LOGIN_STATUS_TEXT, runtimeLabel } from '../../lib/runtimeLogins';
import { captainLoginGroups, otherHostLogins } from '../../lib/captainLogins';
import LoginStatusBadge from './LoginStatusBadge';
import './RuntimeLogins.css';
import './CaptainLogins.css';

interface CaptainLoginFieldProps {
  id?: string;
  runtime: string;
  /** Selected login id; empty is the host default login. */
  value: string;
  onChange: (loginId: string) => void;
  logins: RuntimeLogin[];
  harbors: Pick<Harbor, 'id' | 'name'>[];
  /** Restrict to one host (a captain pinned to a Harbor); undefined lists every host grouped. */
  harborId?: string | null;
  loading?: boolean;
  /** The logins could not be read: only the host default is offered, with a note. */
  failed?: boolean;
  /** Server error at the field, for example a RuntimeLoginMismatch reason. */
  error?: string | null;
  disabled?: boolean;
}

/**
 * The captain's Login picker: "Host default login" or one login of the captain's runtime, grouped by host, with the
 * chosen login's status inline and a warning (and a link to fix it) when that login keeps captains from running.
 * Renders nothing for runtimes that are not harnesses (API Endpoint), which have no login.
 */
export default function CaptainLoginField({ id = 'captain-login', runtime, value, onChange, logins, harbors, harborId, loading = false, failed = false, error, disabled = false }: CaptainLoginFieldProps) {
  const { t } = useLocale();
  if (!isHarnessRuntime(runtime)) return null;
  const groups = captainLoginGroups(logins, runtime, harbors, t, harborId);
  const elsewhere = otherHostLogins(logins, runtime, harborId);
  const hostOf = (l: RuntimeLogin) => loginHostLabel(l.harborId ?? null, harbors, t);
  const selected = value ? logins.find((l) => l.id === value) ?? null : null;
  const unknownSelection = !!value && !groups.some((g) => g.logins.some((l) => l.id === value));
  const helpId = `${id}-help`;
  const optionText = (l: RuntimeLogin) => {
    const secondary = loginSecondary(l);
    return `${loginIdentity(l)}${secondary ? ` (${secondary})` : ''}: ${t(LOGIN_STATUS_TEXT[l.status] ?? l.status)}${l.active ? '' : `, ${t('Inactive')}`}`;
  };
  return (
    <div className="captain-login-field">
      <label htmlFor={id} title={t('The vendor account this captain runs as. Host default login uses whatever the host user is signed into, as before 1.6.0.')}>{t('Login')}</label>
      <select
        id={id}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        disabled={disabled || loading}
        aria-describedby={helpId}
        aria-invalid={error ? true : undefined}
      >
        <option value="">{t('Host default login')}</option>
        {groups.map((group) => (
          <optgroup key={group.harborId || 'admiral'} label={group.label}>
            {group.logins.map((l) => <option key={l.id} value={l.id}>{optionText(l)}</option>)}
          </optgroup>
        ))}
        {elsewhere.length > 0 && (
          <optgroup label={t('On another host (this captain launches on {{host}})', { host: loginHostLabel(harborId || null, harbors, t) })}>
            {elsewhere.map((l) => <option key={l.id} value={l.id} disabled>{`${loginIdentity(l)}: ${hostOf(l)}`}</option>)}
          </optgroup>
        )}
        {unknownSelection && <option value={value}>{selected ? optionText(selected) : value} {t('(different runtime or host)')}</option>}
      </select>
      <small id={helpId} className="text-dim">
        {loading
          ? t('Loading logins...')
          : failed
            ? t('Logins could not be loaded. The captain keeps its current login; Host default login is always available.')
            : groups.length === 0 && elsewhere.length === 0
              ? t('No {{runtime}} logins yet. Add one on the Logins tab to run this captain as another account.', { runtime: runtimeLabel(runtime) })
              : elsewhere.length > 0
                ? t('A captain can run only as a login on the host it launches on. Logins on other hosts are shown but cannot be chosen; add the account on this captain\'s host, or change where the captain launches.')
              : t('Only logins of this runtime are listed. A captain and its login must be on the same host.')}
      </small>
      {selected && (
        <div className="captain-login-selected">
          <LoginStatusBadge status={selected.status} active={selected.active} title={selected.statusDetail} />
          {loginBlocksCaptains(selected) && (
            <span className="captain-login-warning" role="status">
              {t('Captains on this login wait until it is signed in and active.')}{' '}
              <Link to={`/captains/logins/${encodeURIComponent(selected.id)}`}>{t('Fix the login')}</Link>
            </span>
          )}
        </div>
      )}
      {error && <div className="captain-login-error" role="alert">{error}</div>}
    </div>
  );
}
