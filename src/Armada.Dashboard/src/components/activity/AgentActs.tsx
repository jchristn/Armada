import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { enumerateAgentActs, enumerateEmployees } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AgentAct, AgentActDecision, Employee, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permissionName } from '../../lib/approvals';
import { lineageHref } from '../../lib/lineages';
import { useAuthorityItems } from '../../lib/useAuthorityItems';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import OutwardPosts from './OutwardPosts';
import EmployeeRef from '../employees/EmployeeRef';
import RevokeAuthorityDialog from '../executives/RevokeAuthorityDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import PageHeader from '../shared/PageHeader';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';

const DECISION_TEXT: Record<AgentActDecision, string> = { Allowed: 'Done without asking', NeedsApproval: 'Had to ask', Refused: 'Refused' };

interface AgentActsProps {
  /** One employee's acts only, as on its page: the employee filter and the page header are left out. */
  employeeId?: string;
}

/** Activity > Agent Acts: what employees did without asking, which permission allowed it, and the way to take it back. */
export default function AgentActs({ employeeId: fixedEmployeeId }: AgentActsProps = {}) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const [params, setParams] = useSearchParams();
  const employeeId = fixedEmployeeId ?? params.get('employee') ?? '';
  const lineageId = params.get('lineage') ?? '';
  const createdAfter = params.get('createdAfter') ?? '';
  const [decision, setDecision] = useState<AgentActDecision | ''>(() => { const asked = params.get('decision'); return asked && Object.prototype.hasOwnProperty.call(DECISION_TEXT, asked) ? asked as AgentActDecision : 'Allowed'; });
  const [reads, setReads] = useState(false);
  const [revoking, setRevoking] = useState<AgentAct | null>(null);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const userName = useUserNames();
  useEffect(() => {
    if (fixedEmployeeId) return;
    listAll(enumerateEmployees).then((page) => setEmployees(page.objects)).catch(() => undefined);
  }, [fixedEmployeeId]);
  const read = useCallback((page: PageParams) => enumerateAgentActs({
    ...page, employeeId: employeeId || null, lineageId: lineageId || null, decision: decision || null, includeReads: reads, createdAfter: createdAfter || null,
  }), [employeeId, lineageId, decision, reads, createdAfter]);
  const table = useServerTable(read, 'agent-acts', t('The acts could not be read.'));
  const employeeName = useEmployeeNames(table.rows.map((row) => row.employeeId));
  const { itemOf, reload: reloadItems } = useAuthorityItems(useMemo(() => table.rows.filter((row) => row.authorityItemId).map((row) => row.employeeId), [table.rows]));

  const posts = !fixedEmployeeId && params.get('acts') === 'posts';
  function filterBy(key: 'employee' | 'lineage' | 'createdAfter' | 'acts', value: string) {
    const next = new URLSearchParams(params);
    if (value) next.set(key, value); else next.delete(key);
    setParams(next, { replace: true });
  }

  const columns: DataTableColumn<AgentAct>[] = [
    { key: 'when', label: t('When'), required: true, cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
    { key: 'employee', label: t('Employee'), defaultHidden: !!fixedEmployeeId, render: (row) => <EmployeeRef name={employeeName(row.employeeId) ?? row.employeeId ?? row.peerId} id={row.employeeId} /> },
    { key: 'what', label: t('What it did'), required: true, render: (row) => <>{row.summary || row.tool}{row.summary && <div className="text-dim mono">{row.tool}</div>}</> },
    { key: 'for', label: t('For'), headerTitle: t('The person it was done for.'), render: (row) => userName(row.userId) ?? row.userId ?? '-' },
    { key: 'decision', label: t('Decision'), render: (row) => t(DECISION_TEXT[row.decision] ?? row.decision) },
    { key: 'result', label: t('Result'), render: (row) => <StatusBadge status={row.result} /> },
    {
      key: 'permission', label: t('Allowed by'), headerTitle: t('The permission that let it act without asking.'), interactive: true,
      render: (row) => {
        if (!row.authorityItemId || !row.employeeId) return '-';
        const item = itemOf(row.authorityItemId);
        return (
          <span className="act-permission">
            <Link to={`/employees/${encodeURIComponent(row.employeeId)}?tab=authority&item=${encodeURIComponent(row.authorityItemId)}`}>{item ? permissionName(t, item.kind) : t('See the permission')}</Link>
            {item?.state === 'Active' && <button type="button" className="btn btn-sm" onClick={() => setRevoking(row)} title={t('From now on it asks before it does this.')}>{t('Take back')}</button>}
            {item && item.state !== 'Active' && <span className="text-dim">{t('No longer in force')}</span>}
          </span>
        );
      },
    },
    { key: 'lineage', label: t('Lineage'), interactive: true, cellClassName: 'mono table-id-cell', render: (row) => (row.lineageId ? <Link to={lineageHref(row.lineageId)}>{row.lineageId}</Link> : '-') },
    { key: 'mission', label: t('Mission'), interactive: true, defaultHidden: true, cellClassName: 'mono table-id-cell', render: (row) => (row.missionId ? <Link to={`/missions/${encodeURIComponent(row.missionId)}`}>{row.missionId}</Link> : '-') },
  ];
  const revokingItem = revoking?.authorityItemId ? itemOf(revoking.authorityItemId) : null;

  const view = fixedEmployeeId ? null : (
    <label className="table-toolbar-check">{t('What')}{' '}
      <select className="filter-select" value={posts ? 'posts' : ''} onChange={(e) => filterBy('acts', e.target.value)}>
        <option value="">{t('Every act')}</option>
        <option value="posts">{t('Posts outside')}</option>
      </select>
    </label>
  );
  if (posts) return <div><PageHeader title={t('Agent Acts')} subtitle={t('What was posted where outsiders read, word for word, and who let it out.')} /><OutwardPosts toolbarExtra={view} /></div>;

  return (
    <div>
      {!fixedEmployeeId && <PageHeader title={t('Agent Acts')} subtitle={t('What employees did on their own, with the permission that allowed each act. Take a permission back, and they ask you first.')} />}
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {lineageId && <p className="alert alert-info" role="note">{t('Only the acts of one lineage.')} <button type="button" className="btn btn-sm" onClick={() => filterBy('lineage', '')}>{t('Show all')}</button></p>}
      {createdAfter && <p className="alert alert-info" role="note">{t('Only the acts since {{when}}.', { when: formatDateTime(createdAfter) })} <button type="button" className="btn btn-sm" onClick={() => filterBy('createdAfter', '')}>{t('Show all')}</button></p>}
      <DataTable
        tableKey={fixedEmployeeId ? 'employee-acts' : 'agent-acts'} columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Agent Acts')}
        toolbarExtra={(
          <>
            {view}
            {!fixedEmployeeId && (
              <label className="table-toolbar-check">{t('Employee')}{' '}
                <select className="filter-select" value={employeeId} onChange={(e) => filterBy('employee', e.target.value)}>
                  <option value="">{t('All employees')}</option>
                  {employees.map((employee) => <option key={employee.id} value={employee.id}>{employee.name}</option>)}
                </select>
              </label>
            )}
            <label className="table-toolbar-check">{t('Show')}{' '}
              <select className="filter-select" value={decision} onChange={(e) => setDecision(e.target.value as AgentActDecision | '')}>
                {(Object.keys(DECISION_TEXT) as AgentActDecision[]).map((key) => <option key={key} value={key}>{t(DECISION_TEXT[key])}</option>)}
                <option value="">{t('All')}</option>
              </select>
            </label>
            <label className="table-toolbar-check"><input type="checkbox" checked={reads} onChange={(e) => setReads(e.target.checked)} /> {t('Also what it only read')}</label>
          </>
        )}
        emptyMessage={t('No acts match. When an employee does something without asking, it is listed here.')}
      />
      {revokingItem && <RevokeAuthorityDialog item={revokingItem} employeeName={employeeName(revokingItem.employeeId) ?? ''} onClose={() => setRevoking(null)} onRevoked={() => { setRevoking(null); reloadItems(); }} />}
    </div>
  );
}
