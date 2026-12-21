import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { apiErrorMessage, createEmployee, enumerateEmployees } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee } from 'armada-ai-client/types/models';
import DutyBadges from '../components/employees/DutyBadges';
import EmployeeFormDialog from '../components/employees/EmployeeFormDialog';
import EmployeeRef from '../components/employees/EmployeeRef';
import RetireEmployeeDialog from '../components/employees/RetireEmployeeDialog';
import ActionMenu from '../components/shared/ActionMenu';
import CopyButton from '../components/shared/CopyButton';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import ErrorModal from '../components/shared/ErrorModal';
import JsonViewer from '../components/shared/JsonViewer';
import PageHeader from '../components/shared/PageHeader';
import ScopeBadge from '../components/shared/ScopeBadge';
import { EmptyState, ErrorState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { DUTIES, DUTY_EXPLANATION, dutyName } from '../lib/duties';
import { buildEmployeeDuplicatePayload } from '../lib/duplicates';
import { EMPLOYEE_STATUS_TEXT, employeeHref } from '../lib/employees';
import { freezeByEmployee } from '../lib/freezes';
import { canEdit, type ScopeViewer } from '../lib/scoping';
import { useActiveFreezes } from '../lib/useActiveFreezes';
import { useAutoRefresh } from '../lib/useAutoRefresh';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useResourceTable } from '../lib/useResourceTable';

/** Organization > Employees: everyone who can be given work, with duties, manager and status. */
export default function Employees() {
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const viewer: ScopeViewer = { isAdmin, isTenantAdmin, tenantId: user?.user?.tenantId, userId: user?.user?.id };
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [showRetired, setShowRetired] = useState(false);
  const [loading, setLoading] = useState(true);
  // The first load has finished (an auto-refresh of an empty list must not flash the loading state).
  const [loaded, setLoaded] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [form, setForm] = useState<{ open: boolean; employee: Employee | null }>({ open: false, employee: null });
  const [retiring, setRetiring] = useState<Employee | null>(null);
  const [json, setJson] = useState<Employee | null>(null);

  const byId = useMemo(() => new Map(employees.map((employee) => [employee.id, employee])), [employees]);
  const managerName = (employee: Employee) => (employee.parentEmployeeId ? byId.get(employee.parentEmployeeId)?.name ?? employee.parentEmployeeId : '');

  const freezes = useActiveFreezes();
  const freezeOf = useMemo(() => freezeByEmployee(freezes, employees), [freezes, employees]);
  const statusOf = (employee: Employee) => (employee.status === 'Active' && freezeOf.has(employee.id) ? 'Frozen' : employee.status);

  const table = useResourceTable({
    rows: employees,
    getId: (e) => e.id,
    columnValues: {
      name: (e) => e.name.toLowerCase(),
      title: (e) => (e.title ?? '').toLowerCase(),
      duties: (e) => e.duties.join(' ').toLowerCase(),
      manager: (e) => managerName(e).toLowerCase(),
      status: statusOf,
      description: (e) => (e.description ?? '').toLowerCase(),
      promptTemplateName: (e) => e.promptTemplateName.toLowerCase(),
      isBuiltIn: (e) => (e.isBuiltIn ? '1' : '0'),
      createdUtc: (e) => e.createdUtc,
    },
    initialSortField: 'name',
    initialSortDir: 'asc',
    initialPageSize: 25,
  });

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const result = await listAll(enumerateEmployees, { excludeRetired: !showRetired });
      setEmployees(result.objects);
      setLoadError('');
    } catch (err: unknown) {
      setLoadError(apiErrorMessage(err, t('Failed to load employees.')));
    } finally {
      setLoading(false);
      setLoaded(true);
    }
  }, [showRetired, t]);

  useEffect(() => { void load(); }, [load]);
  const { seconds: refreshSeconds, setSeconds: setRefreshSeconds } = useAutoRefresh('employees', load);
  useLiveRefresh(['employee.'], () => void load());

  async function handleDuplicate(employee: Employee) {
    try {
      const created = await createEmployee(buildEmployeeDuplicatePayload(employee));
      pushToast('success', t('Employee "{{name}}" duplicated.', { name: created.name }));
      navigate(employeeHref(created.id));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Duplicate failed.')));
    }
  }

  const textFilter = (key: string, label: string, title: string) => (
    <input type="text" className="col-filter" aria-label={t(label)} title={t(title)} value={table.colFilters[key] ?? ''} onChange={(e) => table.setColFilter(key, e.target.value)} placeholder={t('Filter...')} />
  );

  const columns: DataTableColumn<Employee>[] = [
    {
      key: 'id', label: t('ID'), required: true, headerTitle: t('Unique employee ID. It stays the same when the employee is renamed.'), cellClassName: 'mono text-dim table-id-cell',
      render: (e) => (
        <span className="id-display">
          <span className="id-value" title={e.id}>{e.id}</span>
          <CopyButton text={e.id} onClick={(event) => event.stopPropagation()} />
        </span>
      ),
    },
    {
      key: 'name', label: t('Name'), required: true, sortKey: 'name', headerTitle: t('Employee name, as missions and pipeline stages show it, such as Software Engineer or Code Reviewer. Click to sort.'), cellClassName: 'cell-ident',
      filter: textFilter('name', 'Name', 'Show only employees whose name contains this text (not case sensitive).'),
      render: (e) => <strong><EmployeeRef name={e.name} id={e.id} /></strong>,
    },
    {
      key: 'title', label: t('Job title'), sortKey: 'title', headerTitle: t('Job title, shown beside the name in the org chart.'), defaultHidden: true,
      clearFilter: () => table.setColFilter('title', ''),
      filter: textFilter('title', 'Job title', 'Show only employees whose job title contains this text.'),
      render: (e) => e.title || '-',
    },
    {
      key: 'duties', label: t('Duties'), sortKey: 'duties', headerTitle: t(DUTY_EXPLANATION),
      clearFilter: () => table.setColFilter('duties', ''),
      filter: (
        <select className="col-filter" aria-label={t('Duties')} title={t('Show only employees that have this duty.')} value={table.colFilters.duties ?? ''} onChange={(e) => table.setColFilter('duties', e.target.value)}>
          <option value="">{t('All')}</option>
          {DUTIES.map((duty) => <option key={duty} value={duty.toLowerCase()}>{dutyName(duty, t)}</option>)}
        </select>
      ),
      render: (e) => <DutyBadges duties={e.duties} />,
    },
    {
      key: 'manager', label: t('Manager'), sortKey: 'manager', headerTitle: t('The employee this one reports to. One with no manager answers to a person.'), cellClassName: 'cell-ident',
      clearFilter: () => table.setColFilter('manager', ''),
      filter: textFilter('manager', 'Manager', 'Show only employees whose manager\'s name contains this text.'),
      render: (e) => <EmployeeRef name={managerName(e)} id={e.parentEmployeeId} empty={t('None')} />,
    },
    { key: 'status', label: t('Status'), sortKey: 'status', headerTitle: t('Active employees take new work. Frozen and retired ones do not.'), render: (e) => { const status = statusOf(e); return <StatusBadge status={status} title={t(EMPLOYEE_STATUS_TEXT[status] ?? '')} />; } },
    {
      key: 'description', label: t('Description'), sortKey: 'description', headerTitle: t('What this employee does. Hover a value for the full text; click to sort.'), cellClassName: 'text-dim truncate-cell',
      clearFilter: () => table.setColFilter('description', ''),
      filter: textFilter('description', 'Description', 'Show only employees whose description contains this text.'),
      render: (e) => e.description ? <span className="truncate-text" title={e.description}>{e.description}</span> : '-',
    },
    {
      key: 'promptTemplateName', label: t('Prompt Template'), sortKey: 'promptTemplateName', headerTitle: t('The prompt template that holds this employee\'s instructions for the captain. Click to sort.'), cellClassName: 'mono text-dim cell-ident', defaultHidden: true,
      clearFilter: () => table.setColFilter('promptTemplateName', ''),
      filter: textFilter('promptTemplateName', 'Prompt Template', 'Show only employees whose prompt template name contains this text.'),
      render: (e) => e.promptTemplateName,
    },
    { key: 'visibility', label: t('Visibility'), headerTitle: t('Tenant-wide employees are usable by everyone in the tenant and edited by admins; personal ones only by their owner.'), render: (e) => <ScopeBadge scope={e.scope} /> },
    { key: 'isBuiltIn', label: t('Built-in'), sortKey: 'isBuiltIn', headerTitle: t('Built-in employees ship with Armada. They cannot be renamed or retired.'), render: (e) => (e.isBuiltIn ? <span className="tag built-in" title={t('Built-in employees ship with Armada. They cannot be renamed or retired.')}>{t('Built-in')}</span> : <span className="text-dim">-</span>) },
    {
      key: 'created', label: t('Created'), sortKey: 'createdUtc', headerTitle: t('When this employee was created. Hover a value for the exact time; click to sort.'),
      cellClassName: 'text-dim cell-nowrap', cellTitle: (e) => formatDateTime(e.createdUtc),
      render: (e) => formatRelativeTime(e.createdUtc),
    },
    {
      key: 'actions', label: t('Actions'), headerTitle: t('Open the menu in a row to view, edit, duplicate or retire that employee, or edit its prompt template.'), fixed: true, interactive: true, className: 'text-right',
      render: (e) => {
        const canChange = e.status !== 'Retired' && canEdit(viewer, e);
        return (
          <ActionMenu id={`employee-${e.id}`} items={[
            { label: 'View Detail', title: 'Open this employee\'s page with its duties, definition and history.', onClick: () => navigate(employeeHref(e.id)) },
            ...(canChange ? [{ label: 'Edit', title: 'Change this employee\'s name, manager, duties, instructions and captains.', onClick: () => setForm({ open: true, employee: e }) }] : []),
            { label: 'Duplicate|verb', title: 'Create a copy of this employee under a new name, including its captain priorities, then open it.', onClick: () => void handleDuplicate(e) },
            { label: 'Edit Backing Prompt', title: 'Open the prompt template this employee uses. Changes there affect every employee that uses that template.', onClick: () => navigate(`/prompt-templates/${encodeURIComponent(e.promptTemplateName)}`) },
            { label: 'Show in Org Chart', title: 'Open the org chart at this employee.', onClick: () => navigate(`/organization?tab=chart&employee=${encodeURIComponent(e.id)}`) },
            { label: 'View JSON', title: 'Show this employee\'s full record as JSON, as the API returns it.', onClick: () => setJson(e) },
            ...(canChange && !e.isBuiltIn ? [{ label: 'Retire', danger: true as const, title: 'Stop giving this employee work. Its record and history stay. You confirm first.', onClick: () => setRetiring(e) }] : []),
          ]} />
        );
      },
    },
  ];

  const newExecutive = <Link className="btn btn-sm" to="/executives/new" title={t('Create an agent you talk to, and choose what it may do without asking.')}>+ {t('Executive')}</Link>;
  const createButton = <button type="button" className="btn btn-primary btn-sm" onClick={() => setForm({ open: true, employee: null })} title={t('Create an employee: a name, the duties it takes, its instructions and the captains that do its work.')}>+ {t('Employee')}</button>;
  return (
    <div>
      <PageHeader title={t('Employees')} subtitle={t('Who does the work: each employee has duties, instructions, a manager and the captains that run it. Employees replace the personas of Armada 1.x.')} actions={<>{newExecutive}{createButton}</>} />
      <ErrorModal error={error} onClose={() => setError('')} />
      <EmployeeFormDialog open={form.open} employee={form.employee} onClose={() => setForm({ ...form, open: false })} onSaved={(saved) => {
        pushToast('success', form.employee ? t('Employee "{{name}}" saved.', { name: saved.name }) : t('Employee "{{name}}" created.', { name: saved.name }));
        setForm({ open: false, employee: null });
        void load();
      }} />
      <RetireEmployeeDialog employee={retiring} onClose={() => setRetiring(null)} onRetired={(saved) => {
        setRetiring(null);
        pushToast('warning', t('{{name}} is retired.', { name: saved.name }));
        void load();
      }} />
      <JsonViewer open={!!json} title={t('Employee: {{name}}', { name: json?.name ?? '' })} data={json} onClose={() => setJson(null)} />
      {loadError && <ErrorState message={loadError} onRetry={() => void load()} />}
      <DataTable
        loading={loading && !loaded}
        tableKey="employees"
        columns={columns}
        rows={table.paginated}
        rowKey={(e) => e.id}
        onRowClick={(e) => navigate(employeeHref(e.id))}
        sort={table.sortState}
        pagination={table.paginationProps}
        autoRefresh={{ seconds: refreshSeconds, onChange: setRefreshSeconds }}
        onRefresh={load}
        refreshTitle={t('Refresh employee data')}
        toolbarExtra={(
          <label className="table-toolbar-check" title={t('Also list employees that are retired and take no new work.')}>
            <input type="checkbox" checked={showRetired} onChange={(e) => setShowRetired(e.target.checked)} /> {t('Show retired')}
          </label>
        )}
        emptyMessage={t('No employees match the current filters.')}
        placeholder={employees.length === 0 && loaded && !loadError && !loading
          ? <EmptyState title={t('No employees yet')} actions={createButton}>{t('Create one to give pipelines and missions somebody to do the work. Armada adds its built-in employees when the Admiral starts.')}</EmptyState>
          : undefined}
      />
    </div>
  );
}
