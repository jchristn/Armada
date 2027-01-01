import { View } from 'react-native';
import { Stack, useLocalSearchParams, useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { createEmployee, getEmployee, getPromptTemplate, listCaptains, resetPromptTemplate, setEmployeeCliPermissionPolicy, updateEmployee, updatePromptTemplate } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Captain, CliPermissionPolicy, Employee, EmployeeDefinition, PromptTemplate } from 'armada-ai-client/types/models';
import { STRATEGY_TEXT } from '@dashboard/lib/captainTarget';
import { prioritySummary, usesServerCaptains } from '@dashboard/lib/employeePriorities';
import { EMPLOYEE_CLI_POLICY_TOOLTIP } from '@dashboard/lib/employees';
import { isRemote } from '@dashboard/lib/remoteAgents';
import { loginIdentity } from '@dashboard/lib/runtimeLogins';
import { canEdit } from '@dashboard/lib/scoping';
import { useRuntimeLoginOptions } from '@dashboard/lib/useRuntimeLoginOptions';
import { activeHubTab } from '../../components/app/HubTabs';
import { CliPermissionPolicyField } from '../../components/cliPermissions/CliPermissionPolicyField';
import { ActionBar, DangerActions, DetailBody, DetailHeader, DetailPending, Field, FieldCard, JsonSheet, TextBlock } from '../../components/resource/DetailParts';
import { FormSheet, str } from '../../components/resource/FormSheet';
import { useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { Button } from '../../components/ui/Button';
import { SegmentedControl } from '../../components/ui/SegmentedControl';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { DUTY_EXPLANATION, GENERAL_NOTICE, dutyNames, employeeStatusBadge } from '../../lib/duties';
import { employeePath } from '../../navigation/hubLinks';
import { useNotifications } from '../../notifications/NotificationContext';
import { loadEmployees } from '../../resource/employees';
import { param } from '../../resource/links';
import { useReference } from '../../resource/lookups';
import { errorText, useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { scopeBadge, useViewer } from '../configuration/common';
import { employeeCopy } from './employeeForm';
import { EmployeeAuthority } from './EmployeeAuthority';
import { EmployeeFormSheet } from './EmployeeFormSheet';
import { EmployeeHistory } from './EmployeeHistory';
import { EmployeePrioritySheet } from './EmployeePrioritySheet';
import { EmployeeSummary } from './EmployeeSummary';
import { EmployeeTrackRecord } from './EmployeeTrackRecord';
import { PinnedNotes } from './PinnedNotes';
import { EmployeeOrders } from '../standingOrders/EmployeeOrders';
import { EmployeeWakes } from '../standingOrders/EmployeeWakes';
import { useRestoreEmployee } from './useRestoreEmployee';
import { useRetireEmployee } from './useRetireEmployee';

const TABS = ['overview', 'definition', 'authority', 'history'] as const;
type EmployeeTab = typeof TABS[number];
const TAB_TEXT: Record<EmployeeTab, string> = { overview: 'Overview', definition: 'Definition', history: 'History', authority: 'Permissions' };

interface EmployeeData {
  employee: Employee;
  /** Everyone the viewer may see, for the manager and the direct reports. */
  employees: Employee[];
  prompt: PromptTemplate | null;
  promptError: string;
}

export interface EmployeeDetailViewProps {
  id: string;
  embedded?: boolean;
  /** The tab shown first; the route passes ?tab=. */
  initialTab?: string;
  onTabChange?: (tab: string) => void;
  onRetired?: () => void;
  onChanged?: () => void;
}

/**
 * One employee (/employees/:id): Overview says who it is, whom it reports to and who reports to it,
 * its standing orders and the notes it always reads; Definition is what it
 * does (its duties, its captains and its prompt, which can be edited right here); Permissions is what it may do without
 * asking; History is every revision of that definition. Edit, Duplicate, Retire and Bring back follow the scope rules; built-in employees cannot be retired.
 */
export function EmployeeDetailView({ id, embedded, initialTab, onTabChange, onRetired, onChanged }: EmployeeDetailViewProps) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const router = useRouter();
  const viewer = useViewer();
  const { confirm, dialog } = useConfirm('employee-confirm');
  const captains = useReference<Captain>(() => listAll(listCaptains));
  const loginOptions = useRuntimeLoginOptions();
  const [tab, setTab] = useState<EmployeeTab>(() => activeHubTab(TABS, initialTab, 'overview'));
  const [list, setList] = useState<'captainPriorities' | 'ladder' | null>(null);
  const [editing, setEditing] = useState(false);
  const [promptEditing, setPromptEditing] = useState(false);
  const [jsonOpen, setJsonOpen] = useState(false);

  const { data, loading, refreshing, error, reload, refresh, setData } = useLoad<EmployeeData>(async () => {
    const [employee, employees] = await Promise.all([getEmployee(id), loadEmployees().catch(() => [] as Employee[])]);
    if (!employee.promptTemplateName) return { employee, employees, prompt: null, promptError: '' };
    try {
      return { employee, employees, prompt: await getPromptTemplate(employee.promptTemplateName), promptError: '' };
    } catch (err: unknown) {
      return { employee, employees, prompt: null, promptError: errorText(err, t('Failed to load backing prompt template.')) };
    }
  }, [id], { live: ['employee.'], fallbackError: t('Failed to load employee.') });
  useReloadOnFocus(reload);
  const { retire, sheet } = useRetireEmployee(() => {
    onChanged?.();
    if (onRetired) onRetired();
    else void reload();
  });
  const { restore, dialog: restoreDialog } = useRestoreEmployee(() => void saved());

  if (!data) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;
  const current = data;
  const { employee: p, employees, prompt, promptError } = current;
  const retired = p.status === 'Retired';
  const editable = canEdit(viewer, p) && !retired;
  const canSetPolicy = !retired && (viewer.isAdmin || viewer.isTenantAdmin);
  const reports = employees.filter((e) => e.parentEmployeeId === p.id).sort((a, b) => a.name.localeCompare(b.name));
  const employeeName = (employeeId: string) => employees.find((e) => e.id === employeeId)?.name ?? employeeId;
  const openEmployee = (employeeId: string) => router.push(employeePath(employeeId) as Href);
  const openPrompt = (name: string) => router.push(`/prompt-templates/${encodeURIComponent(name)}` as Href);
  const summaryNames = {
    captainName: (cid: string) => captains.find((c) => c.id === cid)?.name,
    loginName: (lid: string) => { const l = loginOptions.logins.find((x) => x.id === lid); return l ? loginIdentity(l) : null; },
  };

  function changeTab(next: EmployeeTab) {
    setTab(next);
    onTabChange?.(next);
  }

  async function saved() {
    onChanged?.();
    await reload();
  }

  async function changePolicy(policy: CliPermissionPolicy | null) {
    try {
      const updated = await setEmployeeCliPermissionPolicy(p.id, policy);
      setData({ ...current, employee: updated });
      pushToast('success', t('Employee "{{name}}" saved.', { name: updated.name }));
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('Save failed.')));
    }
  }

  async function duplicate() {
    try {
      const created = await createEmployee(employeeCopy(p));
      pushToast('success', t('Employee "{{name}}" duplicated.', { name: created.name }));
      onChanged?.();
      openEmployee(created.id);
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('Duplicate failed.')));
    }
  }

  function resetPrompt() {
    if (!prompt?.isBuiltIn) return;
    confirm({
      title: t('Reset Backing Prompt'),
      message: t('Reset prompt template "{{name}}" to its built-in default content? Your customizations will be lost.', { name: prompt.name }),
      confirmLabel: t('Reset'),
      danger: true,
      onConfirm: async () => {
        try {
          const result = await resetPromptTemplate(prompt.name);
          setData({ ...current, prompt: result, promptError: '' });
          pushToast('success', t('Prompt template "{{name}}" reset to default.', { name: result.name }));
        } catch (err: unknown) {
          pushToast('error', errorText(err, t('Prompt reset failed.')));
        }
      },
    });
  }

  /** The rows of a definition; the current one opens its editors, an earlier one (from a revision) only reads. */
  function definitionRows(definition: EmployeeDefinition, edit: boolean) {
    const entries = (items: EmployeeDefinition['ladder']) => (items ?? []).map((entry) => prioritySummary(entry, summaryNames)).join(' \u2192 ');
    const captainName = definition.defaultCaptainId ? (captains.find((c) => c.id === definition.defaultCaptainId)?.name ?? definition.defaultCaptainId) : t('None (default routing)');
    return (
      <>
        <Field label={t('Duties')} value={dutyNames(definition.duties, t)} testID={edit ? 'employee-duties' : undefined} />
        <Field label={t('Prompt Template Name')} value={definition.promptTemplateName} onPress={definition.promptTemplateName ? () => openPrompt(definition.promptTemplateName) : undefined} />
        <Field label={t('Captain priorities')} value={entries(definition.captainPriorities) || t('None (default routing)')} onPress={edit && editable ? () => setList('captainPriorities') : undefined} />
        {edit && usesServerCaptains(p) ? <Field label={t('Captains for conversations and disputes')} value={t('No captain is set here, so the server setting "Captains for conversations and disputes" applies to conversations.')} onPress={() => router.push('/server?tab=server' as Href)} testID="employee-server-captains" /> : null}
        <Field label={t('Tier-up ladder')} value={entries(definition.ladder) || t('None (higher tier only)')} onPress={edit && editable ? () => setList('ladder') : undefined} testID={edit ? 'employee-tier-up-ladder' : undefined} />
        <Field label={t('Selection strategy')} value={definition.selectionStrategy ? t(STRATEGY_TEXT[definition.selectionStrategy]) : t('Server setting')} onPress={edit && editable ? () => setList('captainPriorities') : undefined} testID={edit ? 'employee-strategy-value' : undefined} />
        <Field label={t('Default Captain')} value={captainName} onPress={definition.defaultCaptainId ? () => router.push(`/captains/${definition.defaultCaptainId}` as Href) : undefined} />
      </>
    );
  }

  return (
    <DetailBody embedded={embedded} refreshing={refreshing} onRefresh={() => void refresh()} testID="employee-detail">
      {!embedded ? <Stack.Screen options={{ title: p.name }} /> : null}
      <DetailHeader
        title={p.name}
        subtitle={p.id}
        testID="employee-title"
        badges={(
          <>
            <StatusBadge {...employeeStatusBadge(t, p.status)} />
            {p.isBuiltIn ? <StatusBadge label={t('Built-in')} tone="info" /> : null}
            <StatusBadge {...scopeBadge(t, p.scope)} />
          </>
        )}
      />
      {retired ? <Banner tone="info" title={t('This employee is retired. It takes no work, and its history stays here.')} /> : null}
      {!retired && p.duties.includes('General') ? <Banner tone="info" title={t(GENERAL_NOTICE)} /> : null}
      <ActionBar>
        {editable ? <Button label={t('Edit')} variant="secondary" icon="create-outline" style={resourceStyles.action} onPress={() => setEditing(true)} testID="employee-edit" /> : null}
        {retired && canEdit(viewer, p) ? <Button label={t('Bring back')} icon="arrow-undo-outline" style={resourceStyles.action} onPress={() => restore(p)} accessibilityHint={t('Let this employee take work again, under the manager it had. You confirm first.')} testID="employee-restore" /> : null}
        <Button label={t('Duplicate|verb')} variant="ghost" style={resourceStyles.action} onPress={() => void duplicate()} />
        <Button label={t('View JSON')} variant="ghost" style={resourceStyles.action} onPress={() => setJsonOpen(true)} />
      </ActionBar>
      <View style={resourceStyles.tabs}>
        <SegmentedControl
          label={t('Employee sections')}
          value={tab}
          onChange={changeTab}
          options={TABS.map((key) => ({ value: key, label: t(TAB_TEXT[key]), testID: `employee-tab-${key}` }))}
        />
      </View>

      {tab === 'overview' ? (
        <>
          <EmployeeSummary employee={p} employees={employees} />
          <EmployeeTrackRecord employee={p} captainName={(captainId) => captains.find((c) => c.id === captainId)?.name} />
          {!retired && !isRemote(p) ? <EmployeeWakes employee={p} /> : null}
          {!retired ? <EmployeeOrders employeeId={p.id} /> : null}
          <FieldCard>
            <Field label={t('Job title')} value={p.title} />
            <Field label={t('Description')} value={p.description} testID="employee-description" />
            <Field label={t('Duties')} value={dutyNames(p.duties, t)} />
            <Field
              label={t('Manager')}
              value={p.parentEmployeeId ? employeeName(p.parentEmployeeId) : t('None (answers to a person)')}
              onPress={p.parentEmployeeId ? () => openEmployee(p.parentEmployeeId!) : undefined}
              testID="employee-manager"
            />
            <CliPermissionPolicyField
              label={t('CLI tool permissions')}
              value={p.cliPermissionPolicy ?? null}
              onChange={(policy) => void changePolicy(policy)}
              allowBypass={canSetPolicy}
              disabled={!canSetPolicy}
              hint={t(EMPLOYEE_CLI_POLICY_TOOLTIP)}
              testID="employee-cli-policy"
            />
            <Field label={t('Shared')} value={p.shared ? t('Yes, every manager may give it work') : t('No')} />
            <Field label={t('Created')} value={formatDateTime(p.createdUtc)} />
            <Field label={t('Last Updated')} value={formatDateTime(p.lastUpdateUtc)} />
          </FieldCard>
          <AppText variant="caption" muted style={resourceStyles.pad}>{t(DUTY_EXPLANATION)}</AppText>
          <FieldCard title={t('Direct reports')} testID="employee-reports">
            {reports.length === 0 ? <AppText muted style={resourceStyles.pad}>{t('Nobody reports to this employee.')}</AppText> : null}
            {reports.map((report) => <Field key={report.id} label={dutyNames(report.duties, t)} value={report.name} onPress={() => openEmployee(report.id)} testID={`employee-report-${report.name}`} />)}
          </FieldCard>
          {!retired ? <PinnedNotes employee={p} /> : null}
        </>
      ) : null}

      {tab === 'definition' ? (
        <>
          <FieldCard testID="employee-definition">{definitionRows(p, true)}</FieldCard>
          <FieldCard title={t('Backing Prompt')} testID="employee-prompt">
            <AppText variant="caption" muted style={resourceStyles.pad}>{t('This is the prompt template Armada resolves when this employee is assigned to a mission. Edit it here to change future mission instructions.')}</AppText>
            {prompt ? (
              <>
                <Field label={t('Template Name')} value={prompt.name} />
                <Field label={t('Template Type')} value={prompt.isBuiltIn ? t('Built-in') : t('Custom')} />
                <Field label={t('Template Description')} value={prompt.description} />
              </>
            ) : <AppText color={promptError ? 'danger' : undefined} muted={!promptError} style={resourceStyles.pad}>{promptError || t('No prompt template is linked to this employee.')}</AppText>}
          </FieldCard>
          {prompt ? <TextBlock title={t('Prompt Content')} text={prompt.content} mono /> : null}
          {prompt ? (
            <ActionBar>
              <Button label={`${t('Edit')}: ${t('Backing Prompt')}`} variant="secondary" icon="create-outline" style={resourceStyles.action} onPress={() => setPromptEditing(true)} testID="employee-prompt-edit" />
              {prompt.isBuiltIn ? <Button label={t('Reset to Default')} variant="ghost" style={resourceStyles.action} onPress={resetPrompt} /> : null}
            </ActionBar>
          ) : null}
        </>
      ) : null}

      {tab === 'authority' ? <EmployeeAuthority employee={p} /> : null}

      {tab === 'history' ? (
        <EmployeeHistory employee={p} editable={editable} employeeName={employeeName} definitionFields={(definition) => definitionRows(definition, false)} names={summaryNames} onRestored={() => void saved()} />
      ) : null}

      {editing ? <EmployeeFormSheet employee={p} onClose={() => setEditing(false)} onSaved={saved} /> : null}
      <FormSheet
        testID="employee-prompt-form"
        open={promptEditing}
        title={t('Backing Prompt')}
        initial={{ description: prompt?.description ?? '', content: prompt?.content ?? '' }}
        fields={() => [
          { kind: 'text', key: 'description', label: t('Template Description'), placeholder: t('Optional prompt template description...') },
          { kind: 'multiline', key: 'content', label: t('Prompt Content') },
        ]}
        submitLabel={t('Save Prompt')}
        onClose={() => setPromptEditing(false)}
        onSubmit={async (v) => {
          if (!prompt) return;
          try {
            const result = await updatePromptTemplate(prompt.name, { content: str(v, 'content'), description: str(v, 'description').trim() || undefined });
            setData({ ...current, prompt: result, promptError: '' });
            setPromptEditing(false);
            pushToast('success', t('Prompt template "{{name}}" saved.', { name: result.name }));
          } catch (err: unknown) {
            throw new Error(errorText(err, t('Prompt save failed.')));
          }
        }}
      />
      {list ? (
        <EmployeePrioritySheet
          employee={p}
          list={list}
          onClose={() => setList(null)}
          onSave={async (routing) => {
            await updateEmployee(p.id, list === 'ladder' ? { ladder: routing.ladder } : routing);
            pushToast('success', t('Employee "{{name}}" saved.', { name: p.name }));
            await saved();
          }}
        />
      ) : null}
      {editable && !p.isBuiltIn ? <DangerActions><Button label={t('Retire')} variant="dangerQuiet" style={resourceStyles.action} onPress={() => retire(p)} testID="employee-retire" /></DangerActions> : null}
      <JsonSheet open={jsonOpen} title={t('Employee: {{name}}', { name: p.name })} data={p} onClose={() => setJsonOpen(false)} />
      {sheet}
      {restoreDialog}
      {dialog}
    </DetailBody>
  );
}

/** The /employees/:id route (?tab= names the tab). */
export function EmployeeDetailRoute() {
  const router = useRouter();
  const params = useLocalSearchParams<{ id: string; tab?: string }>();
  return <EmployeeDetailView id={param(params.id)} initialTab={param(params.tab)} onTabChange={(tab) => router.setParams({ tab })} />;
}
