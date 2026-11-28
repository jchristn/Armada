import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { apiErrorMessage, listCaptains, listHarbors, listRuntimeLogins } from '../api/client';
import type { Harbor, RuntimeLogin } from '../types/models';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import ActionMenu, { type ActionMenuItem } from '../components/shared/ActionMenu';
import CopyButton from '../components/shared/CopyButton';
import ErrorModal from '../components/shared/ErrorModal';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState } from '../components/shared/StateBlocks';
import LoginIdentity from '../components/logins/LoginIdentity';
import LoginStatusBadge from '../components/logins/LoginStatusBadge';
import LoginUsageBars from '../components/logins/LoginUsageBars';
import AddLoginWizard from '../components/logins/AddLoginWizard';
import BindCaptainsDialog from '../components/logins/BindCaptainsDialog';
import LoginsSummaryStrip from '../components/logins/LoginsSummaryStrip';
import { useLoginActions } from '../components/logins/useLoginActions';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { usePersistedPageSize } from '../lib/usePersistedPageSize';
import {
  HARNESS_RUNTIMES, HOST_PLATFORM_LABELS, LOGIN_MODE_HINT, LOGIN_MODE_TEXT, LOGIN_STATUSES, LOGIN_STATUS_TEXT, loginAttention, loginHostLabel, loginIdentity,
  runtimeLabel, runtimeLoginErrorDetail, runtimeLoginErrorText, usageSummaryHeadline, type LoginUsageHeadline,
} from '../lib/runtimeLogins';
import {
  ALL_LOGINS_MAX_PAGES, ALL_LOGINS_PAGE_SIZE, countCaptainsByLogin, emptyLoginFilters, isServerSort, loginListQuery, pageOfSorted, sortPageRows,
  statusFromQuery, summarizeLogins, type LoginFilters, type LoginSortField,
} from '../lib/loginsTab';
import { useNotifications } from '../context/NotificationContext';
import '../components/logins/LoginsPages.css';

/** Captains read per page when counting each login's captains. */
const CAPTAIN_COUNT_PAGE_SIZE = 1000;
/** Text filters wait this long after the last keystroke before they query the server. */
const FILTER_DEBOUNCE_MS = 350;

/**
 * Logins: every vendor account Armada can run captains as, one row per harness and host, with its health and how much
 * of its five-hour and weekly limits is left. A Captains hub tab; a row opens the login page (or Edit for admins).
 */
export default function RuntimeLogins() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const { isTenantAdmin } = useAuth();
  const canWrite = !!isTenantAdmin;

  const [rows, setRows] = useState<RuntimeLogin[]>([]);
  const [loading, setLoading] = useState(true);
  const [loaded, setLoaded] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = usePersistedPageSize('runtime-logins', 25);
  const [totalPages, setTotalPages] = useState(1);
  const [totalRecords, setTotalRecords] = useState(0);
  // A link can open the tab already filtered by status (Home's "signed out" alert sends ?status=SignedOut).
  const [filters, setFilters] = useState<LoginFilters>(() => ({ ...emptyLoginFilters(), status: statusFromQuery(searchParams.get('status')) }));
  const [summaryRows, setSummaryRows] = useState<RuntimeLogin[] | null>(null);
  const [binding, setBinding] = useState<RuntimeLogin | null>(null);
  const [applied, setApplied] = useState<LoginFilters>(filters);
  const [sortField, setSortField] = useState<LoginSortField>('name');
  const [sortDir, setSortDir] = useState<'asc' | 'desc'>('asc');
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [captainCounts, setCaptainCounts] = useState<Map<string, number> | null | undefined>(undefined);
  const [wizard, setWizard] = useState<{ open: boolean; step: 'host' | 'harness' }>({ open: false, step: 'host' });
  const loadRun = useRef(0);
  const summaryRun = useRef(0);

  // Text filters are debounced; selects apply at once. Either way the table goes back to page 1.
  useEffect(() => {
    const timer = setTimeout(() => setApplied(filters), filters.name !== applied.name || filters.accountEmail !== applied.accountEmail ? FILTER_DEBOUNCE_MS : 0);
    return () => clearTimeout(timer);
  }, [filters, applied]);
  useEffect(() => { setPageNumber(1); }, [applied]);

  useEffect(() => { listHarbors().then(setHarbors).catch(() => setHarbors([])); }, []);

  // One captain list counts every login's captains (no request per row). undefined while loading, null when it failed.
  const loadCaptainCounts = useCallback(async (run: number) => {
    try {
      const captains: { loginId?: string | null }[] = [];
      for (let page = 1; page <= ALL_LOGINS_MAX_PAGES; page++) {
        const result = await listCaptains({ pageNumber: page, pageSize: CAPTAIN_COUNT_PAGE_SIZE });
        captains.push(...(result.objects ?? []));
        if (page >= (result.totalPages || 1)) break;
      }
      if (run === loadRun.current) setCaptainCounts(countCaptainsByLogin(captains));
    } catch {
      if (run === loadRun.current) setCaptainCounts(null);
    }
  }, []);

  // The summary strip covers every login, whatever the filters and page. When the table already read every login
  // (a client sort with no filter) it reuses those rows; otherwise one unfiltered read (pages of 1000) feeds it,
  // on open and on each refresh or change, but not when only a filter, sort or page changes.
  const loadSummary = useCallback(async () => {
    const run = ++summaryRun.current;
    try {
      const all: RuntimeLogin[] = [];
      for (let page = 1; page <= ALL_LOGINS_MAX_PAGES; page++) {
        const result = await listRuntimeLogins(loginListQuery(emptyLoginFilters(), page, ALL_LOGINS_PAGE_SIZE, 'usage', 'asc'));
        all.push(...(result.objects ?? []));
        if (page >= (result.totalPages || 1)) break;
      }
      if (run === summaryRun.current) setSummaryRows(all);
    } catch {
      if (run === summaryRun.current) setSummaryRows(null);
    }
  }, []);

  // A client sort reads every matching login once; paging through it then needs no request.
  const serverSort = isServerSort(sortField);
  const fetchPage = serverSort ? pageNumber : 0;
  const fetchSize = serverSort ? pageSize : 0;
  const fetchDir = serverSort ? sortDir : 'asc';

  const load = useCallback(async () => {
    const run = ++loadRun.current;
    setLoading(true);
    try {
      let objects: RuntimeLogin[];
      let pages: number;
      let total: number;
      if (fetchPage > 0) {
        const result = await listRuntimeLogins(loginListQuery(applied, fetchPage, fetchSize, sortField, fetchDir));
        objects = result.objects ?? [];
        pages = result.totalPages || 1;
        total = result.totalRecords || 0;
      } else {
        // Usage and expiry sort on the client, so read every matching login (with usage) and page here.
        objects = [];
        total = 0;
        for (let page = 1; page <= ALL_LOGINS_MAX_PAGES; page++) {
          const result = await listRuntimeLogins(loginListQuery(applied, page, ALL_LOGINS_PAGE_SIZE, sortField, fetchDir));
          objects.push(...(result.objects ?? []));
          total = result.totalRecords || objects.length;
          if (page >= (result.totalPages || 1)) break;
        }
        pages = 1;
      }
      if (run !== loadRun.current) return;
      setRows(objects);
      setTotalPages(pages);
      setTotalRecords(total);
      setLoadError('');
      void loadCaptainCounts(run);
      if (fetchPage === 0 && !Object.values(applied).some(Boolean)) { summaryRun.current++; setSummaryRows(objects); }
    } catch (err: unknown) {
      if (run !== loadRun.current) return;
      const detail = runtimeLoginErrorDetail(err);
      const known = detail ? runtimeLoginErrorText(detail.code) : null;
      setLoadError(known ? t(known) : apiErrorMessage(err, t('Failed to load logins.')));
    } finally {
      if (run === loadRun.current) { setLoading(false); setLoaded(true); }
    }
  }, [applied, fetchPage, fetchSize, sortField, fetchDir, loadCaptainCounts, t]);

  const summaryFromTable = fetchPage === 0 && !Object.values(applied).some(Boolean);
  useEffect(() => { void load(); }, [load]);
  useEffect(() => { if (!summaryFromTable) void loadSummary(); }, [summaryFromTable, loadSummary]);
  const reloadAll = useCallback(async () => {
    await Promise.all([load(), summaryFromTable ? Promise.resolve() : loadSummary()]);
  }, [load, loadSummary, summaryFromTable]);
  useLiveRefresh(['login.', 'captain.'], () => { void reloadAll(); });

  const hostLabel = useCallback((login: RuntimeLogin) => loginHostLabel(login.harborId, harbors, t, login.hostName), [harbors, t]);
  const actions = useLoginActions({
    hostLabel,
    onChanged: () => { void reloadAll(); },
    onDeleted: () => { void reloadAll(); },
    onError: setError,
  });

  function onSort(field: string) {
    const f = field as LoginSortField;
    if (f === sortField) setSortDir((d) => (d === 'asc' ? 'desc' : 'asc'));
    else { setSortField(f); setSortDir(f === 'usage' || f === 'expiry' ? 'asc' : f === 'name' ? 'asc' : 'desc'); }
    setPageNumber(1);
  }

  const usage = useMemo(() => new Map<string, LoginUsageHeadline>(rows.map((l) => [l.id, usageSummaryHeadline(l.usage, l.mode)])), [rows]);
  const shown = useMemo(
    () => (serverSort ? rows : pageOfSorted(sortPageRows(rows, sortField, sortDir, usage), pageNumber, pageSize)),
    [rows, serverSort, sortField, sortDir, usage, pageNumber, pageSize],
  );
  const shownTotalPages = serverSort ? totalPages : Math.max(1, Math.ceil(rows.length / pageSize));
  const summary = useMemo(() => {
    if (!summaryRows || summaryRows.length === 0) return null;
    const headlines = new Map<string, LoginUsageHeadline>(summaryRows.map((l) => [l.id, usageSummaryHeadline(l.usage, l.mode)]));
    return summarizeLogins(summaryRows, headlines);
  }, [summaryRows]);
  const set = (patch: Partial<LoginFilters>) => setFilters((f) => ({ ...f, ...patch }));

  function rowItems(login: RuntimeLogin): ActionMenuItem[] {
    const items: ActionMenuItem[] = [
      { label: 'View', title: 'Open this login\'s page: the account, the captains that use it, its usage and its checks.', onClick: () => navigate(`/captains/logins/${encodeURIComponent(login.id)}`) },
    ];
    if (canWrite) {
      items.push(
        { label: 'Edit', title: 'Change the name, directory, concurrency limit, notes or API key of this login.', onClick: () => actions.edit(login) },
        { label: 'Verify', title: 'Check the login on its host now and record the account it reports.', disabled: actions.verifying.has(login.id), onClick: () => void actions.verify(login) },
        { label: 'Sign-in help', title: 'Show the command that signs this login in on its host, then verify it.', onClick: () => actions.signIn(login) },
        login.active
          ? { label: 'Drain', title: 'Stop new missions on this login. Running missions finish first.', onClick: () => void actions.toggleActive(login) }
          : { label: 'Activate', title: 'Let new missions start on this login again.', onClick: () => void actions.toggleActive(login) },
      );
    }
    items.push({ label: 'View JSON', title: 'Show this login\'s full record as JSON, as the API returns it. It never contains a credential.', onClick: () => actions.json(login) });
    if (canWrite) items.push({ label: 'Delete', danger: true, title: 'Stop tracking this login. You choose where its captains go first.', onClick: () => actions.remove(login) });
    return items;
  }

  const columns: DataTableColumn<RuntimeLogin>[] = [
    {
      key: 'account', label: t('Account'), required: true, sortKey: 'name',
      headerTitle: t('The account the harness reported, with the login name under it. Click to sort by name.'),
      filter: <input type="text" className="col-filter" aria-label={t('Name contains')} value={filters.name} onChange={(e) => set({ name: e.target.value })} placeholder={t('Name contains...')} />,
      clearFilter: () => set({ name: '' }),
      render: (l) => {
        const attention = loginAttention(l);
        return (
          <>
            <LoginIdentity login={l} />
            {attention === 'expiring' && <span className="tag warning" title={l.loginExpiresUtc ? formatDateTime(l.loginExpiresUtc) : undefined}>{t('Sign-in expires soon')}</span>}
            {attention === 'renewalFailing' && <span className="tag warning">{t('Automatic renewal is failing')}</span>}
          </>
        );
      },
    },
    {
      key: 'runtime', label: t('Harness'), cellClassName: 'cell-nowrap',
      headerTitle: t('The vendor CLI the account signs in to.'),
      filter: (
        <select className="col-filter" aria-label={t('Harness')} value={filters.runtime} onChange={(e) => set({ runtime: e.target.value })}>
          <option value="">{t('Any')}</option>
          {HARNESS_RUNTIMES.map((r) => <option key={r} value={r}>{runtimeLabel(r)}</option>)}
        </select>
      ),
      clearFilter: () => set({ runtime: '' }),
      render: (l) => runtimeLabel(l.runtime),
    },
    {
      key: 'host', label: t('Host'), cellClassName: 'logins-cell-host',
      headerTitle: t('Where the login lives: the Admiral host or a Harbor. Captains bind only to logins on the host they launch on.'),
      filter: (
        <select className="col-filter" aria-label={t('Host')} value={filters.host} onChange={(e) => set({ host: e.target.value })}>
          <option value="">{t('Any')}</option>
          <option value="admiral">{t('Admiral host')}</option>
          {harbors.map((h) => <option key={h.id} value={h.id}>{h.name}</option>)}
        </select>
      ),
      clearFilter: () => set({ host: '' }),
      render: (l) => (
        <>
          {hostLabel(l)}
          {l.hostPlatform !== 'Unknown' && <span className="text-dim">{HOST_PLATFORM_LABELS[l.hostPlatform]}</span>}
        </>
      ),
    },
    {
      key: 'status', label: t('Status'), required: true, cellClassName: 'cell-nowrap',
      headerTitle: t('What the harness reported at the last check. Signed out and expired logins hold their captains until they sign in again.'),
      filter: (
        <select className="col-filter" aria-label={t('Status')} value={filters.status} onChange={(e) => set({ status: e.target.value as LoginFilters['status'] })}>
          <option value="">{t('Any')}</option>
          {LOGIN_STATUSES.map((s) => <option key={s} value={s}>{t(LOGIN_STATUS_TEXT[s])}</option>)}
        </select>
      ),
      clearFilter: () => set({ status: '' }),
      render: (l) => {
        const attention = loginAttention(l);
        const needsSignIn = canWrite && (attention === 'signedOut' || attention === 'expired');
        return (
          <>
            <LoginStatusBadge status={l.status} active={l.active} title={l.statusDetail} />
            {/* The fix sits next to the problem: one click to the page with the sign-in command and Verify. */}
            {needsSignIn && <div className="logins-status-fix"><Link to={`/captains/logins/${encodeURIComponent(l.id)}`} onClick={(e) => e.stopPropagation()}>{t('Sign in again')}</Link></div>}
          </>
        );
      },
    },
    {
      key: 'usage', label: t('Usage left'), sortKey: 'usage', interactive: true,
      headerTitle: t('Five-hour and weekly limits on one scale, as remaining percent. Click to sort every login by usage.'),
      render: (l) => <LoginUsageBars compact headline={usage.get(l.id) ?? null} />,
    },
    {
      key: 'captains', label: t('Captains'), cellClassName: 'cell-nowrap', headerClassName: 'cell-nowrap',
      headerTitle: t('Captains that run as this login. They share its limits and cooldowns.'),
      render: (l) => {
        if (captainCounts === undefined) return <span className="text-dim" aria-label={t('Loading...')}>...</span>;
        if (captainCounts === null) return <span className="text-dim" title={t('Captain counts could not be loaded.')}>-</span>;
        const count = captainCounts.get(l.id) ?? 0;
        return count === 0 ? <span className="text-dim">{t('None')}</span> : String(count);
      },
    },
    {
      key: 'mode', label: t('Mode'), defaultHidden: true, cellClassName: 'cell-nowrap',
      headerTitle: t('How the login authenticates: host default, a directory of its own, or an API key.'),
      cellTitle: (l) => t(LOGIN_MODE_HINT[l.mode] ?? ''),
      render: (l) => (
        <>
          {t(LOGIN_MODE_TEXT[l.mode] ?? l.mode)}
          {l.mode === 'ApiKey' && l.apiKeyPreview && <span className="mono text-dim"> {t('ends {{preview}}', { preview: l.apiKeyPreview })}</span>}
        </>
      ),
    },
    {
      key: 'expiry', label: t('Expires'), sortKey: 'expiry', cellClassName: 'text-dim cell-nowrap',
      headerTitle: t('When the sign-in expires, if the harness reports it. Click to sort every login by expiry.'),
      cellTitle: (l) => (l.loginExpiresUtc ? formatDateTime(l.loginExpiresUtc) : undefined),
      render: (l) => (l.loginExpiresUtc ? formatRelativeTime(l.loginExpiresUtc) : '-'),
    },
    {
      key: 'verified', label: t('Last verified'), sortKey: 'lastVerifiedUtc', defaultHidden: true, cellClassName: 'text-dim cell-nowrap',
      headerTitle: t('When Armada last confirmed the login was signed in. Click to sort.'),
      cellTitle: (l) => (l.lastVerifiedUtc ? formatDateTime(l.lastVerifiedUtc) : undefined),
      render: (l) => (l.lastVerifiedUtc ? formatRelativeTime(l.lastVerifiedUtc) : t('Never')),
    },
    {
      key: 'email', label: t('Account email'), defaultHidden: true,
      headerTitle: t('Filter by the exact account email (not case sensitive).'),
      filter: <input type="text" className="col-filter" aria-label={t('Account email')} value={filters.accountEmail} onChange={(e) => set({ accountEmail: e.target.value })} placeholder={t('Exact email...')} />,
      clearFilter: () => set({ accountEmail: '' }),
      render: (l) => l.accountEmail ?? '-',
    },
    {
      key: 'created', label: t('Created'), sortKey: 'createdUtc', defaultHidden: true, cellClassName: 'text-dim cell-nowrap',
      cellTitle: (l) => formatDateTime(l.createdUtc),
      render: (l) => formatRelativeTime(l.createdUtc),
    },
    {
      key: 'id', label: t('ID'), defaultHidden: true, cellClassName: 'mono text-dim table-id-cell', interactive: true,
      render: (l) => <span className="id-display"><span className="id-value" title={l.id}>{l.id}</span><CopyButton text={l.id} /></span>,
    },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      headerTitle: t('Open the menu in a row to view, edit, verify, sign in, drain or delete that login.'),
      render: (l) => <ActionMenu id={`login-${l.id}`} items={rowItems(l)} />,
    },
  ];

  const filtering = Object.values(applied).some(Boolean);
  const emptyNoFilters = loaded && !loadError && rows.length === 0 && !filtering && !loading;

  let placeholder: ReactNode | undefined;
  if (rows.length === 0) {
    if (loadError) placeholder = <ErrorState message={loadError} onRetry={() => void load()} />;
    else if (!loaded) placeholder = <LoadingIndicator compact label={t('Loading logins...')} />;
    else if (emptyNoFilters) {
      placeholder = (
        <EmptyState
          title={t('No logins yet: captains use the host default login. Add a login or discover existing ones.')}
          actions={canWrite ? (
            <>
              <button type="button" className="btn btn-primary btn-sm" onClick={() => setWizard({ open: true, step: 'host' })}>+ {t('Add login')}</button>
              <button type="button" className="btn btn-sm" onClick={() => setWizard({ open: true, step: 'harness' })}>{t('Discover existing logins')}</button>
            </>
          ) : undefined}
        >
          <p>{t('A login is one vendor account for one harness on one host. Bind captains to different logins to run them as different accounts and spread the limits.')}</p>
          {!canWrite && <p>{t('Ask a tenant administrator to add logins.')}</p>}
        </EmptyState>
      );
    }
  }

  return (
    <div>
      <PageHeader
        title={t('Logins')}
        subtitle={t('The vendor accounts captains run as: who each one is, whether it is signed in, and how much of its limits is left.')}
        actions={canWrite ? (
          <button type="button" className="btn btn-primary btn-sm" onClick={() => setWizard({ open: true, step: 'host' })} title={t('Add a vendor account: sign in to a new one, use an API key, import or adopt one already on a host.')}>+ {t('Add login')}</button>
        ) : undefined}
      />
      <ErrorModal error={error} onClose={() => setError('')} />
      {loadError && rows.length > 0 && <ErrorState message={loadError} onRetry={() => void load()} />}
      {summary && <LoginsSummaryStrip summary={summary} onShowSignedOut={() => set({ status: 'SignedOut' })} />}
      <DataTable
        tableKey="runtime-logins"
        wrapClassName="logins-table-wrap"
        ariaLabel={t('Logins')}
        columns={columns}
        rows={shown}
        rowKey={(l) => l.id}
        onRowClick={(l) => (canWrite ? actions.edit(l) : navigate(`/captains/logins/${encodeURIComponent(l.id)}`))}
        sort={{ field: sortField === 'name' ? 'name' : sortField, dir: sortDir, onSort }}
        pagination={{
          pageNumber, pageSize, totalPages: shownTotalPages, totalRecords,
          onPageChange: setPageNumber,
          onPageSizeChange: (size) => { setPageSize(size); setPageNumber(1); },
        }}
        onRefresh={reloadAll}
        refreshTitle="Reload the login list and usage now."
        loading={loading && !loaded}
        busy={loading && loaded}
        emptyMessage={t('No logins match the current filters.')}
        placeholder={placeholder}
      />
      <AddLoginWizard
        open={wizard.open}
        initialStep={wizard.step}
        onClose={() => setWizard((w) => ({ ...w, open: false }))}
        onCreated={() => { void reloadAll(); }}
        onBindCaptains={(login) => { setWizard((w) => ({ ...w, open: false })); setBinding(login); }}
      />
      <BindCaptainsDialog
        login={binding}
        hostLabel={binding ? hostLabel(binding) : ''}
        onClose={() => setBinding(null)}
        onBound={(bound, failed) => {
          if (bound > 0 && binding) pushToast(failed > 0 ? 'warning' : 'success', t('{{count}} captain(s) now run as {{name}}.', { count: bound, name: loginIdentity(binding) }));
          void reloadAll();
        }}
      />
      {actions.dialogs}
    </div>
  );
}
