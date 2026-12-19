import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateEmployeeInbox } from 'armada-ai-client';
import type { Employee, EmployeeInboxItem, EmployeeInboxState, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { conversationPath } from '../../lib/askNavigation';
import { INCOMING_KIND_TEXT, INCOMING_STATE_TEXT } from '../../lib/employeeNotes';
import { lineageHref } from '../../lib/lineages';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';
import EmployeeRef from './EmployeeRef';

/** What others sent this employee: messages, assignments, finished work, and problems passed up. */
export default function EmployeeIncoming({ employee }: { employee: Employee }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [state, setState] = useState<EmployeeInboxState | ''>('');
  const read = useCallback((page: PageParams) => enumerateEmployeeInbox(employee.id, { ...page, ...(state ? { state } : {}) }), [employee.id, state]);
  const table = useServerTable(read, 'employee-incoming', t('What came in for this employee could not be read. Administrators and the people who may talk to its executive can see it.'));
  const [shown, setShown] = useState<EmployeeInboxItem | null>(null);
  const userName = useUserNames();
  const employeeName = useEmployeeNames(table.rows.map((row) => row.senderEmployeeId));
  useLiveRefresh(['employee.inbox.'], () => void table.reload(), (message) => (message.data as { employeeId?: string } | undefined)?.employeeId === employee.id);

  const sender = (row: EmployeeInboxItem) => (row.senderEmployeeId ? <EmployeeRef name={employeeName(row.senderEmployeeId) ?? row.senderEmployeeId} id={row.senderEmployeeId} /> : row.senderUserId ? userName(row.senderUserId) ?? row.senderUserId : t('Armada'));
  const stateTag = (row: EmployeeInboxItem) => <span className={`tag ${row.state === 'Done' ? 'done' : row.state === 'Delivered' ? 'running' : 'pending'}`} title={t(INCOMING_STATE_TEXT[row.state]?.detail ?? '')}>{t(INCOMING_STATE_TEXT[row.state]?.name ?? row.state)}</span>;
  const columns: DataTableColumn<EmployeeInboxItem>[] = [
    { key: 'kind', label: t('What'), required: true, cellClassName: 'cell-nowrap', render: (row) => <><button type="button" className="btn-link" onClick={(event) => { event.stopPropagation(); setShown(row); }}>{t(INCOMING_KIND_TEXT[row.kind] ?? row.kind)}</button>{row.urgency === 'Urgent' && <> <span className="tag urgent">{t('Urgent')}</span></>}</> },
    { key: 'from', label: t('From'), interactive: true, render: sender },
    { key: 'body', label: t('Text'), cellClassName: 'truncate-cell', render: (row) => (row.body ? <span className="truncate-text">{row.body}</span> : <span className="text-dim">-</span>) },
    { key: 'state', label: t('Status'), render: stateTag },
    { key: 'when', label: t('When'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
  ];
  return (
    <>
      <p className="text-dim section-intro">{t('What others sent {{name}}. It reads these at its next turn or wake.', { name: employee.name })}</p>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="employee-incoming" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={setShown} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Incoming')}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show')}{' '}
            <select className="filter-select" value={state} onChange={(event) => setState(event.target.value as EmployeeInboxState | '')}>
              <option value="">{t('Not handled yet')}</option>
              {(Object.keys(INCOMING_STATE_TEXT) as EmployeeInboxState[]).map((value) => <option key={value} value={value}>{t(INCOMING_STATE_TEXT[value].name)}</option>)}
            </select>
          </label>
        )}
        emptyMessage={state ? t('Nothing matches this filter.') : t('Nothing waits for this employee.')} />
      {shown && (
        <DialogShell open title={t(INCOMING_KIND_TEXT[shown.kind] ?? shown.kind)} subtitle={formatDateTime(shown.createdUtc)} onClose={() => setShown(null)} footer={<button type="button" className="btn" onClick={() => setShown(null)}>{t('Close')}</button>}>
          <dl className="approval-facts">
            <div><dt>{t('From')}</dt><dd>{sender(shown)}</dd></div>
            <div><dt>{t('Status')}</dt><dd>{stateTag(shown)} <span className="text-dim">{t(INCOMING_STATE_TEXT[shown.state]?.detail ?? '')}</span></dd></div>
            {shown.conversationId && <div><dt>{t('Conversation')}</dt><dd><Link to={conversationPath(shown.conversationId)}>{t('Open conversation')}</Link></dd></div>}
            {shown.lineageId && <div><dt>{t('Lineage')}</dt><dd><Link className="mono" to={lineageHref(shown.lineageId)}>{shown.lineageId}</Link></dd></div>}
          </dl>
          {shown.body ? <p className="task-text">{shown.body}</p> : <p className="text-dim">{t('It has no text of its own. Its conversation holds it.')}</p>}
        </DialogShell>
      )}
    </>
  );
}
