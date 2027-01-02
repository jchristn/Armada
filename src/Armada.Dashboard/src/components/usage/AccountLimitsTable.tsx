import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { getUsageLatest } from 'armada-ai-client';
import { servedPageSize, pageAt, pageCount } from 'armada-ai-client/paging';
import { useLocale } from '../../context/LocaleContext';
import { useUsageRevision } from '../../context/WebSocketContext';
import { captainUsagePath, nextReset, reservationEstimateFor, viewKind } from '../../lib/usage';
import type { EnumerationResult, UsageSnapshotView } from 'armada-ai-client/types/models';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import UsageState from './UsageState';
import { useAutoRefresh } from '../../lib/useAutoRefresh';
import { usePersistedPageSize } from '../../lib/usePersistedPageSize';
import CopyButton from '../shared/CopyButton';
import UsageWindowBar from './UsageWindowBar';
import { loginsOfUsage, useCaptainLogins } from './useCaptainLogins';
import './UsageLogins.css';
import { loginIdentity } from '../../lib/runtimeLogins';
import { usageWindowGroup, usageWindowLabel } from '../../lib/usageWindowLabel';
import type { RuntimeLogin } from 'armada-ai-client/types/models';

interface AccountLimitsTableProps {
  refreshRevision?: number;
  provider?: string;
  accountKey?: string;
  /** Only the accounts this captain is a member of. */
  captainId?: string;
  hostId?: string;
}

/**
 * The direction to ask the server for. The Limits column sorts by the allowance left, and the server's limits field
 * sorts by the allowance used, so that one field is asked for the other way round.
 */
function serverSortDirection(sort: { field: string; dir: 'asc' | 'desc' }): 'ascending' | 'descending' {
  const ascending = sort.field === 'limits' ? sort.dir === 'desc' : sort.dir === 'asc';
  return ascending ? 'ascending' : 'descending';
}

/** Limits grouped by account and host: one row per account observation, member captains beneath it. */
export default function AccountLimitsTable({ provider, accountKey, captainId, hostId, refreshRevision = 0 }: AccountLimitsTableProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const revision = useUsageRevision();
  const [pageNumber, setPageNumber] = useState(1);
  const [storedPageSize, setPageSize] = usePersistedPageSize('usage-account-limits');
  // The most rows the server returned when asked for more. The stored choice stays, because other tables follow it.
  const [maximum, setMaximum] = useState(Number.MAX_SAFE_INTEGER);
  const pageSize = Math.min(maximum, storedPageSize);
  const requestVersion = useRef(0);
  const [sort, setSort] = useState<{ field: string; dir: 'asc' | 'desc' }>({ field: 'updated', dir: 'desc' });
  const [attempt, setAttempt] = useState(0);
  const [result, setResult] = useState<EnumerationResult<UsageSnapshotView> | null>(null);
  const [status, setStatus] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState('');
  const [groupByLogin, setGroupByLogin] = useState(false);
  const captainLogins = useCaptainLogins(revision);

  const filterKey = `${provider ?? ''}|${accountKey ?? ''}|${captainId ?? ''}|${hostId ?? ''}`;
  const [shownKey, setShownKey] = useState(filterKey);
  if (shownKey !== filterKey) {
    setShownKey(filterKey);
    setPageNumber(1);
  }

  const load = useCallback(async () => {
    const version = ++requestVersion.current;
    setStatus('loading');
    try {
      const data = await getUsageLatest({ provider: provider || undefined, accountKey: accountKey || undefined, captainId: captainId || undefined, hostId: hostId || undefined, ...pageAt(pageNumber, pageSize), sortBy: sort.field, sortDirection: serverSortDirection(sort) });
      if (version !== requestVersion.current) return;
      setResult(data);
      const served = servedPageSize(data, pageSize);
      if (served < pageSize) setMaximum(served);
      setError('');
      setStatus('ready');
    } catch (err: unknown) {
      if (version !== requestVersion.current) return;
      setError(err instanceof Error ? err.message : String(err));
      setStatus('error');
    }
  }, [provider, accountKey, captainId, hostId, pageNumber, pageSize, sort]);
  useEffect(() => {
    void load();
    return () => { requestVersion.current++; };
  }, [load, revision, attempt, refreshRevision]);
  const { seconds, setSeconds } = useAutoRefresh('usage-account-limits', () => { void load(); });

  const fetched = result?.objects ?? [];
  const rowLogins = (view: UsageSnapshotView): RuntimeLogin[] => loginsOfUsage(view, captainLogins);
  const groupKey = (view: UsageSnapshotView): string => { const l = rowLogins(view)[0]; return l ? loginIdentity(l).toLowerCase() : '\uffff'; };
  const rows = groupByLogin ? [...fetched].sort((a, b) => groupKey(a).localeCompare(groupKey(b))) : fetched;
  const hasLogins = captainLogins.byCaptain.size > 0;
  // A window of a model group is named with its group, because the account has one pair of limits per group.
  const resetName = (limit: UsageSnapshotView['windows'][number]): string => (usageWindowGroup(limit) ? usageWindowLabel(limit, t) : limit.name);

  const columns: DataTableColumn<UsageSnapshotView>[] = [
    {
      key: 'captains', sortKey: 'captainId',
      label: t('Captain'),
      required: true,
      interactive: true,
      render: (view) => (
        <ul className="usage-member-list">
          {(view.captainIds ?? []).map((id, index) => {
            const name = view.captainNames?.[index];
            return <li key={id}><span className="id-display"><Link to={captainUsagePath(id)} className={name ? undefined : 'mono'} title={name ? `${id}. ${t('Open this captain\'s usage section.')}` : t('Open this captain\'s usage section.')}>{name || id}</Link><CopyButton text={id} /></span></li>;
          })}
        </ul>
      ),
    },
    ...(!hasLogins ? [] : [{
      key: 'login', label: t('Login'), interactive: true,
      headerTitle: t('The runtime login the member captains run as. Captains without one use the host default login.'),
      render: (view) => {
        const logins = rowLogins(view);
        if (logins.length === 0) return <span className="text-dim">{t('Host default login')}</span>;
        return (
          <ul className="usage-member-list">
            {logins.map((login) => <li key={login.id}><Link to={`/captains/logins/${encodeURIComponent(login.id)}`} title={login.name}>{loginIdentity(login)}</Link></li>)}
          </ul>
        );
      },
    } as DataTableColumn<UsageSnapshotView>]),
    {
      key: 'host', sortKey: 'hostId', label: t('Host ID'), interactive: true,
      render: (view) => {
        const host = view.harborId ?? view.hostId;
        return host ? <span className="id-display"><span className="mono" title={host}>{host}</span><CopyButton text={host} /></span> : '-';
      },
    },
    { key: 'runtime', sortKey: 'runtime', label: t('Runtime'), render: (view) => view.runtime },
    {
      key: 'limits', sortKey: 'limits',
      label: t('Limits'),
      headerTitle: t('Sorts by how much of the tightest limit is left. Ascending shows the account with the least left first.'),
      className: 'usage-limits-cell',
      render: (view) => {
        const kind = viewKind(view);
        if (view.windows.length === 0) {
          return <span className="text-dim">{kind === 'unsupported' ? (view.capabilityReason || t('Not available for this runtime')) : kind === 'authMissing' ? t('Sign-in needed') : t('No limit windows reported')}</span>;
        }
        return (
          <div className="usage-limits-bars">
            {view.windows.map((window) => (
              <UsageWindowBar key={`${window.name}-${window.model ?? ''}`} window={window} stale={kind === 'stale' || kind === 'failed'}
                estimate={reservationEstimateFor(view, window)} />
            ))}
            {kind === 'unsupported' && view.capabilityReason && <p className="text-dim">{view.capabilityReason}</p>}
            {view.reservationUncertain && <p className="text-dim usage-window-estimate">{t('usageSelection.reservations.uncertain')}</p>}
          </div>
        );
      },
    },
    {
      key: 'observed', sortKey: 'updated',
      label: t('Updated'),
      cellTitle: (view) => (view.observedUtc ? formatDateTime(view.observedUtc) : undefined),
      render: (view) => (view.observedUtc ? formatRelativeTime(view.observedUtc) : <span className="text-dim">{t('Never')}</span>),
    },
    {
      key: 'resets', sortKey: 'resets',
      label: t('Resets'),
      headerTitle: t('When the soonest of this account\'s limit windows resets. Accounts that report no reset time sort last.'),
      cellTitle: (view) => {
        const next = nextReset(view);
        return next ? `${resetName(next.window)}: ${formatDateTime(next.resetsUtc)}` : undefined;
      },
      render: (view) => {
        const next = nextReset(view);
        if (!next) return <span className="text-dim">{t('Not reported')}</span>;
        return <span>{formatRelativeTime(next.resetsUtc)} <span className="text-dim">({resetName(next.window)})</span></span>;
      },
    },
    {
      key: 'interval', sortKey: 'interval', defaultHidden: true,
      label: t('Interval'),
      headerTitle: t('Requested and effective capture interval for this account. Captains that share the account share one schedule.'),
      cellTitle: (view) => t('Every {{effective}}s (requested {{requested}}s)', { effective: view.effectiveIntervalSeconds, requested: view.requestedIntervalSeconds }),
      render: (view) => `${view.effectiveIntervalSeconds}s`,
    },
  ];


  return (
    <>
    {status === 'error' && <div role="alert"><UsageState kind="error" onRetry={() => setAttempt((n) => n + 1)} /><p className="text-dim">{error}</p></div>}
    <DataTable
      tableKey="usage-account-limits"
      // 1: Interval moved out of the default columns (1.7.0); saved choices from before hide it once.
      columnsVersion={1}
      className="request-history-table"
      autoRefresh={{ seconds, onChange: setSeconds }}
      onRefresh={load}
      sort={{ ...sort, onSort: (field) => { setSort((previous) => ({ field, dir: previous.field === field && previous.dir === 'asc' ? 'desc' : 'asc' })); setPageNumber(1); } }}
      ariaLabel={t('Limits grouped by account and host')}
      columns={columns}
      rows={rows}
      rowClassName={groupByLogin ? (view) => { const index = rows.indexOf(view); return index > 0 && groupKey(rows[index - 1]) !== groupKey(view) ? 'usage-login-group-start' : undefined; } : undefined}
      toolbarExtra={hasLogins ? (
        <label className="checkbox-row usage-group-by-login" title={t('Order this page by the login its captains run as, so each login\'s accounts sit together.')}>
          <input type="checkbox" checked={groupByLogin} onChange={(e) => setGroupByLogin(e.target.checked)} />
          <span>{t('Group by login')}</span>
        </label>
      ) : undefined}
      rowKey={(view) => view.accountId ?? view.id ?? `${view.hostId}|${view.runtime}|${view.provider}|${view.accountKey}`}
      loading={status === 'loading' && !result}
      placeholder={status === 'loading' && !result ? <UsageState kind="loading" /> : undefined}
      emptyMessage={status === 'error' ? <UsageState kind="error" compact /> :
        <div className="usage-limits-empty">
          <strong>{t('No account usage has been captured yet')}</strong>
          <p className="text-dim">{t('Turn on usage capture in Settings and on each captain. Until an observation is stored, consumption is unknown, not zero.')}</p>
        </div>
      }
      wrapClassName="request-history-table-wrap"
      pagination={{
        pageNumber,
        pageSize,
        totalMs: result?.totalMs,
        totalPages: pageCount(result?.totalRecords, pageSize),
        totalRecords: result?.totalRecords ?? 0,
        onPageChange: setPageNumber,
        onPageSizeChange: (size) => { setPageSize(size); setPageNumber(1); },
      }}
    />
    </>
  );
}
