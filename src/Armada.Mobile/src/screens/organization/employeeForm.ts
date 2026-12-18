import type { Duty, Employee, EmployeeCreateRequest, EmployeeUpdateRequest } from 'armada-ai-client/types/models';
import { duplicateDisplayName } from '@dashboard/lib/duplicates';
import { bool, str, strOrNull, type FormField, type FormValues } from '../../components/resource/FormSheet';
import type { Translate } from '../../i18n/LocaleContext';
import { DUTIES, DUTY_DESCRIPTIONS, DUTY_EXPLANATION, dutyName } from '../../lib/duties';

/** Template name options for employee forms. */
export function templateOptions(t: Translate, names: string[]) {
  return [{ value: '', label: t('Select a template...') }, ...names.map((n) => ({ value: n, label: n }))];
}

const dutyKey = (duty: Duty) => `duty:${duty}`;

/** Pure: the duties a form has switched on, in the catalog's order. */
export function dutiesFrom(values: FormValues): Duty[] {
  return DUTIES.filter((duty) => bool(values, dutyKey(duty)));
}

/** Pure: the values an employee form opens with; a new employee does General work until the person says otherwise. */
export function employeeValues(employee: Employee | null): FormValues {
  const duties = employee?.duties ?? ['General'];
  return {
    name: employee?.name ?? '',
    title: employee?.title ?? '',
    description: employee?.description ?? '',
    promptTemplateName: employee?.promptTemplateName ?? '',
    parentEmployeeId: employee?.parentEmployeeId ?? '',
    defaultCaptainId: employee?.defaultCaptainId ?? '',
    reason: '',
    ...Object.fromEntries(DUTIES.map((duty) => [dutyKey(duty), duties.includes(duty)])),
  };
}

/** Pure: the employees that can be this one's manager: active or frozen, in the same tenant, and neither itself nor below it. */
export function managerChoices(employees: readonly Employee[], employee: Employee | null): Employee[] {
  const below = new Set<string>(employee ? [employee.id] : []);
  for (let grew = true; grew;) {
    grew = false;
    for (const other of employees) {
      if (below.has(other.id) || !other.parentEmployeeId || !below.has(other.parentEmployeeId)) continue;
      below.add(other.id);
      grew = true;
    }
  }
  return employees.filter((other) => other.status !== 'Retired' && (!employee || other.tenantId === employee.tenantId) && !below.has(other.id)).sort((a, b) => a.name.localeCompare(b.name));
}

/** The fields about the employee itself: what it is called, whom it reports to, and what it does. */
export function employeeFields(t: Translate, templateNames: string[], managers: readonly Employee[], employee: Employee | null): FormField[] {
  const current = employee?.parentEmployeeId;
  const options = managers.map((m) => ({ value: m.id, label: m.name }));
  if (current && !managers.some((m) => m.id === current)) options.unshift({ value: current, label: current });
  return [
    { kind: 'text', key: 'name', label: t('Name'), required: true, disabled: employee !== null },
    { kind: 'text', key: 'title', label: t('Job title') },
    { kind: 'multiline', key: 'description', label: t('Description'), placeholder: t('Optional description of this employee...') },
    { kind: 'select', key: 'parentEmployeeId', label: t('Manager'), options: [{ value: '', label: t('None (answers to a person)') }, ...options] },
    { kind: 'select', key: 'promptTemplateName', label: t('Prompt Template Name'), required: true, placeholder: t('Select a template...'), options: templateOptions(t, templateNames) },
    { kind: 'note', key: 'duties', label: `${t('Duties')}: ${t(DUTY_EXPLANATION)}` },
    ...DUTIES.map((duty): FormField => ({ kind: 'switch', key: dutyKey(duty), label: dutyName(duty, t), hint: t(DUTY_DESCRIPTIONS[duty]) })),
  ];
}

/** Pure: what an employee form still lacks, or null. */
export function employeeFormError(t: Translate, values: FormValues): string | null {
  if (!str(values, 'promptTemplateName')) return t('{{field}} is required.', { field: t('Prompt Template Name') });
  return dutiesFrom(values).length === 0 ? t('Choose at least one duty.') : null;
}

/** Pure: the fields a form sends for a new employee (blanks left out) or a changed one (`existing`). */
export function employeePayload(values: FormValues, existing: Employee | null): Omit<EmployeeUpdateRequest, 'name'> {
  const reason = str(values, 'reason').trim();
  const parentEmployeeId = strOrNull(values, 'parentEmployeeId');
  const defaultCaptainId = strOrNull(values, 'defaultCaptainId');
  const payload: Omit<EmployeeUpdateRequest, 'name'> = {
    // An empty text clears the field; null would leave it as it is.
    title: str(values, 'title').trim(),
    description: str(values, 'description'),
    promptTemplateName: str(values, 'promptTemplateName'),
    duties: dutiesFrom(values),
  };
  if (reason) payload.reason = reason;
  // The manager and the captain are looked up on a change, so one that is gone or hidden must not block another edit.
  if (parentEmployeeId !== (existing?.parentEmployeeId ?? null)) payload.parentEmployeeId = parentEmployeeId;
  if (defaultCaptainId !== (existing?.defaultCaptainId ?? null)) payload.defaultCaptainId = defaultCaptainId;
  return payload;
}

/** Pure: a copy of an employee under a free name, at the same place in the tree. */
export function employeeCopy(employee: Employee): EmployeeCreateRequest {
  return {
    name: duplicateDisplayName(employee.name),
    title: employee.title,
    description: employee.description,
    promptTemplateName: employee.promptTemplateName,
    parentEmployeeId: employee.parentEmployeeId,
    duties: [...employee.duties],
    defaultCaptainId: employee.defaultCaptainId,
    captainPriorities: (employee.captainPriorities ?? []).map((entry) => ({ ...entry })),
    ladder: (employee.ladder ?? []).map((entry) => ({ ...entry })),
    selectionStrategy: employee.selectionStrategy,
    priorityAvailability: employee.priorityAvailability,
    priorityExhaustion: employee.priorityExhaustion,
    firstResponseTimeoutMs: employee.firstResponseTimeoutMs,
    stageBudgetMinutes: employee.stageBudgetMinutes,
    overrunAction: employee.overrunAction,
  };
}
