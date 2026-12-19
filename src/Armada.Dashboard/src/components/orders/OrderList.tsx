import { useCallback, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { enumerateStandingOrders } from 'armada-ai-client';
import type { Employee, PageParams, StandingOrder, StandingOrderState } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { nextWakeReason, ORDER_STATE_TEXT, scheduleText, standingOrderHref } from '../../lib/standingOrders';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import EmployeeRef from '../employees/EmployeeRef';
import ActionMenu from '../shared/ActionMenu';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import PageHeader from '../shared/PageHeader';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';
import OrderFormDialog from './OrderFormDialog';
import WakeStrip from './WakeStrip';
import { useOrderActions } from './useOrderActions';
import { useOrderDetails } from './useOrderDetails';

const STATES: StandingOrderState[] = ['Active', 'Paused', 'Frozen', 'Draft'];

/** The standing orders of the organization, or of one employee: what each watches, when it wakes next and how it went. */
export default function OrderList({ employee }: { employee?: Employee }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const employeeId = employee?.id ?? params.get('employee') ?? '';
  const filteredName = useEmployeeName(employee ? null : employeeId);
  const [state, setState] = useState<StandingOrderState | ''>('');
  const read = useCallback((page: PageParams) => enumerateStandingOrders({ ...page, status: state || null, employeeId: employeeId || null }), [state, employeeId]);
  const table = useServerTable(read, 'standing-orders', t('The standing orders could not be read.'));
  const details = useOrderDetails(table.rows);
  const [adding, setAdding] = useState(false);
  const [editing, setEditing] = useState<StandingOrder | null>(null);
  const actions = useOrderActions(() => void table.reload());
  useLiveRefresh(['wake.', 'freeze.'], () => void table.reload());

  function showAll() {
    const next = new URLSearchParams(params);
    next.delete('employee');
    setParams(next, { replace: true });
  }
  const boundsOf = (order: StandingOrder) => ({ min: details[order.id]?.minIntervalMinutes ?? order.definition.minIntervalMinutes ?? 15, max: details[order.id]?.maxIntervalMinutes ?? order.definition.maxIntervalMinutes ?? 1440 });

  const columns: DataTableColumn<StandingOrder>[] = [
    { key: 'title', label: t('Standing order'), required: true, cellClassName: 'truncate-cell', render: (row) => <><Link className="truncate-text" to={standingOrderHref(row.id)} title={row.definition.title} onClick={(event) => event.stopPropagation()}>{row.definition.title}</Link><div className="text-dim">{scheduleText(t, row.definition, boundsOf(row))}</div></> },
    ...(employee ? [] : [{ key: 'employee', label: t('Employee'), interactive: true, render: (row: StandingOrder) => <EmployeeRef name={row.employeeName ?? row.employeeId} id={row.employeeId} /> }]),
    { key: 'state', label: t('Status'), render: (row) => <><StatusBadge status={row.state} title={t(ORDER_STATE_TEXT[row.state] ?? '')} />{row.isHeld && <> <Link className="tag attention" to="/inbox" title={row.heldCondition ?? undefined} onClick={(event) => event.stopPropagation()}>{t('Waits for an answer')}</Link></>}</> },
    {
      key: 'next', label: t('Next wake'), headerTitle: t('When it wakes next. A trigger or a person can wake it sooner.'), cellTitle: (row) => [row.state === 'Active' ? formatDateTime(row.nextDueUtc) : '', nextWakeReason(t, row, boundsOf(row))].filter(Boolean).join('\n'),
      render: (row) => (details[row.id]?.openWake ? t('Awake now') : row.state === 'Active' && row.nextDueUtc ? formatRelativeTime(row.nextDueUtc) : <span className="text-dim">-</span>),
    },
    { key: 'outcomes', label: t('Recent outcomes'), headerTitle: t('The last wakes, oldest on the left. A dot is a quiet wake.'), render: (row) => (details[row.id] ? <WakeStrip wakes={details[row.id].recentWakes} /> : <span className="text-dim">-</span>) },
    { key: 'last', label: t('Last wake'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastWakeUtc), render: (row) => (row.lastWakeUtc ? formatRelativeTime(row.lastWakeUtc) : t('Never')) },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row) => (
        <ActionMenu id={`order-${row.id}`} items={[
          { label: 'Open|verb', onClick: () => navigate(standingOrderHref(row.id)) },
          { label: 'Edit', onClick: () => setEditing(row) },
          ...(row.state === 'Active' ? [{ label: 'Wake now', title: 'Wake the employee for this order without waiting for its schedule.', onClick: () => actions.wake(row) }, { label: 'Pause', title: 'Stop its wakes until you resume it.', onClick: () => actions.pause(row) }] : []),
          ...(row.state === 'Draft' ? [{ label: 'Start', title: 'Put it on its schedule.', onClick: () => void actions.resume(row) }] : []),
          ...(row.state === 'Paused' || row.isHeld ? [{ label: 'Resume', title: 'Put it back on its schedule.', onClick: () => void actions.resume(row) }] : []),
        ]} />
      ),
    },
  ];

  return (
    <section>
      <PageHeader title={t('Standing Orders')} subtitle={t('Duties that employees keep without being asked. Armada wakes the employee, and it looks, acts or tells you.')}
        actions={<button type="button" className="btn btn-primary btn-sm" onClick={() => setAdding(true)}>+ {t('Standing order')}</button>} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {!employee && employeeId && <p className="alert alert-info" role="note">{t('Only the standing orders of {{name}}.', { name: filteredName ?? employeeId })} <button type="button" className="btn btn-sm" onClick={showAll}>{t('Show all')}</button></p>}
      <DataTable tableKey={employee ? 'office-orders' : 'standing-orders'} columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(standingOrderHref(row.id))} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Standing Orders')}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={state} onChange={(event) => setState(event.target.value as StandingOrderState | '')}>
              <option value="">{t('All')}</option>
              {STATES.map((value) => <option key={value} value={value}>{t(value)}</option>)}
            </select>
          </label>
        )}
        emptyMessage={state ? t('No standing order has this status.') : t('No standing orders yet. Add one, and the employee looks after it while you are away.')} />
      {(adding || editing) && (
        <OrderFormDialog order={editing} employee={employee} bounds={editing ? boundsOf(editing) : undefined} onClose={() => { setAdding(false); setEditing(null); }}
          onSaved={(saved) => { const wasNew = !editing; setAdding(false); setEditing(null); pushToast('success', t('{{name}} is saved.', { name: saved.definition.title })); if (wasNew) navigate(standingOrderHref(saved.id)); else void table.reload(); }} />
      )}
      {actions.dialogs}
    </section>
  );
}
