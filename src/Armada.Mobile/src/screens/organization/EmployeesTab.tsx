import { useRouter, type Href } from 'expo-router';
import { useMemo, useState } from 'react';
import { createEmployee } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { jobTitle } from '@dashboard/lib/employees';
import { canEdit } from '@dashboard/lib/scoping';
import { MasterDetail, useSelection } from '../../components/resource/Hub';
import { ResourceList, StatRow } from '../../components/resource/ResourceList';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { DUTIES, dutyName, dutyNames, employeeStatusBadge } from '../../lib/duties';
import { employeePath } from '../../navigation/hubLinks';
import { useNotifications } from '../../notifications/NotificationContext';
import { loadEmployees } from '../../resource/employees';
import { errorText, useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { scopeBadge, useViewer } from '../configuration/common';
import { EmployeeDetailView } from './EmployeeDetail';
import { employeeCopy } from './employeeForm';
import { EmployeeFormSheet } from './EmployeeFormSheet';
import { useRestoreEmployee } from './useRestoreEmployee';
import { useRetireEmployee } from './useRetireEmployee';

/**
 * Organization > Employees: everyone who works in the organization, with their duties, status and prompt. Create is open
 * to everyone (personal scope for regular users); edit and retire follow the scope rules, and built-in employees cannot
 * be retired. Retired employees show under their own status filter, where they can be brought back.
 */
export function EmployeesTab() {
  const { t, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const router = useRouter();
  const viewer = useViewer();
  const selection = useSelection(employeePath);
  const { data, loading, refreshing, error, reload, refresh } = useLoad(() => loadEmployees(true), [], { live: ['employee.'], fallbackError: t('Failed to load employees.') });
  useReloadOnFocus(reload);
  const employees = useMemo(() => [...(data ?? [])].sort((a, b) => a.name.localeCompare(b.name)), [data]);
  const names = useMemo(() => new Map(employees.map((e) => [e.id, e.name])), [employees]);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('present');
  const [duty, setDuty] = useState('all');
  const [editing, setEditing] = useState<Employee | 'new' | null>(null);
  const { retire, sheet } = useRetireEmployee((employee) => {
    if (selection.selected === employee.id) selection.clear();
    void reload();
  });
  const { restore, dialog: restoreDialog } = useRestoreEmployee(() => void reload());

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    return employees.filter((p) => (!term || [p.name, p.title, p.description, p.promptTemplateName, p.id].some((v) => (v ?? '').toLowerCase().includes(term)))
      && (status === 'present' ? p.status !== 'Retired' : p.status === status)
      && (duty === 'all' || (p.duties as string[]).includes(duty)));
  }, [employees, search, status, duty]);

  async function duplicate(p: Employee) {
    try {
      const created = await createEmployee(employeeCopy(p));
      pushToast('success', t('Employee "{{name}}" duplicated.', { name: created.name }));
      await reload();
      selection.open(created.id);
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('Duplicate failed.')));
    }
  }

  const list = (
    <ResourceList
      testID="employees"
      items={filtered}
      keyOf={(p) => p.id}
      loading={loading}
      error={error}
      onRetry={() => void reload()}
      refreshing={refreshing}
      onRefresh={() => void refresh()}
      search={{ value: search, onChange: setSearch, placeholder: t('Search...') }}
      filters={[
        {
          key: 'status', label: t('Status'), value: status, allValue: 'present', onChange: setStatus,
          options: [{ value: 'present', label: t('All except retired') }, { value: 'Active', label: t('Active') }, { value: 'Frozen', label: t('Frozen') }, { value: 'Retired', label: t('Retired') }],
        },
        { key: 'duty', label: t('Duty'), value: duty, onChange: setDuty, options: [{ value: 'all', label: t('All duties') }, ...DUTIES.map((d) => ({ value: d, label: dutyName(d, t) }))] },
      ]}
      header={(
        <>
          <StatRow stats={[
            { label: t('Employees'), value: employees.filter((p) => p.status !== 'Retired').length },
            { label: t('Built-in'), value: employees.filter((p) => p.isBuiltIn).length },
            { label: t('Active'), value: employees.filter((p) => p.status === 'Active').length },
          ]} />
          <Button label={t('Employee')} icon="add" onPress={() => setEditing('new')} style={resourceStyles.create} testID="employees-create" />
        </>
      )}
      emptyTitle={employees.length > 0 ? t('No employees match the current filters.') : t('No employees configured.')}
      renderItem={(p) => {
        const editable = canEdit(viewer, p) && p.status !== 'Retired';
        const manager = p.parentEmployeeId ? names.get(p.parentEmployeeId) : null;
        return (
          <ResourceRow
            testID={`employee-row-${p.name}`}
            title={p.name}
            subtitle={[jobTitle(p), dutyNames(p.duties, t), manager ? t('Reports to {{name}}', { name: manager }) : null].filter(Boolean).join(' \u2022 ')}
            badge={p.status !== 'Active' ? employeeStatusBadge(t, p.status) : p.isBuiltIn ? { label: t('Built-in'), tone: 'info' } : scopeBadge(t, p.scope)}
            meta={formatRelativeTime(p.lastUpdateUtc)}
            selected={selection.selected === p.id}
            onPress={() => selection.open(p.id)}
            actions={[
              ...(editable ? [{ key: 'edit', label: t('Edit'), icon: 'create-outline' as const, onPress: () => setEditing(p) }] : []),
              { key: 'duplicate', label: t('Duplicate|verb'), icon: 'copy-outline' as const, onPress: () => void duplicate(p) },
              { key: 'prompt', label: t('Edit Backing Prompt'), icon: 'document-text-outline' as const, onPress: () => router.push(`/prompt-templates/${encodeURIComponent(p.promptTemplateName)}` as Href) },
              ...(p.status === 'Retired' && canEdit(viewer, p) ? [{ key: 'restore', label: t('Bring back'), icon: 'arrow-undo-outline' as const, onPress: () => restore(p) }] : []),
              ...(!p.isBuiltIn && editable ? [{ key: 'retire', label: t('Retire'), icon: 'archive-outline' as const, tone: 'danger' as const, onPress: () => retire(p) }] : []),
            ]}
          />
        );
      }}
    />
  );

  return (
    <>
      <MasterDetail
        list={list}
        detail={selection.selected ? <EmployeeDetailView key={selection.selected} id={selection.selected} embedded onRetired={() => { selection.clear(); void reload(); }} onChanged={() => void reload()} /> : null}
        onBack={selection.clear}
      />
      {editing ? <EmployeeFormSheet employee={editing === 'new' ? null : editing} onClose={() => setEditing(null)} onSaved={reload} /> : null}
      {sheet}
      {restoreDialog}
    </>
  );
}
