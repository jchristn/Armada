import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, createEmployee, getEmployee, listCaptains } from '@armada/client';
import { listAll } from '@armada/client/paging';
import type { Captain, Employee } from '@armada/client/types/models';
import EmployeeDefinitionTab from '../components/employees/EmployeeDefinitionTab';
import EmployeeFormDialog from '../components/employees/EmployeeFormDialog';
import EmployeeHistory from '../components/employees/EmployeeHistory';
import EmployeeOverview from '../components/employees/EmployeeOverview';
import RetireEmployeeDialog from '../components/employees/RetireEmployeeDialog';
import ActionMenu from '../components/shared/ActionMenu';
import ErrorModal from '../components/shared/ErrorModal';
import JsonViewer from '../components/shared/JsonViewer';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { buildEmployeeDuplicatePayload } from '../lib/duplicates';
import { employeeHref } from '../lib/employees';
import { loginIdentity } from '../lib/runtimeLogins';
import { canEdit, type ScopeViewer } from '../lib/scoping';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useRuntimeLoginOptions } from '../lib/useRuntimeLoginOptions';

const EMPLOYEES = '/organization?tab=employees';

/** One employee: who it is (Overview), how it works (Definition) and how that changed (History). */
export default function EmployeeDetail() {
  const { t } = useLocale();
  const { id = '' } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const viewer: ScopeViewer = { isAdmin, isTenantAdmin, tenantId: user?.user?.tenantId, userId: user?.user?.id };
  const [employee, setEmployee] = useState<Employee | null>(null);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [loading, setLoading] = useState(true);
  const [missing, setMissing] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [editing, setEditing] = useState(false);
  const [retiring, setRetiring] = useState(false);
  const [showJson, setShowJson] = useState(false);
  const loginOptions = useRuntimeLoginOptions();
  const names = {
    captainName: (captainId: string) => captains.find((captain) => captain.id === captainId)?.name,
    loginName: (loginId: string) => { const login = loginOptions.logins.find((option) => option.id === loginId); return login ? loginIdentity(login) : null; },
  };

  const load = useCallback(async () => {
    try {
      setEmployee(await getEmployee(id));
      setMissing(false);
      setLoadError('');
    } catch (err: unknown) {
      if (err instanceof ApiError && err.status === 404) { setEmployee(null); setMissing(true); }
      else setLoadError(apiErrorMessage(err, t('Failed to load employee.')));
    } finally {
      setLoading(false);
    }
  }, [id, t]);

  useEffect(() => { setLoading(true); setEmployee(null); void load(); }, [load]);
  // Names for the captains of the definition; without them their ids are shown.
  useEffect(() => { listAll(listCaptains).then((page) => setCaptains(page.objects)).catch(() => {}); }, []);
  useLiveRefresh(['employee.'], () => void load(), (message) => (message.data as { employeeId?: string } | undefined)?.employeeId === id);

  async function handleDuplicate() {
    if (!employee) return;
    try {
      const created = await createEmployee(buildEmployeeDuplicatePayload(employee));
      pushToast('success', t('Employee "{{name}}" duplicated.', { name: created.name }));
      navigate(employeeHref(created.id));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Duplicate failed.')));
    }
  }

  const breadcrumb = [{ label: t('Employees'), to: EMPLOYEES }, { label: employee?.name ?? id }];
  if (!employee) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Employee')} />
        {loading ? <LoadingState />
          : missing ? <EmptyState title={t('Employee not found.')} actions={<Link className="btn btn-primary" to={EMPLOYEES}>{t('Open Employees')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
            : <ErrorState message={loadError} onRetry={() => { setLoading(true); void load(); }} />}
      </div>
    );
  }

  const retired = employee.status === 'Retired';
  const canChange = !retired && canEdit(viewer, employee);
  const tabs: TabDef[] = [
    { key: 'overview', label: 'Overview', tooltip: 'Who this employee is, whom it reports to and what each of its duties asks for.', render: () => <EmployeeOverview employee={employee} /> },
    { key: 'definition', label: 'Definition', tooltip: 'How this employee works: its instructions, duties, captains and time limits.', render: () => <EmployeeDefinitionTab employee={employee} names={names} /> },
    { key: 'history', label: 'History', tooltip: 'Every revision of the definition: what changed, who changed it and why.', render: () => <EmployeeHistory employee={employee} names={names} canChange={canChange} onChanged={() => void load()} /> },
  ];
  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={employee.name} subtitle={employee.title ?? undefined}
        actions={(
          <>
            {canChange && <button type="button" className="btn btn-primary btn-sm" onClick={() => setEditing(true)} title={t('Change this employee\'s name, manager, duties, instructions and captains.')}>{t('Edit')}</button>}
            <ActionMenu id={`employee-${employee.id}`} items={[
              { label: 'View JSON', title: 'Show this employee\'s full record as JSON, as the API returns it.', onClick: () => setShowJson(true) },
              { label: 'Show in Org Chart', title: 'Open the org chart at this employee.', onClick: () => navigate(`/organization?tab=chart&employee=${encodeURIComponent(employee.id)}`) },
              { label: 'Duplicate', title: 'Create a copy of this employee under a new name, including its captain priorities, then open it.', onClick: () => void handleDuplicate() },
              ...(canChange && !employee.isBuiltIn ? [{ label: 'Retire', danger: true as const, title: 'Stop giving this employee work. Its record and history stay. You confirm first.', onClick: () => setRetiring(true) }] : []),
            ]} />
          </>
        )} />
      {loadError && <ErrorState message={loadError} onRetry={() => void load()} />}
      {retired && <p className="alert alert-warning" role="note">{t('This employee is retired. It takes no new work, and it can no longer be changed.')}</p>}
      {employee.status === 'Frozen' && <p className="alert alert-warning" role="note">{t('This employee is frozen. It takes no new work until a person unfreezes it.')}</p>}
      <Tabs tabs={tabs} defaultTabKey="overview" ariaLabel="Employee sections" />
      <ErrorModal error={error} onClose={() => setError('')} />
      <EmployeeFormDialog open={editing} employee={employee} onClose={() => setEditing(false)} onSaved={(saved) => {
        setEditing(false);
        setEmployee(saved);
        pushToast('success', t('Employee "{{name}}" saved.', { name: saved.name }));
      }} />
      <RetireEmployeeDialog employee={retiring ? employee : null} onClose={() => setRetiring(false)} onRetired={(saved) => {
        setRetiring(false);
        pushToast('warning', t('{{name}} is retired.', { name: saved.name }));
        void load();
      }} />
      <JsonViewer open={showJson} title={t('Employee: {{name}}', { name: employee.name })} data={employee} onClose={() => setShowJson(false)} />
    </div>
  );
}
