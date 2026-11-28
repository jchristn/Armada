import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getRuntimeLoginUsage, updateCaptain } from '../../api/client';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import type { Captain } from '../../types/models';
import { buildCaptainPayload, captainFormFromCaptain } from '../../lib/captainForm';
import { isHarnessRuntime, LOGIN_MODE_TEXT, loginUsageHeadline, runtimeLoginErrorDetail, runtimeLoginErrorText, type LoginUsageHeadline } from '../../lib/runtimeLogins';
import { useRuntimeLoginOptions } from '../../lib/useRuntimeLoginOptions';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import CaptainLoginField from './CaptainLoginField';
import LoginIdentity from './LoginIdentity';
import LoginStatusBadge from './LoginStatusBadge';
import LoginUsageBars from './LoginUsageBars';
import { captainLoginHostFilter } from '../../lib/loginsTab';
import './RuntimeLogins.css';
import './CaptainLogins.css';

interface CaptainLoginSectionProps {
  captain: Captain;
  /** Tenant admins may change the login. */
  canManage: boolean;
  onCaptainSaved: (captain: Captain) => void;
}

/**
 * Captain detail: which login the captain runs as, the login's status and its five-hour and weekly usage, and (for
 * tenant admins) a Change login control. A captain that names a login Armada cannot read shows a "login missing"
 * state with the fix; a host default captain says so.
 */
export default function CaptainLoginSection({ captain, canManage, onCaptainSaved }: CaptainLoginSectionProps) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [editing, setEditing] = useState(false);
  const [draft, setDraft] = useState(captain.loginId ?? '');
  const [saving, setSaving] = useState(false);
  const [fieldError, setFieldError] = useState('');
  const [usage, setUsage] = useState<{ headline: LoginUsageHeadline | null; loading: boolean; failed: boolean }>({ headline: null, loading: false, failed: false });
  const options = useRuntimeLoginOptions(editing);
  const login = captain.login ?? null;
  const loginId = login?.id ?? null;
  const mode = login?.mode;

  const loadUsage = useCallback(async () => {
    if (!loginId) { setUsage({ headline: null, loading: false, failed: false }); return; }
    setUsage((u) => ({ ...u, loading: true, failed: false }));
    try {
      const result = await getRuntimeLoginUsage(loginId);
      setUsage({ headline: loginUsageHeadline(result.snapshots, mode), loading: false, failed: false });
    } catch {
      setUsage({ headline: null, loading: false, failed: true });
    }
  }, [loginId, mode]);

  useEffect(() => { void loadUsage(); }, [loadUsage]);
  useLiveRefresh(['login.'], () => { void loadUsage(); }, (m) => !loginId || (m.data as { loginId?: string } | undefined)?.loginId === loginId);

  if (!isHarnessRuntime(captain.runtime)) return null;

  async function save() {
    setSaving(true);
    setFieldError('');
    try {
      const payload = buildCaptainPayload({ ...captainFormFromCaptain(captain, { withLogin: true }), loginId: draft });
      const saved = await updateCaptain(captain.id, payload);
      setEditing(false);
      pushToast('success', draft ? t('Captain "{{name}}" now runs as the chosen login.', { name: captain.name }) : t('Captain "{{name}}" now uses the host default login.', { name: captain.name }));
      onCaptainSaved(saved);
    } catch (err: unknown) {
      const detail = runtimeLoginErrorDetail(err);
      setFieldError(detail ? (detail.reason || t(runtimeLoginErrorText(detail.code) ?? 'Save failed.')) : (err instanceof Error ? err.message : t('Save failed.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="detail-section captain-login-section" aria-labelledby="captain-login-heading">
      <div className="captain-login-section-head">
        <h3 id="captain-login-heading" title={t('The vendor account this captain runs as, its sign-in status and how much of its limits are left.')}>{t('Login')}</h3>
        {canManage && !editing && (
          <button type="button" className="btn btn-sm" onClick={() => { setDraft(captain.loginId ?? ''); setFieldError(''); setEditing(true); }} title={t('Choose another login for this captain, or return it to the host default login. Applies from its next launch.')}>
            {t('Change login')}
          </button>
        )}
      </div>

      {editing ? (
        <div>
          <CaptainLoginField
            id="captain-detail-login"
            runtime={captain.runtime}
            value={draft}
            onChange={(value) => { setFieldError(''); setDraft(value); }}
            harborId={captainLoginHostFilter(captain)}
            logins={options.logins}
            harbors={options.harbors}
            loading={options.loading}
            failed={options.failed}
            error={fieldError}
            disabled={saving}
          />
          <div className="modal-actions">
            <button type="button" className="btn btn-primary btn-sm" onClick={() => void save()} disabled={saving || draft === (captain.loginId ?? '')}>{saving ? t('Saving...') : t('Save')}</button>
            <button type="button" className="btn btn-sm" onClick={() => setEditing(false)} disabled={saving}>{t('Cancel')}</button>
          </div>
        </div>
      ) : login ? (
        <div className="captain-login-section">
          <dl>
            <dt>{t('Runs as')}</dt>
            <dd><LoginIdentity login={login} link /></dd>
            <dt>{t('Status')}</dt>
            <dd><LoginStatusBadge status={login.status} active={login.active} /></dd>
            <dt>{t('Host')}</dt>
            <dd>{login.hostName === 'Admiral' ? t('Admiral host') : login.hostName}</dd>
            <dt>{t('Mode')}</dt>
            <dd>{t(LOGIN_MODE_TEXT[login.mode] ?? login.mode)}</dd>
            <dt>{t('Usage')}</dt>
            <dd><LoginUsageBars headline={usage.headline} loading={usage.loading} failed={usage.failed} /></dd>
          </dl>
          {(login.status === 'SignedOut' || login.status === 'Expired' || login.status === 'Unreachable' || login.active === false) && (
            <p className="captain-login-warning" role="status">
              {t('This captain waits until its login is signed in and active.')}{' '}
              <Link to={`/captains/logins/${encodeURIComponent(login.id)}`}>{t('Fix the login')}</Link>
            </p>
          )}
        </div>
      ) : captain.loginId ? (
        <p className="captain-login-warning" role="status">
          {t('Login missing or mismatched: the captain names login {{id}}, which Armada cannot read. Choose a login again or return the captain to the host default login.', { id: captain.loginId })}
        </p>
      ) : (
        <p className="text-dim">{t('Host default login: the captain runs as whatever the host user is signed into. Add a login on the Logins tab to run it as another account.')}{' '}<Link to="/captains?tab=logins">{t('Open Logins')}</Link></p>
      )}
    </section>
  );
}
