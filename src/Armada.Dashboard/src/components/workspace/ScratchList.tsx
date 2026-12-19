import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { apiErrorMessage, cleanScratchWorkspace, enumerateScratchWorkspaces } from 'armada-ai-client';
import type { PageParams, ScratchWorkspace } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { formatBytes } from '../../lib/format';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { SCRATCH_KIND_TEXT, SCRATCH_STATUS_TEXT, scratchHref } from '../../lib/workspaceKinds';
import EmployeeRef from '../employees/EmployeeRef';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import ErrorModal from '../shared/ErrorModal';
import { ErrorState } from '../shared/StateBlocks';

/** The directories of work that has no repository, newest first. One that is cleaned up leaves only its record. */
export default function ScratchList() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const [showCleaned, setShowCleaned] = useState(false);
  const read = useCallback((page: PageParams) => enumerateScratchWorkspaces({ ...page, ...(showCleaned ? {} : { status: 'Ready' as const }) }), [showCleaned]);
  const table = useServerTable(read, 'scratch-workspaces', t('The scratch directories could not be read.'));
  useLiveRefresh(['mission.'], () => void table.reload());
  const employeeName = useEmployeeNames(table.rows.map((row) => row.employeeId));
  const [cleaning, setCleaning] = useState<ScratchWorkspace | null>(null);
  const [error, setError] = useState('');
  const mayClean = (row: ScratchWorkspace) => row.status !== 'Cleaned' && (isAdmin || isTenantAdmin || (!!row.userId && row.userId === user?.user?.id));

  async function clean(row: ScratchWorkspace) {
    setCleaning(null);
    try {
      await cleanScratchWorkspace(row.id);
      pushToast('warning', t('The directory is removed.'));
      void table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The directory could not be removed.')));
    }
  }

  const columns: DataTableColumn<ScratchWorkspace>[] = [
    { key: 'made', label: t('Created'), required: true, cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => (row.status === 'Ready' ? <Link to={scratchHref(row.id)}>{formatRelativeTime(row.createdUtc)}</Link> : formatRelativeTime(row.createdUtc)) },
    { key: 'mission', label: t('Mission'), interactive: true, render: (row) => (row.missionId ? <Link to={`/missions/${encodeURIComponent(row.missionId)}`} className="mono">{row.missionId}</Link> : <span className="text-dim">-</span>) },
    { key: 'employee', label: t('Employee'), interactive: true, render: (row) => <EmployeeRef name={employeeName(row.employeeId) ?? row.employeeId} id={row.employeeId} /> },
    { key: 'kind', label: t('Whose'), render: (row) => t(SCRATCH_KIND_TEXT[row.kind] ?? row.kind) },
    { key: 'status', label: t('Status'), cellTitle: (row) => row.note ?? undefined, render: (row) => t(SCRATCH_STATUS_TEXT[row.status] ?? row.status) },
    { key: 'size', label: t('Size'), headerTitle: t('Measured when its mission ends.'), render: (row) => (row.measuredUtc ? t('{{used}} of {{limit}}', { used: formatBytes(row.bytesUsed), limit: formatBytes(row.maxBytes) }) : <span className="text-dim">-</span>) },
    { key: 'until', label: t('Kept until'), cellTitle: (row) => formatDateTime(row.expiresUtc), render: (row) => (row.status === 'Cleaned' ? <span className="text-dim">-</span> : row.expiresUtc ? formatRelativeTime(row.expiresUtc) : row.kind === 'Persistent' ? t('Somebody removes it') : t('{count, plural, one {# day after its work ends} other {# days after its work ends}}', { count: row.retentionDays })) },
    { key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right', render: (row) => mayClean(row) && <button type="button" className="btn btn-sm" onClick={() => setCleaning(row)} aria-label={t('Remove the directory of {{name}}', { name: row.missionId ?? row.id })}>{t('Remove')}</button> },
  ];

  return (
    <section aria-labelledby="scratch-heading">
      <h3 id="scratch-heading">{t('Scratch directories')}</h3>
      <p className="text-dim">{t('Work that needs files and no repository runs in a directory of its own. The files are removed after a while; what is worth keeping is stored as an artifact on the mission.')}</p>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="scratch-workspaces" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(scratchHref(row.id))} isRowClickable={(row) => row.status === 'Ready'} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Scratch directories')}
        toolbarExtra={<label className="checkbox-row table-toolbar-check"><input type="checkbox" checked={showCleaned} onChange={(event) => setShowCleaned(event.target.checked)} /> {t('Show removed ones')}</label>}
        emptyMessage={t('There are none. Choose "Files, no repository" in Dispatch to start such work.')} />
      <ConfirmDialog open={cleaning !== null} title={t('Remove this directory?')} message={t('Its files are gone for good. Artifacts stored from it stay.')} confirmLabel={t('Remove')} danger onConfirm={() => { if (cleaning) void clean(cleaning); }} onCancel={() => setCleaning(null)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </section>
  );
}
