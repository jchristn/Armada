import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, createConversation, createEmployee, getEmployee, listCaptains, restoreEmployee, setEmployeeCliPermissionPolicy } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Captain, CliPermissionPolicy, Employee, Freeze } from 'armada-ai-client/types/models';
import AgentActs from '../components/activity/AgentActs';
import AgentCardTab from '../components/employees/AgentCardTab';
import ContactEmployee from '../components/employees/ContactEmployee';
import EmployeeDefinitionTab from '../components/employees/EmployeeDefinitionTab';
import EmployeeFormDialog from '../components/employees/EmployeeFormDialog';
import EmployeeHistory from '../components/employees/EmployeeHistory';
import EmployeeIncoming from '../components/employees/EmployeeIncoming';
import EmployeeNotes from '../components/employees/EmployeeNotes';
import EmployeeOverview from '../components/employees/EmployeeOverview';
import RetireEmployeeDialog from '../components/employees/RetireEmployeeDialog';
import EmployeeAuthorityTab from '../components/executives/EmployeeAuthorityTab';
import MoveEmployeeDialog from '../components/organization/MoveEmployeeDialog';
import RemoteAgentPanel from '../components/a2a/RemoteAgentPanel';
import SendTaskDialog from '../components/a2a/SendTaskDialog';
import PlaceFreezeDialog from '../components/freezes/PlaceFreezeDialog';
import ReleaseFreezeDialog from '../components/freezes/ReleaseFreezeDialog';
import ActionMenu from '../components/shared/ActionMenu';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import JsonViewer from '../components/shared/JsonViewer';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { buildEmployeeDuplicatePayload } from '../lib/duplicates';
import { conversationPath } from '../lib/askNavigation';
import { employeeHref, jobTitle, listWorkingEmployees } from '../lib/employees';
import { agentTaskHref } from '../lib/agentTasks';
import { conversationCaptain } from '../lib/firstAnswer';
import { isRemote } from '../lib/remoteAgents';
import { canRelease, freezeByEmployee, FREEZES_PATH } from '../lib/freezes';
import { loginIdentity } from '../lib/runtimeLogins';
import { canEdit, type ScopeViewer } from '../lib/scoping';
import { useActiveFreezes } from '../lib/useActiveFreezes';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useRuntimeLoginOptions } from '../lib/useRuntimeLoginOptions';

const EMPLOYEES = '/organization?tab=employees';

/**
 * One employee: who it is (Overview), how it works (Definition, with its skills), what it may do (Permissions), what it
 * did (Activity), how that changed (History, with trials) and how others see it (Agent Card). Talk opens a conversation
 * with it.
 */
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
  const [restoring, setRestoring] = useState(false);
  const [freezing, setFreezing] = useState(false);
  const [releasing, setReleasing] = useState<Freeze | null>(null);
  const [moving, setMoving] = useState(false);
  const [starting, setStarting] = useState(false);
  const [sending, setSending] = useState(false);
  const [showJson, setShowJson] = useState(false);
  const loginOptions = useRuntimeLoginOptions();
  const names = {
    captainName: (captainId: string) => captains.find((captain) => captain.id === captainId)?.name,
    loginName: (loginId: string) => { const login = loginOptions.logins.find((option) => option.id === loginId); return login ? loginIdentity(login) : null; },
  };

  // A freeze on a manager or on everything holds this employee too. Who is above it is read only when a team is frozen.
  const freezes = useActiveFreezes();
  const teamFrozen = freezes.some((candidate) => candidate.scope === 'Subtree');
  const [colleagues, setColleagues] = useState<Employee[]>([]);
  useEffect(() => { if (teamFrozen) listWorkingEmployees().then(setColleagues).catch(() => undefined); }, [teamFrozen]);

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

  // An executive has an office with its conversations; any other employee gets a new conversation of its own.
  async function handleTalk() {
    if (!employee) return;
    try {
      setStarting(true);
      // A conversation without a captain takes no message, so it starts with the one the person used last, or the first that is free.
      const captainId = captains.find((captain) => captain.id === window.localStorage.getItem('armada_ask_captain'))?.id ?? conversationCaptain(captains)?.id ?? null;
      const conversation = await createConversation({ employeeId: employee.id, captainId, title: t('Talk with {{name}}', { name: employee.name }) });
      navigate(conversationPath(conversation.id));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The conversation could not be started.')));
    } finally {
      setStarting(false);
    }
  }

  async function handlePolicy(policy: CliPermissionPolicy | null) {
    try {
      const saved = await setEmployeeCliPermissionPolicy(id, policy);
      setEmployee(saved);
      pushToast('success', t('Employee "{{name}}" saved.', { name: saved.name }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Save failed.')));
    }
  }

  async function handleRestore() {
    setRestoring(false);
    try {
      setEmployee((await restoreEmployee(id)).employee);
      pushToast('success', t('{{name}} is back.', { name: employee?.name ?? id }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The employee could not be brought back.')));
    }
  }

  const breadcrumb = [{ label: t('Employees'), to: EMPLOYEES }, { label: employee?.name ?? id, literal: true }];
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
  const freeze = retired ? undefined : freezeByEmployee(freezes, [employee, ...colleagues.filter((other) => other.id !== employee.id)]).get(employee.id);
  const canChange = !retired && canEdit(viewer, employee);
  const canExpose = !retired && (isAdmin || isTenantAdmin || (!!employee.ownerUserId && employee.ownerUserId === user?.user?.id));
  const canFreeze = employee.status === 'Active' && (isTenantAdmin || (!!employee.ownerUserId && employee.ownerUserId === user?.user?.id));
  const activityTabs: TabDef[] = [
    { key: 'acts', label: 'Acts', tooltip: 'What this employee did without asking, with the permission that allowed each act.', render: () => <AgentActs employeeId={employee.id} /> },
    { key: 'incoming', label: 'Incoming', tooltip: 'Messages, assignments and finished work that others sent it.', hidden: isRemote(employee), render: () => <EmployeeIncoming employee={employee} /> },
    { key: 'memory', label: 'Memory', tooltip: 'The notes it keeps, who wrote each and whether it is trusted.', render: () => <EmployeeNotes employee={employee} /> },
  ];
  const tabs: TabDef[] = [
    { key: 'overview', label: 'Overview', tooltip: 'Who this employee is, whom it reports to and what each of its duties asks for.', render: () => <EmployeeOverview employee={employee} frozen={!!freeze} canSetPolicy={!retired && (isAdmin || isTenantAdmin)} onSetPolicy={(policy) => void handlePolicy(policy)} captainName={names.captainName} /> },
    { key: 'definition', label: 'Definition', tooltip: 'How this employee works: its instructions, duties, skills, captains and time limits.', render: () => <EmployeeDefinitionTab employee={employee} names={names} canChange={canChange} /> },
    { key: 'authority', label: 'Permissions', tooltip: 'What this employee may do without asking a person, and what it asks for first.', render: () => <EmployeeAuthorityTab employee={employee} /> },
    { key: 'activity', label: 'Activity', tooltip: 'What this employee did without asking, what others sent it and what it remembers.', render: () => <Tabs param="view" ariaLabel="Activity" tabs={activityTabs} /> },
    { key: 'history', label: 'History', tooltip: 'Every revision of the definition: what changed, who changed it and why, and the trials of new ones.', render: () => <EmployeeHistory employee={employee} names={names} canChange={canChange} onChanged={() => void load()} /> },
    { key: 'agent-card', label: 'Agent Card', tooltip: 'How other agents see this employee: the card Armada generates, what was written over it, and what to improve.', render: () => (isRemote(employee) ? <RemoteAgentPanel employee={employee} canChange={canChange} onChanged={() => void load()} /> : <AgentCardTab employee={employee} canChange={canChange} canExpose={canExpose} onEmployee={setEmployee} />) },
  ];
  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={<span data-i18n-skip="true">{employee.name}</span>} subtitle={jobTitle(employee) ?? undefined}
        actions={(
          <>
            {!retired && isRemote(employee) && <button type="button" className="btn btn-sm" onClick={() => setSending(true)} title={t('Send the agent behind this employee a task. Its answer comes back as the result.')}>{t('Send a task')}</button>}
            {canChange && <button type="button" className="btn btn-sm" onClick={() => setEditing(true)} title={t('Change this employee\'s name, manager, duties, instructions and captains.')}>{t('Edit')}</button>}
            <ActionMenu id={`employee-${employee.id}`} items={[
              { label: 'View JSON', title: 'Show this employee\'s full record as JSON, as the API returns it.', onClick: () => setShowJson(true) },
              { label: 'Show in Org Chart', title: 'Open the org chart at this employee.', onClick: () => navigate(`/organization?tab=chart&employee=${encodeURIComponent(employee.id)}`) },
              ...(canChange ? [{ label: 'Move to...', title: 'Choose a new manager. You see the authority it would lose before it moves.', onClick: () => setMoving(true) }] : []),
              { label: 'Duplicate|verb', title: 'Create a copy of this employee under a new name, including its captain priorities, then open it.', onClick: () => void handleDuplicate() },
              ...(retired && canEdit(viewer, employee) ? [{ label: 'Bring back', title: 'Let this employee take work again, under the manager it had. You confirm first.', onClick: () => setRestoring(true) }] : []),
              ...(canFreeze ? [{ label: 'Freeze', danger: true as const, title: 'Hold its work back until a person releases it. You see first what stops.', onClick: () => setFreezing(true) }] : []),
              ...(canChange && !employee.isBuiltIn ? [{ label: 'Retire', danger: true as const, title: 'Stop giving this employee work. Its record and history stay. You confirm first.', onClick: () => setRetiring(true) }] : []),
            ]} />
          </>
        )} />
      {loadError && <ErrorState message={loadError} onRetry={() => void load()} />}
      {retired && <p className="alert alert-warning" role="note">{t('This employee is retired. It takes no new work and cannot be changed. Its record and history stay.')}</p>}
      {(freeze || employee.status === 'Frozen') && <p className="alert alert-warning" role="note">{t('This employee is frozen. It takes no new work until a person releases it.')} {freeze?.reason} <Link to={FREEZES_PATH}>{t('See freezes')}</Link>{freeze && canRelease(freeze, viewer) && <> <button type="button" className="btn btn-sm" onClick={() => setReleasing(freeze)}>{t('Release Freeze')}</button></>}</p>}
      {releasing && <ReleaseFreezeDialog freeze={releasing} onClose={() => setReleasing(null)} onReleased={() => { setReleasing(null); void load(); }} />}
      {!retired && !isRemote(employee) && <ContactEmployee employee={employee} onTalk={() => void handleTalk()} starting={starting} frozen={!!freeze || employee.status === 'Frozen'} />}
      <Tabs tabs={tabs} defaultTabKey="overview" ariaLabel="Employee sections" />
      <ConfirmDialog open={restoring} title={t('Bring {{name}} back?', { name: employee.name })} message={t('It takes work again with the definition it had, under its old manager if that one still works here. Permissions that stopped stay stopped, and the employees that moved stay where they are.')} confirmLabel={t('Bring back')} onConfirm={() => void handleRestore()} onCancel={() => setRestoring(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
      <EmployeeFormDialog open={editing} employee={employee} onClose={() => setEditing(false)} onSaved={(saved) => {
        setEditing(false);
        setEmployee(saved);
        pushToast('success', t('Employee "{{name}}" saved.', { name: saved.name }));
      }} />
      {sending && <SendTaskDialog employee={employee} onClose={() => setSending(false)} onSent={(task) => navigate(agentTaskHref(task.id))} />}
      {moving && <MoveEmployeeDialog employee={employee} onClose={() => setMoving(false)} onMoved={() => { setMoving(false); pushToast('success', t('{{name}} moved.', { name: employee.name })); void load(); }} />}
      {freezing && <PlaceFreezeDialog scopes={['Employee', 'Subtree']} scopeId={employee.id} name={employee.name} onClose={() => setFreezing(false)} onPlaced={() => { setFreezing(false); void load(); }} />}
      <RetireEmployeeDialog employee={retiring ? employee : null} onClose={() => setRetiring(false)} onRetired={(saved) => {
        setRetiring(false);
        pushToast('warning', t('{{name}} is retired.', { name: saved.name }));
        void load();
      }} />
      <JsonViewer open={showJson} title={t('Employee: {{name}}', { name: employee.name })} data={employee} onClose={() => setShowJson(false)} />
    </div>
  );
}
