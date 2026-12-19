import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { apiErrorMessage, enumerateAuthority, previewAuthority } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityItem, AuthorityPreview, Employee, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permissionName, scopeText } from '../../lib/approvals';
import { isGivenPermission } from '../../lib/executives';
import { authorityUseText, canPassDown } from '../../lib/organization';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { usePlaceNames } from '../../lib/usePlaceNames';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';
import SecretGrants from '../vault/SecretGrants';
import AuthorityPreviewPanel from './AuthorityPreviewPanel';
import GrantAuthorityDialog from './GrantAuthorityDialog';
import RevokeAuthorityDialog from './RevokeAuthorityDialog';

const STATE_TEXT: Record<string, string> = {
  Active: 'In force.',
  Expired: 'It ended by itself.',
  Revoked: 'Somebody took it back.',
  Stopped: 'The person who gave it may no longer do this, or the permission it came from has ended.',
};

/** What an employee may do without asking, each permission behind it, and the ways to give one or take it back. */
export default function EmployeeAuthorityTab({ employee }: { employee: Employee }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [params, setParams] = useSearchParams();
  const wanted = params.get('item');
  // A checklist links here with the permission that is missing.
  const asked = params.get('give');
  const askedKind = isGivenPermission(asked) ? asked : undefined;
  const [preview, setPreview] = useState<AuthorityPreview | null>(null);
  const [error, setError] = useState('');
  const [granting, setGranting] = useState(askedKind !== undefined);
  const [revoking, setRevoking] = useState<AuthorityItem | null>(null);
  const [passable, setPassable] = useState<AuthorityItem[] | null>(null);
  const [passableError, setPassableError] = useState('');
  const userName = useUserNames();
  const read = useCallback((page: PageParams) => enumerateAuthority(employee.id, page), [employee.id]);
  const table = useServerTable(read, 'employee-authority', t('The permissions could not be read.'));
  const employeeName = useEmployeeNames(table.rows.map((row) => row.grantedByEmployeeId));

  const load = useCallback(async () => {
    setError('');
    try {
      setPreview(await previewAuthority(employee.id));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Failed to load what this employee may do.')));
    }
  }, [employee.id, t]);
  useEffect(() => { void load(); }, [load]);
  const loadPassable = useCallback(() => {
    listAll((page) => enumerateAuthority(employee.id, page)).then((all) => { setPassable(all.objects.filter(canPassDown)); setPassableError(''); })
      .catch((err: unknown) => setPassableError(apiErrorMessage(err, t('The permissions could not be read.'))));
  }, [employee.id, t]);
  useEffect(() => { loadPassable(); }, [loadPassable]);

  const closeGranting = () => { setGranting(false); if (asked) setParams((current) => { const next = new URLSearchParams(current); next.delete('give'); next.delete('registry'); return next; }, { replace: true }); };
  const changed = () => { closeGranting(); setRevoking(null); void load(); void table.reload(); loadPassable(); };
  const nameOf = usePlaceNames([...table.rows, ...(passable ?? [])].flatMap((item) => item.scopes));
  const columns: DataTableColumn<AuthorityItem>[] = [
    { key: 'kind', label: t('Permission'), required: true, render: (row) => <strong>{permissionName(t, row.kind)}</strong> },
    {
      key: 'where', label: t('Where'),
      render: (row) => [scopeText(t, row.scopes, nameOf), row.headcountLimit != null && t('at most {{count}} employees', { count: row.headcountLimit }), row.parallelLimit != null && t('at most {{count}} at a time', { count: row.parallelLimit }), row.delegable && t('may be passed on')].filter(Boolean).join(', '),
    },
    { key: 'by', label: t('Given by'), render: (row) => userName(row.grantedByUserId) ?? employeeName(row.grantedByEmployeeId) ?? row.grantedByUserId ?? row.grantedByEmployeeId ?? '-' },
    { key: 'since', label: t('Since'), cellClassName: 'text-dim cell-nowrap', render: (row) => formatDateTime(row.createdUtc) },
    { key: 'ends', label: t('Ends'), cellClassName: 'text-dim cell-nowrap', render: (row) => (row.expiresUtc ? formatDateTime(row.expiresUtc) : t('Until you take it back')) },
    { key: 'reason', label: t('Reason'), defaultHidden: true, render: (row) => row.reason || '-' },
    {
      key: 'use', label: t('Use'), headerTitle: t('Whether a person gave it from an approval card, and when the employee last acted on it.'),
      render: (row) => (
        <span className="authority-use">
          {authorityUseText(row).map((note) => <span key={note} className="tag">{t(note)}</span>)}
          {row.lastUsedUtc && <span className="text-dim" title={formatDateTime(row.lastUsedUtc)}>{t('Last used {{time}}', { time: formatRelativeTime(row.lastUsedUtc) })}</span>}
        </span>
      ),
    },
    { key: 'state', label: t('Status'), render: (row) => <StatusBadge status={row.state} title={t(STATE_TEXT[row.state] ?? '')} /> },
    { key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right', render: (row) => row.state === 'Active' && <button type="button" className="btn btn-sm" onClick={() => setRevoking(row)}>{t('Take back')}</button> },
  ];

  return (
    <div className="authority-sections">
      {error ? <ErrorState message={error} onRetry={() => void load()} /> : preview ? <div className="card authority-tab"><AuthorityPreviewPanel preview={preview} /></div> : <LoadingState />}
      <section>
        <div className="authority-sections-head">
          <h3>{t('Permissions given')}</h3>
          {employee.status !== 'Retired' && <button type="button" className="btn btn-primary btn-sm" onClick={() => setGranting(true)} title={t('Let it do something without asking you.')}>{t('Give a permission')}</button>}
        </div>
        {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
        <DataTable
          tableKey="employee-authority" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload}
          rowClassName={(row) => (row.id === wanted ? 'is-wanted-row' : undefined)} ariaLabel={t('Permissions given')}
          emptyMessage={t('Nothing is given. It asks before it does anything but read.')}
        />
      </section>
      <SecretGrants employee={employee} canGive={employee.status !== 'Retired' && employee.runtimeKind === 'Local'} />
      <section aria-labelledby="authority-pass-down">
        <h3 id="authority-pass-down">{t('What it could pass down')}</h3>
        <p className="text-dim">{t('Permissions that may be passed on. A manager can give these to an employee below it, and never more than it holds.')}</p>
        {passableError ? <ErrorState message={passableError} onRetry={loadPassable} />
          : passable === null ? <LoadingState />
          : passable.length === 0 ? <p className="text-dim">{t('Nothing. Every permission it holds stays with it.')}</p>
            : <ul className="authority-pass-down">{passable.map((item) => <li key={item.id}><strong>{permissionName(t, item.kind)}</strong> <span className="text-dim">{scopeText(t, item.scopes, nameOf)}</span></li>)}</ul>}
      </section>
      {granting && <GrantAuthorityDialog employee={employee} kind={askedKind} registryId={params.get('registry') ?? undefined} onClose={closeGranting} onGranted={changed} />}
      {revoking && <RevokeAuthorityDialog item={revoking} employeeName={employee.name} onClose={() => setRevoking(null)} onRevoked={changed} />}
    </div>
  );
}
