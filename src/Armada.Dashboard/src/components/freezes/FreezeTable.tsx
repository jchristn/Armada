import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateFreezes, getFreeze } from 'armada-ai-client';
import type { Freeze, FreezeDetail, FreezeQuery, FreezeState, PageParams } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { canRelease, FREEZE_EVENT_PREFIX, FREEZE_SCOPE_TEXT, freezePlacerText, freezeSubjectHref } from '../../lib/freezes';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';
import FreezeWorkList from './FreezeWorkList';
import ReleaseFreezeDialog from './ReleaseFreezeDialog';

interface FreezeTableProps {
  /** The state to start with. */
  initialState?: FreezeState | '';
  tableKey: string;
}

/** Freezes with scope, who, when, why, the work they hold and who released them. */
export default function FreezeTable({ initialState = '', tableKey }: FreezeTableProps) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const viewer = useAuth();
  const [state, setState] = useState<FreezeState | ''>(initialState);
  const [open, setOpen] = useState<FreezeDetail | null>(null);
  const [openError, setOpenError] = useState('');
  const [releasing, setReleasing] = useState<Freeze | null>(null);
  const userName = useUserNames();
  const read = useCallback((page: PageParams) => enumerateFreezes({ ...page, status: state || null } as FreezeQuery), [state]);
  const table = useServerTable(read, tableKey, t('The freezes could not be read.'));
  useLiveRefresh([FREEZE_EVENT_PREFIX], () => { void table.reload(); });
  const employeeName = useEmployeeNames(table.rows.flatMap((row) => [row.scope === 'Employee' || row.scope === 'Subtree' ? row.scopeId : null, row.placedByEmployeeId]));
  const placer = (row: Freeze) => freezePlacerText(t, row, { user: userName(row.placedByUserId), employee: employeeName(row.placedByEmployeeId) });

  async function show(row: Freeze) {
    setOpenError('');
    try {
      setOpen(await getFreeze(row.id));
    } catch {
      setOpenError(t('The work it holds could not be read.'));
    }
  }

  const columns: DataTableColumn<Freeze>[] = [
    {
      key: 'scope', label: t('Frozen'), required: true, cellClassName: 'cell-ident',
      render: (row) => { const href = freezeSubjectHref(row); return <>{t(FREEZE_SCOPE_TEXT[row.scope])}{href && <div><Link to={href} onClick={(e) => e.stopPropagation()}>{employeeName(row.scopeId) ?? row.subjectTitle ?? t('Open|verb')}</Link></div>}</>; },
    },
    { key: 'reason', label: t('Why'), required: true, render: (row) => row.reason },
    { key: 'who', label: t('Who'), render: placer },
    { key: 'when', label: t('When'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
    { key: 'held', label: t('Work it holds'), headerTitle: t('How much work waits for the release, and how much still runs.'), render: (row) => (row.state !== 'Active' || row.heldCount == null ? '-' : t('{{held}} waiting, {{running}} running', { held: row.heldCount, running: row.runningCount ?? 0 })) },
    { key: 'state', label: t('Status'), render: (row) => <StatusBadge status={row.state} /> },
    {
      key: 'released', label: t('Released by'), cellTitle: (row) => formatDateTime(row.releasedUtc),
      render: (row) => (row.releasedUtc ? <>{userName(row.releasedByUserId) ?? row.releasedByUserId ?? '-'}, {formatRelativeTime(row.releasedUtc)}{row.releaseReason && <div className="text-dim">{row.releaseReason}</div>}</> : '-'),
    },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row) => (
        <span className="row-actions">
          <button type="button" className="btn btn-sm" onClick={() => void show(row)}>{t('Details')}</button>
          {row.state === 'Active' && canRelease(row, viewer) && <button type="button" className="btn btn-sm btn-primary" onClick={() => setReleasing(row)}>{t('Release Freeze')}</button>}
        </span>
      ),
    },
  ];

  return (
    <>
      {(table.error || openError) && <ErrorState message={table.error || openError} onRetry={() => void table.reload()} />}
      <DataTable
        tableKey={tableKey} columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload}
        ariaLabel={t('Freezes')}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={state} onChange={(e) => setState(e.target.value as FreezeState | '')}>
              <option value="">{t('All')}</option><option value="Active">{t('Active')}</option><option value="Released">{t('Released')}</option>
            </select>
          </label>
        )}
        emptyMessage={t('Nothing is frozen. When work is frozen, it waits here until a person releases it.')}
      />
      {open && (
        <DialogShell open title={t(FREEZE_SCOPE_TEXT[open.freeze.scope])} subtitle={open.freeze.reason} onClose={() => setOpen(null)}>
          <p>{t('Frozen by {{who}} on {{when}}.', { who: placer(open.freeze), when: formatDateTime(open.freeze.createdUtc) })}</p>
          {open.freeze.state === 'Active' && <><h4>{t('Work it holds')}</h4><FreezeWorkList work={open.work} /></>}
          {open.failures.length > 0 && <div className="alert alert-warning" role="note">{t('Some running work has not stopped yet. Armada keeps trying.')}<ul>{open.failures.map((text) => <li key={text}>{text}</li>)}</ul></div>}
        </DialogShell>
      )}
      {releasing && <ReleaseFreezeDialog freeze={releasing} onClose={() => setReleasing(null)} onReleased={() => { setReleasing(null); void table.reload(); }} />}
    </>
  );
}
