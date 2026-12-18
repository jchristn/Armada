import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { apiErrorMessage, getRuntimeLogin, getRuntimeLoginSignIn, getRuntimeLoginUsage, isApiStatus, listHarbors, listRuntimeLoginCaptains } from 'armada-ai-client';
import { pageAt, pageCount } from 'armada-ai-client/paging';
import type { Captain, Harbor, RuntimeLogin, RuntimeLoginSignIn, RuntimeLoginUsage } from 'armada-ai-client/types/models';
import ActionMenu from '../components/shared/ActionMenu';
import CopyButton from '../components/shared/CopyButton';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import ErrorModal from '../components/shared/ErrorModal';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import PageHeader from '../components/shared/PageHeader';
import StatusBadge from '../components/shared/StatusBadge';
import { ErrorState } from '../components/shared/StateBlocks';
import LoginStatusBadge from '../components/logins/LoginStatusBadge';
import LoginUsageBars from '../components/logins/LoginUsageBars';
import SignInCommands from '../components/logins/SignInCommands';
import BindCaptainsDialog from '../components/logins/BindCaptainsDialog';
import VerifyPoller from '../components/logins/VerifyPoller';
import UsageWindowBar from '../components/usage/UsageWindowBar';
import { useLoginActions } from '../components/logins/useLoginActions';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import {
  HOST_PLATFORM_LABELS, LOGIN_ATTENTION_TEXT, LOGIN_MODE_HINT, LOGIN_MODE_TEXT, loginAttention, loginHostLabel, loginIdentity, loginUsageHeadline, runtimeLabel,
} from '../lib/runtimeLogins';
import { accountMismatch } from '../lib/loginsTab';
import { usageWindowLabel } from '../lib/usageWindowLabel';
import '../components/logins/LoginsPages.css';

const RENEWAL_TEXT: Record<string, string> = {
  NotNeeded: 'Not needed',
  Renewed: 'Renewed',
  InUse: 'Skipped: a mission was running',
  Rejected: 'Rejected: sign in again',
  Failed: 'Failed',
};

/** One runtime login: who it is, where it lives, its status and usage, the captains that run as it, and its actions. */
export default function RuntimeLoginDetail() {
  const { id = '' } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const { isTenantAdmin } = useAuth();
  const canWrite = !!isTenantAdmin;

  const [login, setLogin] = useState<RuntimeLogin | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [notFound, setNotFound] = useState(false);
  const [error, setError] = useState('');
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [usage, setUsage] = useState<RuntimeLoginUsage | null>(null);
  const [usageFailed, setUsageFailed] = useState(false);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [captainPage, setCaptainPage] = useState(1);
  const [captainPageSize, setCaptainPageSize] = useState(25);
  const [captainTotals, setCaptainTotals] = useState({ pages: 1, records: 0 });
  const [captainsLoaded, setCaptainsLoaded] = useState(false);
  const [captainsError, setCaptainsError] = useState('');
  const [signIn, setSignIn] = useState<RuntimeLoginSignIn | null>(null);
  const [binding, setBinding] = useState(false);
  const run = useRef(0);

  const load = useCallback(async () => {
    const current = ++run.current;
    setLoading(true);
    try {
      const result = await getRuntimeLogin(id);
      if (current !== run.current) return;
      setLogin(result);
      setLoadError('');
      setNotFound(false);
      getRuntimeLoginUsage(id).then((u) => { if (current === run.current) { setUsage(u); setUsageFailed(false); } })
        .catch(() => { if (current === run.current) setUsageFailed(true); });
    } catch (err: unknown) {
      if (current !== run.current) return;
      if (isApiStatus(err, 404)) setNotFound(true);
      else setLoadError(apiErrorMessage(err, t('Failed to load the login.')));
    } finally {
      if (current === run.current) setLoading(false);
    }
  }, [id, t]);

  const loadCaptains = useCallback(async () => {
    try {
      const page = await listRuntimeLoginCaptains(id, pageAt(captainPage, captainPageSize));
      setCaptains(page.objects ?? []);
      setCaptainTotals({ pages: pageCount(page.totalRecords, captainPageSize), records: page.totalRecords || 0 });
      setCaptainsError('');
    } catch (err: unknown) {
      setCaptains([]);
      setCaptainsError(apiErrorMessage(err, t('Failed to load the captains on this login.')));
    } finally {
      setCaptainsLoaded(true);
    }
  }, [id, captainPage, captainPageSize, t]);

  const reloadUsage = useCallback(() => {
    setUsageFailed(false);
    setUsage(null);
    getRuntimeLoginUsage(id).then((u) => { setUsage(u); setUsageFailed(false); }).catch(() => setUsageFailed(true));
  }, [id]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => { void loadCaptains(); }, [loadCaptains]);
  useEffect(() => { listHarbors().then(setHarbors).catch(() => setHarbors([])); }, []);
  useLiveRefresh(['login.', 'captain.'], () => { void load(); void loadCaptains(); });

  // A login that cannot run, or whose sign-in ends soon (renewal cannot extend it), shows its sign-in command right on
  // the page, for admins who can run it.
  const needsSignIn = !!login && canWrite && login.mode !== 'ApiKey' && login.mode !== 'HostDefault'
    && (login.status === 'SignedOut' || login.status === 'Expired' || login.status === 'Unverified' || loginAttention(login) === 'expiring');
  useEffect(() => {
    if (!needsSignIn || !login) { setSignIn(null); return; }
    let live = true;
    getRuntimeLoginSignIn(login.id).then((s) => { if (live) setSignIn(s); }).catch(() => { if (live) setSignIn(null); });
    return () => { live = false; };
  }, [needsSignIn, login]);

  const hostLabel = useCallback((l: RuntimeLogin) => loginHostLabel(l.harborId, harbors, t, l.hostName), [harbors, t]);
  const actions = useLoginActions({
    hostLabel,
    onChanged: (saved) => { setLogin(saved); void load(); void loadCaptains(); },
    onDeleted: () => navigate('/captains?tab=logins'),
    onError: setError,
  });

  if (loading && !login) return <LoadingIndicator fullHeight label={t('Loading...')} />;
  if (notFound) {
    return (
      <div>
        <PageHeader breadcrumb={[{ label: t('Logins'), to: '/captains?tab=logins' }, { label: id }]} title={t('Login not found')} />
        <p className="text-dim">{t('This login does not exist or belongs to another tenant.')} <Link to="/captains?tab=logins">{t('Back to Logins')}</Link></p>
      </div>
    );
  }
  if (!login) return <ErrorState message={loadError || t('Failed to load the login.')} onRetry={() => void load()} />;

  const identity = loginIdentity(login);
  const headline = usage ? loginUsageHeadline(usage.snapshots, login.mode) : null;
  const attention = loginAttention(login);
  const freshest = usage?.snapshots?.[0];

  const captainColumns: DataTableColumn<Captain>[] = [
    { key: 'name', label: t('Captain'), required: true, interactive: true, render: (c) => <Link to={`/captains/${encodeURIComponent(c.id)}`}><strong>{c.name}</strong></Link> },
    { key: 'state', label: t('State'), cellClassName: 'cell-nowrap', render: (c) => <StatusBadge status={c.state} /> },
    { key: 'model', label: t('Model'), cellClassName: 'text-dim', render: (c) => c.model || t('(runtime default)') },
    { key: 'missions', label: t('Missions'), cellClassName: 'cell-nowrap', headerTitle: t('Running missions / captain limit'), render: (c) => `${c.activeMissionCount ?? 0} / ${c.maxConcurrency ?? 1}` },
    { key: 'id', label: t('ID'), cellClassName: 'mono text-dim table-id-cell', interactive: true, render: (c) => <span className="id-display"><span className="id-value">{c.id}</span><CopyButton text={c.id} /></span> },
  ];

  const field = (label: string, value: ReactNode, title?: string) => (
    <div className="detail-field"><span className="detail-label" title={title}>{label}</span><span>{value}</span></div>
  );

  return (
    <div>
      <PageHeader
        breadcrumb={[{ label: t('Logins'), to: '/captains?tab=logins' }, { label: identity }]}
        title={identity}
        subtitle={t('{{runtime}} login on {{host}}', { runtime: runtimeLabel(login.runtime), host: hostLabel(login) })}
        actions={(
          <>
            {canWrite && <button type="button" className={`btn btn-sm${signIn ? '' : ' btn-primary'}`} disabled={actions.verifying.has(login.id)} onClick={() => void actions.verify(login)} title={t('Check the login on its host now and record the account it reports.')}>{actions.verifying.has(login.id) ? t('Verifying...') : t('Verify')}</button>}
            {canWrite && <button type="button" className="btn btn-sm" onClick={() => actions.edit(login)}>{t('Edit')}</button>}
            {canWrite && <button type="button" className="btn btn-sm" onClick={() => setBinding(true)} title={t('Choose captains that run as this login.')}>{t('Bind captains')}</button>}
            <ActionMenu id={`login-detail-${login.id}`} items={[
              ...(canWrite ? [
                { label: 'Sign-in help', title: 'Show the command that signs this login in on its host, then verify it.', onClick: () => actions.signIn(login) },
                login.active
                  ? { label: 'Drain', title: 'Stop new missions on this login. Running missions finish first.', onClick: () => void actions.toggleActive(login) }
                  : { label: 'Activate', title: 'Let new missions start on this login again.', onClick: () => void actions.toggleActive(login) },
              ] : []),
              { label: 'View JSON', title: 'Show this login\'s full record as JSON, as the API returns it. It never contains a credential.', onClick: () => actions.json(login) },
              ...(canWrite ? [{ label: 'Delete', danger: true, title: 'Stop tracking this login. You choose where its captains go first.', onClick: () => actions.remove(login) }] : []),
            ]} />
          </>
        )}
      />
      <ErrorModal error={error} onClose={() => setError('')} />
      {loadError && <ErrorState message={loadError} onRetry={() => void load()} />}

      {/* The title already names the account; this row adds what the title cannot: copy, status, plan and use. */}
      <div className="login-detail-head">
        {login.accountEmail && <CopyButton text={login.accountEmail} title="Copy account" />}
        <LoginStatusBadge status={login.status} active={login.active} title={login.statusDetail} />
        {login.accountPlan && <span className="tag info" data-i18n-skip="true" translate="no" title={t('Plan the vendor reported')}>{login.accountPlan}</span>}
        {login.name !== identity && <span className="text-dim">{t('Login name: {{name}}', { name: login.name })}</span>}
      </div>

      {(attention || login.status === 'Unverified') && (
        <div className={`alert ${attention === 'expiring' || attention === 'renewalFailing' || login.status === 'Unverified' ? 'alert-warning' : 'alert-error'} login-detail-banner`} role="status">
          <strong>{login.status === 'Unverified' && !attention ? t('Never verified: Armada has not confirmed this login yet.') : t(LOGIN_ATTENTION_TEXT[attention!])}</strong>
          {login.statusDetail && <span>{login.statusDetail}</span>}
          {attention === 'expiring' && login.loginExpiresUtc && <span>{t('Expires {{time}}.', { time: formatDateTime(login.loginExpiresUtc) })}</span>}
          {attention === 'expiring' && <span>{t('Renewing the access token does not extend it. Sign in again before then to keep its captains running.')}</span>}
          {signIn && (
            <div className="login-detail-recovery">
              <SignInCommands signIn={signIn} runtime={login.runtime} canManage={canWrite} />
              <VerifyPoller
                loginId={login.id}
                autoStart={false}
                startLabel={t('I have signed in: verify')}
                onVerified={(saved) => { setLogin(saved); pushToast('success', t('{{name}}: {{status}}', { name: loginIdentity(saved), status: t('Signed in') })); void load(); }}
              />
            </div>
          )}
          {!canWrite && <span className="text-dim">{t('Ask a tenant administrator to sign it in again.')}</span>}
          {canWrite && !signIn && <div><button type="button" className="btn btn-sm btn-primary" onClick={() => actions.signIn(login)}>{t('Sign in and verify')}</button></div>}
        </div>
      )}
      {accountMismatch(login) && (
        <p className="login-warning" role="alert">{t('The account {{account}} does not match the login name {{name}}. If you signed in to the wrong account in the browser, sign out there and run the sign-in command again.', { account: login.accountEmail ?? '', name: login.name })}</p>
      )}

      <div className="detail-grid">
        {field(t('ID'), <span className="id-display"><span className="mono">{login.id}</span><CopyButton text={login.id} /></span>)}
        {field(t('Name'), login.name)}
        {field(t('Harness'), runtimeLabel(login.runtime))}
        {field(t('Host'), <>{hostLabel(login)}{login.harborId && <> {' '}<Link to="/configuration?tab=harbors">{t('Harbors')}</Link></>}</>)}
        {field(t('Platform'), t(HOST_PLATFORM_LABELS[login.hostPlatform] ?? login.hostPlatform))}
        {field(t('Mode'), t(LOGIN_MODE_TEXT[login.mode] ?? login.mode), t(LOGIN_MODE_HINT[login.mode] ?? ''))}
        {login.mode !== 'ApiKey' && field(t('Directory on the host'), login.configDirectory
          ? <span className="id-display"><span className="mono">{login.configDirectory}</span><CopyButton text={login.configDirectory} title="Copy directory" /></span>
          : <span className="text-dim">{t('The CLI\'s default location')}</span>)}
        {login.mode === 'ApiKey' && field(t('API key'), login.hasApiKey
          ? <>{t('ends {{preview}}', { preview: login.apiKeyPreview ?? '????' })}{login.apiKeyUpdatedUtc && <span className="text-dim"> {t('set {{time}}', { time: formatRelativeTime(login.apiKeyUpdatedUtc) })}</span>}</>
          : <span className="text-dim">{t('No key stored yet.')}</span>)}
        {field(t('Organization'), login.accountOrganization || <span className="text-dim">-</span>)}
        {field(t('Expires'), login.loginExpiresUtc ? <span title={formatDateTime(login.loginExpiresUtc)}>{formatRelativeTime(login.loginExpiresUtc)}</span> : <span className="text-dim">{t('Not reported')}</span>)}
        {field(t('Last verified'), login.lastVerifiedUtc ? <span title={formatDateTime(login.lastVerifiedUtc)}>{formatRelativeTime(login.lastVerifiedUtc)}</span> : <span className="text-dim">{t('Never')}</span>)}
        {field(t('Last renewal'), login.lastRenewalAttemptUtc
          ? <>{t(RENEWAL_TEXT[login.lastRenewalOutcome ?? ''] ?? login.lastRenewalOutcome ?? '')} <span className="text-dim" title={formatDateTime(login.lastRenewalAttemptUtc)}>{formatRelativeTime(login.lastRenewalAttemptUtc)}</span>{(login.renewalFailureStreak ?? 0) > 0 && <span className="text-dim"> {t('{{count}} failure(s) in a row', { count: login.renewalFailureStreak ?? 0 })}</span>}</>
          : <span className="text-dim">{t('Never attempted')}</span>,
          t('Armada renews an idle sign-in before it expires, only while no mission runs on the login.'))}
        {field(t('Maximum concurrent missions'), login.maxConcurrentMissions ?? t('Unlimited'))}
        {field(t('Notes'), login.notes || <span className="text-dim">-</span>)}
        {field(t('Created'), <span title={formatDateTime(login.createdUtc)}>{formatRelativeTime(login.createdUtc)}</span>)}
      </div>

      <section className="login-detail-section" aria-labelledby="login-usage-heading">
        <h3 id="login-usage-heading">{t('Usage')}</h3>
        <LoginUsageBars headline={headline} loading={!usage && !usageFailed} failed={usageFailed} />
        {usageFailed && <button type="button" className="btn btn-sm login-usage-retry" onClick={reloadUsage}>{t('Retry')}</button>}
        {freshest && freshest.windows.length > 0 && (
          <details className="login-detail-section">
            <summary>{t('Every limit window ({{count}})', { count: freshest.windows.length })}</summary>
            <div className="login-detail-windows">
              {freshest.windows.map((w) => <UsageWindowBar key={`${w.name}|${w.model ?? ''}`} window={w} stale={freshest.stale} />)}
            </div>
            <p className="text-dim">{t('Windows from the freshest capture: {{windows}}.', { windows: freshest.windows.map((w) => usageWindowLabel(w, t)).join(', ') })}</p>
          </details>
        )}
      </section>

      <section className="login-detail-section" aria-labelledby="login-captains-heading">
        <h3 id="login-captains-heading">{t('Captains on this login')}</h3>
        <DataTable
          tableKey="runtime-login-captains"
          ariaLabel={t('Captains on this login')}
          columns={captainColumns}
          rows={captains}
          rowKey={(c) => c.id}
          onRowClick={(c) => navigate(`/captains/${encodeURIComponent(c.id)}`)}
          pagination={{
            pageNumber: captainPage, pageSize: captainPageSize, totalPages: captainTotals.pages, totalRecords: captainTotals.records,
            onPageChange: setCaptainPage, onPageSizeChange: (size) => { setCaptainPageSize(size); setCaptainPage(1); },
          }}
          onRefresh={loadCaptains}
          loading={!captainsLoaded}
          placeholder={captainsError ? <ErrorState message={captainsError} onRetry={() => void loadCaptains()} /> : undefined}
          emptyMessage={canWrite ? t('No captains run as this login yet. Use Bind captains to choose some.') : t('No captains run as this login yet.')}
        />
      </section>

      <BindCaptainsDialog
        login={binding ? login : null}
        hostLabel={hostLabel(login)}
        harbors={harbors}
        onClose={() => setBinding(false)}
        onBound={(bound, failed) => {
          if (bound > 0) pushToast(failed > 0 ? 'warning' : 'success', t('{count, plural, one {# captain now runs as {{name}}.} other {# captains now run as {{name}}.}}', { count: bound, name: identity }));
          void loadCaptains();
        }}
      />
      {actions.dialogs}
    </div>
  );
}
