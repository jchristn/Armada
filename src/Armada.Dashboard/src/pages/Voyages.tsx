import { useEffect, useState, useMemo, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { listVoyages, cancelVoyage, purgeVoyage, getVoyageStatus } from 'armada-ai-client';
import { listFilters, VOYAGE_STATUSES } from '../lib/listFilters';
import { pageAt, pageCount } from 'armada-ai-client/paging';
import type { Voyage, VoyageCancelResult } from 'armada-ai-client/types/models';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import AdminOnly from '../components/shared/AdminOnly';
import ActionMenu from '../components/shared/ActionMenu';
import StatusBadge from '../components/shared/StatusBadge';
import EvaluationBadge from '../components/shared/EvaluationBadge';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import JsonViewer from '../components/shared/JsonViewer';
import RecordDetailModal from '../components/shared/RecordDetailModal';
import CopyButton from '../components/shared/CopyButton';
import ListSearch from '../components/shared/ListSearch';
import UserScopeFilter from '../components/shared/UserScopeFilter';
import { useAutoRefresh } from '../lib/useAutoRefresh';
import PageHeader from '../components/shared/PageHeader';
import ContinuingMissionsDialog, { cancelRemainder, type CancelRemainder } from '../components/voyages/ContinuingMissionsDialog';
import ErrorModal from '../components/shared/ErrorModal';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { useResourceTable } from '../lib/useResourceTable';
import { findLandingMode, getVoyageLandingModes } from '../lib/vesselForm';
import { reconcileServerPage, useListRequestGuard } from '../lib/serverPage';
import { usePersistedPageSize } from '../lib/usePersistedPageSize';
import { useDeleteProgress } from '../lib/useDeleteProgress';

export default function Voyages() {
  const navigate = useNavigate();
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const deletion = useDeleteProgress();
  const landingModes = getVoyageLandingModes(t);
  const { pushToast } = useNotifications();
  const [voyages, setVoyages] = useState<Voyage[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [deleting, setDeleting] = useState(false);

  // Pagination (server-side)
  const [pageNumber, setPageNumber] = useState(1);
  const [userScope, setUserScope] = useState('');
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [pageSize, setPageSize] = usePersistedPageSize('voyages', 25);
  const [totalPages, setTotalPages] = useState(1);
  const [totalRecords, setTotalRecords] = useState(0);

  // JSON viewer
  const [jsonData, setJsonData] = useState<{ open: boolean; title: string; data: unknown }>({ open: false, title: '', data: null });

  // Row-click view modal
  const [viewRecord, setViewRecord] = useState<Record<string, unknown> | null>(null);

  // Confirm dialog
  const [confirm, setConfirm] = useState<{ open: boolean; title: string; message: string; confirmLabel?: string; danger?: boolean; onConfirm: () => void }>({ open: false, title: '', message: '', onConfirm: () => {} });

  const table = useResourceTable({
    rows: voyages,
    getId: (v) => v.id,
    columnValues: {
      title: (v) => v.title.toLowerCase(),
      status: (v) => (v.status ?? '').toLowerCase(),
      createdUtc: (v) => v.createdUtc,
      completedUtc: (v) => v.completedUtc ?? '',
      lastUpdateUtc: (v) => v.lastUpdateUtc,
    },
    initialSortField: 'createdUtc',
    initialSortDir: 'desc',
    initialPageSize: 25,
  });

  const beginListRequest = useListRequestGuard();

  const load = useCallback(async () => {
    const request = beginListRequest();
    try {
      setLoading(true);
      const result = await listVoyages({ ...pageAt(pageNumber, pageSize), filters: listFilters({ search, status: statusFilter, userId: userScope }) });
      if (!request.isCurrent()) return;
      const decision = reconcileServerPage(pageNumber, pageCount(result.totalRecords, pageSize));
      if (!decision.accept) {
        setPageNumber(decision.pageNumber);
        return;
      }
      setVoyages(result.objects || []);
      setTotalPages(decision.totalPages);
      setTotalRecords(result.totalRecords || 0);
      setError('');
    } catch {
      if (request.isCurrent()) setError(t('Failed to load voyages.'));
    } finally {
      if (request.isCurrent()) setLoading(false);
    }
  }, [beginListRequest, pageNumber, pageSize, search, statusFilter, userScope, t]);

  useEffect(() => { load(); }, [load]);

  const { seconds: refreshSeconds, setSeconds: setRefreshSeconds } = useAutoRefresh('voyages', load);

  // Actions
  const [remainder, setRemainder] = useState<CancelRemainder | null>(null);
  function handleCancel(id: string, title: string) {
    setConfirm({
      open: true,
      title: t('Cancel Voyage'),
      message: t('Cancel voyage "{{title}}"? Missions that wait are cancelled. Missions that already run go on.', { title }),
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        try {
          const result = await cancelVoyage(id);
          pushToast('warning', t('Voyage "{{title}}" cancelled.', { title }));
          setRemainder(cancelRemainder([result]));
          load();
        } catch { setError(t('Cancel failed.')); }
      },
    });
  }

  function handleDelete(id: string, title: string) {
    setConfirm({
      open: true,
      title: t('Delete Voyage'),
      confirmLabel: 'Delete',
      danger: true,
      message: t('Delete voyage "{{title}}"? This will permanently remove the voyage and all associated missions. This cannot be undone.', { title }),
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        if (!(await deletion.run({ kind: 'voyagePurge', action: () => purgeVoyage(id) }))) return;
        pushToast('warning', t('Voyage "{{title}}" deleted.', { title }));
        load();
      },
    });
  }

  function handleBulkCancel() {
    setConfirm({
      open: true,
      title: t('Cancel Selected Voyages'),
      message: `${t('Cancel {{count}} selected voyage(s)?', { count: table.selected.length })} ${t('Missions that wait are cancelled. Missions that already run go on.')}`,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        const ids = [...table.selected];
        table.setSelected([]);
        let failed = 0;
        const results: VoyageCancelResult[] = [];
        for (const id of ids) {
          try { results.push(await cancelVoyage(id)); } catch { failed++; }
        }
        setRemainder(cancelRemainder(results));
        const success = ids.length - failed;
        if (success > 0) {
          pushToast(failed > 0 ? 'warning' : 'success', failed > 0
            ? t('Voyages cancelled: {{success}}. Failed: {{failed}}.', { success, failed })
            : t('Voyages cancelled: {{success}}.', { success }));
        }
        if (failed > 0) setError(t('Voyages cancelled: {{success}}. Failed: {{failed}}.', { success: ids.length - failed, failed }));
        load();
      },
    });
  }

  function handleBulkDelete() {
    const ids = [...table.selected];
    setConfirm({
      open: true,
      title: t('Delete Multiple Voyages'),
      message: t('Delete {{count}} selected voyages and all their associated missions? This cannot be undone. Active voyages or voyages with active missions cannot be deleted.', { count: ids.length }),
      confirmLabel: 'Delete',
      danger: true,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        setDeleting(true);
        const failedIds: string[] = [];
        try {
          await deletion.run({
            kind: 'voyagePurge',
            count: ids.length,
            action: async () => {
              failedIds.length = 0;
              for (const id of ids) {
                try { await purgeVoyage(id); } catch { failedIds.push(id); }
              }
            },
          });
          table.setSelected(failedIds);
          const success = ids.length - failedIds.length;
          if (success > 0) {
            pushToast(failedIds.length > 0 ? 'warning' : 'success', failedIds.length > 0
              ? t('Voyages deleted: {{success}}. Failed: {{failed}}.', { success, failed: failedIds.length })
              : t('Voyages deleted: {{success}}.', { success }));
          }
          await load();
          if (failedIds.length > 0) setError(t('Deleted {{success}} voyages, {{failed}} failed. Failed voyages remain selected.', { success, failed: failedIds.length }));
        } finally {
          setDeleting(false);
        }
      },
    });
  }

  async function handleViewStatus(id: string) {
    try {
      const status = await getVoyageStatus(id);
      setJsonData({ open: true, title: t('Voyage Status'), data: status });
    } catch { setError(t('Failed to load voyage status.')); }
  }

  const columns: DataTableColumn<Voyage>[] = [
    {
      key: 'id', label: t('ID'), required: true, headerTitle: t('Unique voyage ID (vyg_ prefix). Use it with the REST API, MCP tools and the armada CLI.'), cellClassName: 'mono text-dim table-id-cell',
      render: (v) => (
        <span className="id-display">
          <span className="id-value" title={v.id}>{v.id}</span>
          <CopyButton text={v.id} onClick={e => e.stopPropagation()} />
        </span>
      ),
    },
    {
      key: 'title', label: t('Title'), required: true, sortKey: 'title', headerTitle: t('Name of the voyage, a batch of related missions dispatched together. Click to sort.'),
      cellClassName: 'cell-title', cellTitle: (v) => v.title,
      render: (v) => <><strong className="line-clamp-2">{v.title}</strong>{v.isEvaluation && <EvaluationBadge isEvaluation />}</>,
    },
    {
      key: 'status', label: t('Status'), sortKey: 'status', headerTitle: t('Open while missions are being set up, InProgress while any run, then Complete, Failed (some missions failed) or Cancelled. Click to sort.'), cellClassName: 'cell-nowrap',
      render: (v) => <StatusBadge status={v.status} />,
    },
    {
      key: 'landingMode', label: t('Landing Mode'),
      headerTitle: t('How this voyage\'s missions land: LocalMerge, MergeAndPush, PullRequest, MergeQueue or None. Default means each vessel\'s own mode, then the server default.'),
      cellClassName: 'text-dim cell-nowrap',
      // One line: the mode (or "Default" when inherited); the short summary and full explanation are in the tooltip.
      render: (v) => {
        const info = findLandingMode(landingModes, v.landingMode);
        return <span className="cell-one-line" title={`${info.short}. ${info.description}`}>{v.landingMode || t('Default')}</span>;
      },
    },
    {
      key: 'created', label: t('Created'), sortKey: 'createdUtc', headerTitle: t('When the voyage was created. Hover a cell for the exact time. Click to sort.'),
      cellClassName: 'text-dim cell-nowrap', cellTitle: (v) => formatDateTime(v.createdUtc),
      render: (v) => formatRelativeTime(v.createdUtc),
    },
    {
      key: 'completed', label: t('Completed'), sortKey: 'completedUtc', headerTitle: t('When the voyage finished (Complete, Failed or Cancelled). Shows - until it finishes. Hover a cell for the exact time. Click to sort.'),
      cellClassName: 'text-dim cell-nowrap', cellTitle: (v) => (v.completedUtc ? formatDateTime(v.completedUtc) : ''),
      render: (v) => (v.completedUtc ? formatRelativeTime(v.completedUtc) : '-'),
    },
    {
      key: 'updated', label: t('Last Updated'), sortKey: 'lastUpdateUtc', defaultHidden: true, headerTitle: t('When the voyage record last changed. Hover a cell for the exact time. Click to sort.'),
      cellClassName: 'text-dim cell-nowrap', cellTitle: (v) => formatDateTime(v.lastUpdateUtc),
      render: (v) => formatRelativeTime(v.lastUpdateUtc),
    },
    {
      key: 'actions', label: t('Actions'), headerTitle: t('Open, view status or JSON, cancel or delete a voyage.'), fixed: true, interactive: true, className: 'text-right',
      render: (v) => (
        <ActionMenu id={`voyage-${v.id}`} items={[
          { label: 'View Detail', title: 'Open the voyage page with its missions, progress and landing settings.', onClick: () => navigate(`/voyages/${v.id}`) },
          { label: 'View Status', title: 'Show the voyage\'s progress summary from the server as raw JSON.', onClick: () => handleViewStatus(v.id) },
          { label: 'View JSON', title: 'Show the raw voyage record as the API returns it.', onClick: () => setJsonData({ open: true, title: `${t('Voyage')}: ${v.title}`, data: v }) },
          { label: 'Cancel', adminOnly: true, danger: true, title: 'Cancel the voyage and its pending and assigned missions. Missions already running are not stopped. The records are kept.', onClick: () => handleCancel(v.id, v.title) },
          { label: 'Delete', adminOnly: true, danger: true, title: 'Permanently delete the voyage and all of its missions. Refused while the voyage or any mission is still active. Cannot be undone.', onClick: () => handleDelete(v.id, v.title) },
        ]} />
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title={t('Voyages')}
        subtitle={t('Batches of related missions dispatched together')}
        actions={(
          <>
            <ListSearch placeholder={t('Title or ID')} onSearch={(text) => { setSearch(text); setPageNumber(1); }} />
            <select aria-label={t('Filter by status')} className="filter-select" value={statusFilter} onChange={e => { setStatusFilter(e.target.value); setPageNumber(1); }} title={t('Show only voyages in this status. Filters on the server across every page.')}>
              <option value="">{t('All Statuses')}</option>
              {VOYAGE_STATUSES.map(s => <option key={s} value={s}>{t(s)}</option>)}
            </select>
            <UserScopeFilter value={userScope} onChange={(id) => { setUserScope(id); setPageNumber(1); }} />
            {table.selected.length > 0 && (
              <button className="btn btn-sm btn-danger" onClick={handleBulkCancel} disabled={deleting} title={t('Cancel every selected voyage and its pending and assigned missions. You confirm first; the records are kept.')}>
                {t('Cancel Selected')} ({table.selected.length})
              </button>
            )}
            {table.selected.length > 1 && (
              <button className="btn btn-sm btn-danger" onClick={handleBulkDelete} disabled={deleting} title={t('Permanently delete the selected voyages and all their missions. You confirm first; active voyages or missions cannot be deleted.')}>
                {deleting ? t('Deleting...') : t('Delete Multiple')} ({table.selected.length})
              </button>
            )}
            <AdminOnly>
              <button className="btn btn-primary btn-sm" onClick={() => navigate('/voyages/create')} title={t('Create a voyage: a named batch of missions for one vessel that are dispatched together.')}>+ {t('Voyage')}</button>
            </AdminOnly>
          </>
        )}
      />

      <ErrorModal error={error} onClose={() => setError('')} />
      <ContinuingMissionsDialog remainder={remainder} onClose={() => setRemainder(null)} />

      <JsonViewer open={jsonData.open} title={jsonData.title} data={jsonData.data} onClose={() => setJsonData({ open: false, title: '', data: null })} />
      <RecordDetailModal
        open={!!viewRecord}
        title={typeof viewRecord?.title === 'string' ? viewRecord.title : t('Voyage')}
        subtitle={t('Voyage')}
        record={viewRecord}
        onClose={() => setViewRecord(null)}
        onEdit={() => { const r = viewRecord; setViewRecord(null); navigate(`/voyages/${(r as { id: string }).id}`); }}
        editLabel={t('Open Details')}
      />
      {deletion.dialog}
      <ConfirmDialog open={confirm.open} title={confirm.title} message={confirm.message}
        confirmLabel={confirm.confirmLabel} danger={confirm.danger}
        onConfirm={confirm.onConfirm} onCancel={() => setConfirm(c => ({ ...c, open: false }))} />

      <DataTable
        loading={loading}
        tableKey="voyages"
        columns={columns}
        rows={table.sorted}
        rowKey={(v) => v.id}
        onRowClick={(v) => setViewRecord(v as unknown as Record<string, unknown>)}
        sort={table.sortState}
        pagination={{
          pageNumber, pageSize, totalPages, totalRecords,
          onPageChange: (p) => setPageNumber(p),
          onPageSizeChange: (size) => { setPageSize(size); setPageNumber(1); },
        }}
        autoRefresh={{ seconds: refreshSeconds, onChange: setRefreshSeconds }}
        onRefresh={load}
        refreshTitle="Reload the voyage list from the server now."
        selection={{
          adminOnly: true,
          isSelected: (v) => table.selected.includes(v.id),
          onToggle: (v) => table.toggleSelect(v.id),
          allSelected: table.allSelected,
          onToggleAll: (checked) => (checked ? table.selectAll() : table.clearSelection()),
          selectAllLabel: t('Select all voyages'),
          rowLabel: () => t('Select this voyage for Cancel Selected or Delete Multiple.'),
        }}
        emptyMessage={t('No voyages match the current filters.')}
        placeholder={voyages.length > 0 || search || statusFilter ? undefined : <p className="text-dim">{loading ? t('Loading...') : t('No voyages found.')}</p>}
      />
    </div>
  );
}
