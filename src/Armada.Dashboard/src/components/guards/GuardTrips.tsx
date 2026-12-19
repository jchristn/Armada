import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateGuardEvents } from 'armada-ai-client';
import type { GuardEvent, GuardName, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { escalationHref } from '../../lib/feedback';
import { GUARD_ACTION_TEXT, GUARD_EVENT_PREFIX, GUARD_HELP_TEXT, GUARD_NAME_TEXT, guardTripText } from '../../lib/guards';
import { lineageHref } from '../../lib/lineages';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';
import GuardChain from './GuardChain';

/** Every time a limit stopped something, with the acts that led to it. */
export default function GuardTrips() {
  const { t, formatRelativeTime, formatDateTime, locale } = useLocale();
  const [guard, setGuard] = useState<GuardName | ''>('');
  const [open, setOpen] = useState<GuardEvent | null>(null);
  const read = useCallback((page: PageParams) => enumerateGuardEvents({ ...page, guard: guard || null }), [guard]);
  const table = useServerTable(read, 'guard-trips', t('The log could not be read.'));
  useLiveRefresh([GUARD_EVENT_PREFIX, 'freeze.'], () => { void table.reload(); });
  const employeeName = useEmployeeNames(table.rows.flatMap((row) => [row.employeeId, row.otherEmployeeId]));
  const format = (value: number) => value.toLocaleString(locale);
  const who = (id: string | null) => (id ? <EmployeeRef name={employeeName(id) ?? id} id={id} /> : null);

  const columns: DataTableColumn<GuardEvent>[] = [
    { key: 'guard', label: t('Limit'), required: true, render: (row) => <strong>{t(GUARD_NAME_TEXT[row.guard] ?? row.guard)}</strong> },
    { key: 'what', label: t('What happened'), required: true, render: (row) => guardTripText(t, row, format) },
    { key: 'action', label: t('What Armada did'), render: (row) => t(GUARD_ACTION_TEXT[row.action] ?? row.action) },
    { key: 'who', label: t('Employee'), render: (row) => (row.employeeId ? <>{who(row.employeeId)}{row.otherEmployeeId && <>, {who(row.otherEmployeeId)}</>}</> : '-') },
    { key: 'lineage', label: t('Work'), interactive: true, render: (row) => (row.lineageId ? <Link to={lineageHref(row.lineageId)}>{t('Open it')}</Link> : '-') },
    { key: 'when', label: t('When'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
    { key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right', render: (row) => <button type="button" className="btn btn-sm" onClick={() => setOpen(row)}>{t('Details')}</button> },
  ];

  return (
    <>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable
        tableKey="guard-trips" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('What limits stopped')}
        emptyMessage={guard ? t('This limit stopped nothing.') : t('No limit stopped anything yet.')}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={guard} onChange={(event) => setGuard(event.target.value as GuardName | '')}>
              <option value="">{t('All')}</option>
              {(Object.keys(GUARD_NAME_TEXT) as GuardName[]).map((name) => <option key={name} value={name}>{t(GUARD_NAME_TEXT[name])}</option>)}
            </select>
          </label>
        )}
      />
      {open && (
        <DialogShell open title={t(GUARD_NAME_TEXT[open.guard] ?? open.guard)} subtitle={formatDateTime(open.createdUtc)} onClose={() => setOpen(null)}>
          <div className="dialog-stack">
          <p><strong>{guardTripText(t, open, format)}</strong></p>
          <p className="text-dim">{t(GUARD_HELP_TEXT[open.guard] ?? open.detail)}</p>
          <p>{t(GUARD_ACTION_TEXT[open.action] ?? open.action)}{open.escalationId && <> <Link to={escalationHref(open.escalationId)}>{t('Open the question')}</Link></>}</p>
          {open.chain.length > 0 ? <><h4>{t('What led to it')}</h4><GuardChain acts={open.chain} /></> : <p className="text-dim">{open.detail}</p>}
          </div>
        </DialogShell>
      )}
    </>
  );
}
