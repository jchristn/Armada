import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateWakes } from 'armada-ai-client';
import type { Employee, PageParams, Wake } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { oneTimeWakeAsker, oneTimeWakeNote, wakeHref } from '../../lib/standingOrders';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import EmployeeRef from '../employees/EmployeeRef';
import ActionMenu from '../shared/ActionMenu';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import PageHeader from '../shared/PageHeader';
import { ErrorState } from '../shared/StateBlocks';
import OutcomeBadge from './OutcomeBadge';
import ScheduleWakeDialog from './ScheduleWakeDialog';
import { useCancelWake } from './useCancelWake';

function WokenEmployee({ id }: { id: string }) {
  return <EmployeeRef name={useEmployeeName(id) ?? id} id={id} />;
}

/** The one-time wakes of the organization, or of one employee: those that wait, or all of them. */
export default function OneTimeWakeList({ employee }: { employee?: Pick<Employee, 'id' | 'name'> }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const navigate = useNavigate();
  const userName = useUserNames();
  const employeeId = employee?.id ?? null;
  const [all, setAll] = useState(false);
  const [adding, setAdding] = useState(false);
  const read = useCallback((page: PageParams) => enumerateWakes({ ...page, employeeId, source: 'Once', status: all ? null : 'Waiting' }), [employeeId, all]);
  const table = useServerTable(read, 'one-time-wakes', t('The wakes could not be read.'));
  const reload = () => void table.reload();
  const { cancel, dialogs } = useCancelWake(reload);
  useLiveRefresh(['wake.'], reload);

  const columns: DataTableColumn<Wake>[] = [
    { key: 'when', label: t('When'), required: true, cellClassName: 'cell-nowrap', cellTitle: (row) => formatDateTime(row.startedUtc ?? row.dueUtc), render: (row) => <Link to={wakeHref(row.id)} onClick={(event) => event.stopPropagation()}>{formatRelativeTime(row.startedUtc ?? row.dueUtc)}</Link> },
    ...(employee ? [] : [{ key: 'employee', label: t('Employee'), interactive: true, render: (row: Wake) => <WokenEmployee id={row.employeeId} /> }]),
    { key: 'note', label: t('What for'), cellClassName: 'truncate-cell', render: (row) => { const note = oneTimeWakeNote(t, row); return <span className={`truncate-text${row.isPrivate ? ' text-dim' : ''}`} title={note}>{note}</span>; } },
    { key: 'who', label: t('Who asked'), render: (row) => oneTimeWakeAsker(t, row, userName(row.sourceReference)) },
    { key: 'state', label: t('Status'), render: (row) => <OutcomeBadge wake={row} /> },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row) => <ActionMenu id={`wake-${row.id}`} items={[{ label: 'Open|verb', onClick: () => navigate(wakeHref(row.id)) }, ...(row.state === 'Waiting' ? [{ label: 'Cancel the wake', title: 'The employee does not wake for it.', onClick: () => cancel(row) }] : [])]} />,
    },
  ];
  return (
    <section>
      <PageHeader title={t('One-time wakes')} subtitle={t('An employee wakes once, at a time you or the employee chose, to look at something again.')}
        actions={<button type="button" className="btn btn-primary btn-sm" onClick={() => setAdding(true)}>+ {t('One-time wake')}</button>} />
      {table.error && <ErrorState message={table.error} onRetry={reload} />}
      <DataTable tableKey="one-time-wakes" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(wakeHref(row.id))} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('One-time wakes')}
        toolbarExtra={<label className="table-toolbar-check"><input type="checkbox" checked={all} onChange={(event) => setAll(event.target.checked)} /> {t('Show past ones too')}</label>}
        emptyMessage={all ? t('No one-time wakes yet.') : t('No one-time wake waits. Set one, or ask an employee to look at something later.')} />
      {adding && <ScheduleWakeDialog employee={employee} onClose={() => setAdding(false)} onScheduled={(wake) => { setAdding(false); pushToast('success', t('It wakes {{when}}.', { when: formatDateTime(wake.dueUtc) })); reload(); }} />}
      {dialogs}
    </section>
  );
}
