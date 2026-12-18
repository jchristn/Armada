import { useEffect, useState, useMemo, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { apiErrorMessage, listDocks, deleteDock, listCaptains, listVessels } from 'armada-ai-client';
import { listAll, pageAt, pageCount } from 'armada-ai-client/paging';
import type { Dock, Captain, Vessel } from 'armada-ai-client/types/models';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import ActionMenu from '../components/shared/ActionMenu';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import JsonViewer from '../components/shared/JsonViewer';
import RecordDetailModal from '../components/shared/RecordDetailModal';
import CopyButton from '../components/shared/CopyButton';
import UserScopeFilter from '../components/shared/UserScopeFilter';
import { useAutoRefresh } from '../lib/useAutoRefresh';
import PageHeader from '../components/shared/PageHeader';
import ErrorModal from '../components/shared/ErrorModal';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { useResourceTable } from '../lib/useResourceTable';
import { usePersistedPageSize } from '../lib/usePersistedPageSize';
import { useDeleteProgress } from '../lib/useDeleteProgress';

export default function Docks() {
  const navigate = useNavigate();
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const deletion = useDeleteProgress();
  const [docks, setDocks] = useState<Dock[]>([]);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [loading, setLoading] = useState(true);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState('');

  // Pagination (server-side)
  const [pageNumber, setPageNumber] = useState(1);
  const [userScope, setUserScope] = useState('');
  const [pageSize, setPageSize] = usePersistedPageSize('docks', 25);
  const [totalPages, setTotalPages] = useState(1);
  const [totalRecords, setTotalRecords] = useState(0);

  // JSON viewer
  const [jsonData, setJsonData] = useState<{ open: boolean; title: string; data: unknown }>({ open: false, title: '', data: null });

  // View detail modal
  const [viewRecord, setViewRecord] = useState<Record<string, unknown> | null>(null);

  // Confirm dialog
  const [confirm, setConfirm] = useState<{ open: boolean; title: string; message: string; onConfirm: () => void }>({ open: false, title: '', message: '', onConfirm: () => {} });

  const table = useResourceTable({
    rows: docks,
    getId: (d) => d.id,
    columnValues: {
      branchName: (d) => (d.branchName ?? '').toLowerCase(),
      worktreePath: (d) => (d.worktreePath ?? '').toLowerCase(),
      active: (d) => (d.active ? 1 : 0),
      createdUtc: (d) => d.createdUtc,
    },
    initialSortField: 'createdUtc',
    initialSortDir: 'desc',
    initialPageSize: 25,
  });

  const captainName = useCallback((id: string | null) => {
    if (!id) return '-';
    const c = captains.find(c => c.id === id);
    return c?.name || id.substring(0, 8);
  }, [captains]);

  const vesselName = useCallback((id: string | null) => {
    if (!id) return '-';
    const v = vessels.find(v => v.id === id);
    return v?.name || id.substring(0, 8);
  }, [vessels]);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const result = await listDocks({ ...pageAt(pageNumber, pageSize), filters: userScope ? { userId: userScope } : undefined });
      setDocks(result.objects || []);
      setTotalPages(pageCount(result.totalRecords, pageSize));
      setTotalRecords(result.totalRecords || 0);
      table.setSelected([]);
      setError('');
    } catch {
      setError(t('Failed to load docks.'));
    } finally {
      setLoading(false);
      setLoaded(true);
    }
  }, [pageNumber, pageSize, userScope, t]);

  useEffect(() => { load(); }, [load]);
  const { seconds: refreshSeconds, setSeconds: setRefreshSeconds } = useAutoRefresh('docks', load);

  useEffect(() => {
    listAll(listCaptains).then(r => setCaptains(r.objects || [])).catch(() => {});
    listAll(listVessels).then(r => setVessels(r.objects || [])).catch(() => {});
  }, []);

  // Delete
  function handleDelete(id: string) {
    setConfirm({
      open: true,
      title: t('Delete Dock'),
      message: t('Delete dock {{id}}? This will clean up the git worktree and cannot be undone.', { id }),
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        if (!(await deletion.run({ kind: 'dock', action: () => deleteDock(id), errorMessage: (err) => apiErrorMessage(err, t('Delete failed.')) }))) return;
        pushToast('warning', t('Dock {{id}} deleted.', { id }));
        load();
      },
    });
  }

  function handleBulkDelete() {
    setConfirm({
      open: true,
      title: t('Delete Selected Docks'),
      message: t('Delete {{count}} selected dock(s)? This will clean up the git worktrees and cannot be undone.', { count: table.selected.length }),
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        const ids = [...table.selected];
        table.setSelected([]);
        let failed = 0;
        if (!(await deletion.run({
          kind: 'dock',
          count: ids.length,
          action: async () => {
            failed = 0;
            for (const id of ids) {
              try { await deleteDock(id); } catch { failed++; }
            }
          },
        }))) return;
        const deleted = ids.length - failed;
        if (deleted > 0) {
          pushToast(failed > 0 ? 'warning' : 'success', failed > 0
            ? t('Deleted {{deleted}} docks. {{failed}} failed.', { deleted, failed })
            : t('Deleted {{deleted}} docks.', { deleted }));
        }
        if (failed > 0) setError(t('Deleted {{deleted}} docks, {{failed}} failed.', { deleted: ids.length - failed, failed }));
        load();
      },
    });
  }

  const columns: DataTableColumn<Dock>[] = [
    {
      key: 'id', label: t('ID'), headerTitle: t('Dock ID (dck_...), used by the CLI, API and MCP tools.'), required: true, cellClassName: 'mono text-dim table-id-cell',
      render: (d) => (
        <span className="id-display">
          <span className="id-value" title={d.id}>{d.id}</span>
          <CopyButton text={d.id} onClick={e => e.stopPropagation()} />
        </span>
      ),
    },
    {
      key: 'vessel', label: t('Vessel'), headerTitle: t('Repository this worktree was created from. Click to open the vessel.'), interactive: true,
      render: (d) => d.vesselId ? <a href="#" onClick={e => { e.preventDefault(); navigate(`/vessels/${d.vesselId}`); }}>{vesselName(d.vesselId)}</a> : '-',
    },
    {
      key: 'captain', label: t('Captain'), headerTitle: t('Captain currently using this dock. A dash means it is not assigned. Click to open the captain.'), interactive: true,
      render: (d) => d.captainId ? <a href="#" onClick={e => { e.preventDefault(); navigate(`/captains/${d.captainId}`); }}>{captainName(d.captainId)}</a> : '-',
    },
    {
      key: 'branchName', label: t('Branch'), sortKey: 'branchName', headerTitle: t('Branch checked out in the worktree, usually the mission branch. Click to sort; type in the box below to filter.'),
      cellClassName: 'mono text-dim table-url-cell',
      clearFilter: () => table.setColFilter('branchName', ''),
      filter: <input type="text" className="col-filter" aria-label={t('Branch')} value={table.colFilters.branchName ?? ''} onChange={e => table.setColFilter('branchName', e.target.value)} placeholder={t('Filter...')} />,
      render: (d) => d.branchName ? (
        <span className="id-display">
          <span className="url-value" title={d.branchName}>{d.branchName}</span>
          <CopyButton text={d.branchName} onClick={e => e.stopPropagation()} />
        </span>
      ) : '-',
    },
    {
      key: 'worktreePath', label: t('Worktree Path'), headerTitle: t('Folder holding the git worktree, on the Admiral host or on the Harbor that owns the dock. Type in the box below to filter.'), cellClassName: 'mono text-dim', cellTitle: (d) => d.worktreePath || '',
      clearFilter: () => table.setColFilter('worktreePath', ''),
      filter: <input type="text" className="col-filter" aria-label={t('Worktree Path')} value={table.colFilters.worktreePath ?? ''} onChange={e => table.setColFilter('worktreePath', e.target.value)} placeholder={t('Filter...')} />,
      render: (d) => <span className="cell-clip"><span>{d.worktreePath || '-'}</span></span>,
    },
    { key: 'active', label: t('Active'), sortKey: 'active', headerTitle: t('Whether the dock is active and usable by a captain.'), render: (d) => (d.active ? t('Yes') : t('No')) },
    {
      key: 'created', label: t('Created'), sortKey: 'createdUtc', headerTitle: t('When the dock was provisioned. Hover a cell for the exact time; click to sort.'),
      cellClassName: 'text-dim cell-nowrap', cellTitle: (d) => formatDateTime(d.createdUtc),
      render: (d) => formatRelativeTime(d.createdUtc),
    },
    {
      key: 'actions', label: t('Actions'), headerTitle: t('Open, inspect or delete a dock.'), fixed: true, interactive: true, className: 'text-right',
      render: (d) => (
        <ActionMenu id={`dock-${d.id}`} items={[
          { label: 'View Detail', title: 'Open the dock page with its branch, worktree path and starting point.', onClick: () => navigate(`/docks/${d.id}`) },
          { label: 'View JSON', title: 'Show the raw dock record as JSON.', onClick: () => setJsonData({ open: true, title: `${t('Dock')}: ${d.id}`, data: d }) },
          { label: 'Delete', title: 'Remove this dock and its worktree folder after you confirm. Commits on its branch stay in the repository; uncommitted files in the worktree are lost. Refused while a captain is using it.', danger: true, onClick: () => handleDelete(d.id) },
        ]} />
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title={t('Docks')}
        subtitle={t('Git worktrees provisioned for captains. Docks are system-managed and track branch activity.')}
        actions={(
          <>
            <UserScopeFilter value={userScope} onChange={(id) => { setUserScope(id); setPageNumber(1); }} />
            {table.selected.length > 0 && (
              <button className="btn btn-sm btn-danger" onClick={handleBulkDelete} title={t('Remove every checked dock and its worktree folder after you confirm. Branches are kept; uncommitted files are lost. Docks in use by a captain are skipped.')}>
                {t('Delete Selected')} ({table.selected.length})
              </button>
            )}
          </>
        )}
      />

      <ErrorModal error={error} onClose={() => setError('')} />

      <JsonViewer open={jsonData.open} title={jsonData.title} data={jsonData.data} onClose={() => setJsonData({ open: false, title: '', data: null })} />
      <RecordDetailModal
        open={!!viewRecord}
        title={viewRecord ? `${t('Dock')}: ${String(viewRecord.branchName || viewRecord.id || '')}` : ''}
        subtitle={viewRecord ? String(viewRecord.worktreePath || '') : undefined}
        record={viewRecord}
        onClose={() => setViewRecord(null)}
      />
      <ConfirmDialog open={confirm.open} title={confirm.title} message={confirm.message}
        onConfirm={confirm.onConfirm} onCancel={() => setConfirm(c => ({ ...c, open: false }))} />
      {deletion.dialog}

      <DataTable
        tableKey="docks"
        columns={columns}
        rows={table.sorted}
        rowKey={(d) => d.id}
        onRowClick={(d) => setViewRecord(d as unknown as Record<string, unknown>)}
        sort={table.sortState}
        pagination={{
          pageNumber, pageSize, totalPages, totalRecords,
          onPageChange: (p) => setPageNumber(p),
          onPageSizeChange: (size) => { setPageSize(size); setPageNumber(1); },
        }}
        autoRefresh={{ seconds: refreshSeconds, onChange: setRefreshSeconds }}
        onRefresh={load}
        refreshTitle={t('Reload the dock list now.')}
        selection={{
          isSelected: (d) => table.selected.includes(d.id),
          onToggle: (d) => table.toggleSelect(d.id),
          allSelected: table.allSelected,
          onToggleAll: (checked) => (checked ? table.selectAll() : table.clearSelection()),
          selectAllLabel: t('Select all docks'),
          rowLabel: () => t('Select this dock'),
        }}
        loading={loading}
        emptyMessage={t('No docks match the current filters.')}
        placeholder={docks.length > 0 ? undefined : !loaded ? <LoadingIndicator compact label={t('Loading...')} /> : <p className="text-dim">{t('No docks found.')}</p>}
      />
    </div>
  );
}
