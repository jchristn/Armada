import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { enumerateAgentTasks, enumerateEmployees } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AgentTask, AgentTaskKind, AgentTaskState, Employee, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { AGENT_TASK_CALLER_TEXT, AGENT_TASK_KIND_TEXT, AGENT_TASK_KINDS, AGENT_TASK_STATE_TEXT, AGENT_TASK_STATES, agentTaskHref } from '../../lib/agentTasks';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import AgentTaskStateBadge from '../a2a/AgentTaskStateBadge';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import PageHeader from '../shared/PageHeader';
import { ErrorState } from '../shared/StateBlocks';

/** Activity > Tasks: what people, employees and peers asked employees for, with the state of each. */
export default function AgentTaskList() {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const employeeId = params.get('employee') ?? '';
  const lineageId = params.get('lineage') ?? '';
  const state = (params.get('state') ?? '') as AgentTaskState | '';
  const kind = (params.get('kind') ?? '') as AgentTaskKind | '';
  const [employees, setEmployees] = useState<Employee[]>([]);
  const userName = useUserNames();
  useEffect(() => { listAll(enumerateEmployees).then((page) => setEmployees(page.objects)).catch(() => undefined); }, []);
  const read = useCallback((page: PageParams) => enumerateAgentTasks({ ...page, employeeId: employeeId || null, lineageId: lineageId || null, status: state || null, kind: kind || null }), [employeeId, lineageId, state, kind]);
  const table = useServerTable(read, 'agent-tasks', t('The tasks could not be read.'));
  useLiveRefresh(['task.'], () => void table.reload());
  const employeeName = useEmployeeNames(table.rows.flatMap((row) => [row.employeeId, row.callerEmployeeId]));

  function filterBy(key: string, value: string) {
    const next = new URLSearchParams(params);
    if (value) next.set(key, value); else next.delete(key);
    setParams(next, { replace: true });
  }

  const columns: DataTableColumn<AgentTask>[] = [
    { key: 'title', label: t('Task'), required: true, render: (row) => <Link to={agentTaskHref(row.id)} onClick={(event) => event.stopPropagation()}>{row.title || row.id}</Link> },
    { key: 'employee', label: t('Employee'), render: (row) => <EmployeeRef name={employeeName(row.employeeId) ?? row.employeeId} id={row.employeeId} duty={row.duty} /> },
    { key: 'state', label: t('Status'), render: (row) => <AgentTaskStateBadge state={row.state} /> },
    { key: 'kind', label: t('Kind'), render: (row) => t(AGENT_TASK_KIND_TEXT[row.kind] ?? row.kind) },
    {
      key: 'caller', label: t('Asked by'),
      render: (row) => (row.callerEmployeeId ? <EmployeeRef name={employeeName(row.callerEmployeeId) ?? row.callerEmployeeId} id={row.callerEmployeeId} /> : row.callerKind === 'Person' ? userName(row.callerUserId) ?? t(AGENT_TASK_CALLER_TEXT.Person) : t(AGENT_TASK_CALLER_TEXT[row.callerKind] ?? row.callerKind)),
    },
    { key: 'created', label: t('Asked'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
    { key: 'updated', label: t('Last change'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastUpdateUtc), render: (row) => formatRelativeTime(row.lastUpdateUtc) },
  ];

  const filtered = !!(employeeId || lineageId || state || kind);
  return (
    <div>
      <PageHeader title={t('Tasks')} subtitle={t('What people, employees and agents outside Armada asked your employees for, and how far each request is.')} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {lineageId && <p className="text-dim">{t('Only tasks of one lineage.')} <button type="button" className="btn btn-sm" onClick={() => filterBy('lineage', '')}>{t('Show all')}</button></p>}
      <DataTable tableKey="agent-tasks" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(agentTaskHref(row.id))} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Tasks')}
        toolbarExtra={(
          <>
            <select className="filter-select" aria-label={t('Employee')} value={employeeId} onChange={(event) => filterBy('employee', event.target.value)}>
              <option value="">{t('All employees')}</option>{employees.map((employee) => <option key={employee.id} value={employee.id}>{employee.name}</option>)}
            </select>
            <select className="filter-select" aria-label={t('Status')} value={state} onChange={(event) => filterBy('state', event.target.value)}>
              <option value="">{t('Every status')}</option>{AGENT_TASK_STATES.map((option) => <option key={option} value={option}>{t(AGENT_TASK_STATE_TEXT[option])}</option>)}
            </select>
            <select className="filter-select" aria-label={t('Kind')} value={kind} onChange={(event) => filterBy('kind', event.target.value)}>
              <option value="">{t('All kinds')}</option>{AGENT_TASK_KINDS.map((option) => <option key={option} value={option}>{t(AGENT_TASK_KIND_TEXT[option])}</option>)}
            </select>
          </>
        )}
        emptyMessage={filtered ? t('No tasks match these filters.') : t('No tasks yet. A task appears here when somebody asks an employee for something.')} />
    </div>
  );
}
