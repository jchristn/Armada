/*
 * Employees as a record kind (resources/resourceSpec.ts): their list, page, create and edit forms, and the actions
 * beyond them: duties, revisions and rollback, everyone below an employee, the previews of who would run its work and
 * of its prompt, retiring, and the organization changes of orgChanges.ts (talk, hire under it, move, retune, trials). An employee is retired and never deleted, so the kind offers no Delete.
 */

import * as vscode from 'vscode';
import * as api from 'armada-ai-client';
import { fetchAllPages, listAll } from 'armada-ai-client/paging';
import type { Duty, Employee, EmployeeRevision, EmployeeUpdateRequest, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { definitionChanges, definitionFields } from '@dashboard/lib/employees';
import { t, tf } from '../../i18n';
import { STRATEGY_TEXT } from '../ops/captainTargets';
import { pickCliPolicy } from '../resources/cliPolicyPicker';
import { CreateField, ResourceRecord, ResourceSpec, rowsOf } from '../resources/resourceSpec';
import { changedBy, changesMarkdown, Names, readPeople, retireConfirmation, showMarkdown, stateWords } from './organizationSay';
import { CHANGE_TEXT, DUTY_TEXT, dutyLine, dutyName, EMPLOYEE_TEXT, RESTORE_TEXT, SAY_TEXT, SEND_TEXT, TREE_TEXT } from './organizationText';
import { showTrackRecord } from './trackRecord';

/** What PUT /api/v1/employees/{id} takes; the rest of the record is the server's. */
const EDITABLE = [
  'name', 'title', 'description', 'parentEmployeeId', 'shared', 'duties', 'promptTemplateName', 'defaultCaptainId', 'captainPriorities', 'ladder',
  'selectionStrategy', 'priorityAvailability', 'priorityExhaustion', 'firstResponseTimeoutMs', 'stageBudgetMinutes', 'overrunAction',
];

/** Fields with a fixed set of values, and whether empty means the server's default. */
const CHOICES: Record<string, { values: string[]; inherits: boolean }> = {
  selectionStrategy: { values: Object.keys(STRATEGY_TEXT), inherits: true },
  priorityAvailability: { values: ['FallThrough', 'WaitForFirstPriority'], inherits: false },
  priorityExhaustion: { values: ['Wait', 'UseEligibleCaptain'], inherits: false },
  overrunAction: { values: ['RerouteThenTierUp', 'WarnOnly', 'Fail'], inherits: true },
};

const text = (record: ResourceRecord, key: string): string => (typeof record[key] === 'string' ? (record[key] as string) : '');
const id = (record: ResourceRecord): string => String(record.id ?? '');
const words = (value: string): string => value.replace(/([a-z])([A-Z])/g, '$1 $2');

/** Every employee the caller may see, page by page. */
export async function listEmployees(excludeRetired = false): Promise<Employee[]> {
  const all = await fetchAllPages((page) => api.enumerateEmployees({ ...page, excludeRetired }), { maxResults: 500 });
  return all.objects.sort((a, b) => a.name.localeCompare(b.name));
}

/** The one-line description of an employee in lists and pickers: its title, its duties, and its state unless active. */
export function employeeDescription(employee: Pick<Employee, 'title' | 'duties' | 'status'> & { isBuiltIn?: boolean }): string {
  const state = employee.status === 'Frozen' ? t(TREE_TEXT.frozen) : employee.status === 'Retired' ? t(TREE_TEXT.retired) : '';
  return [employee.title ?? '', (employee.duties ?? []).map(dutyName).join(', '), employee.isBuiltIn ? t(EMPLOYEE_TEXT.builtIn) : '', state].filter(Boolean).join(' \u00b7 ');
}

/** The update body for an edited record: the fields an update takes, with emptied limits and choices cleared. */
export function employeeUpdateBody(data: ResourceRecord): EmployeeUpdateRequest {
  const body: ResourceRecord = {};
  for (const key of EDITABLE) if (data[key] !== undefined) body[key] = data[key];
  for (const key of ['selectionStrategy', 'overrunAction', 'parentEmployeeId', 'defaultCaptainId']) if (body[key] === '') body[key] = null;
  for (const key of ['firstResponseTimeoutMs', 'stageBudgetMinutes']) {
    if (body[key] === undefined) continue;
    const value = Number(body[key]);
    if (!Number.isFinite(value)) throw new Error(tf('{{field}} must be a number.', { field: words(key).replace(/^./, (c) => c.toUpperCase()) }));
    body[key] = value > 0 ? value : null;
  }
  const reason = text(data, 'reason').trim();
  if (reason) body.reason = reason;
  return body as EmployeeUpdateRequest;
}

/** An outline of a tree, one employee a line, indented under its manager. */
export function outline(node: OrganizationTreeNode, depth = 0): string {
  const line = `${'  '.repeat(depth)}${node.employee.name} (${node.employee.duties.map(dutyName).join(', ')})`;
  return [line, ...node.reports.map((report) => outline(report, depth + 1))].join('\n');
}

function dutyOptions(): Array<{ value: string; label: string }> {
  return (Object.keys(DUTY_TEXT) as Duty[]).map((duty) => ({ value: duty, label: dutyLine(duty) }));
}

function managerOptions(employees: Employee[], except?: string): Array<{ value: string; label: string }> {
  return [{ value: '', label: t(EMPLOYEE_TEXT.noManager) }, ...employees.filter((e) => e.id !== except).map((e) => ({ value: e.id, label: e.name }))];
}

async function readRevisions(record: ResourceRecord): Promise<EmployeeRevision[]> {
  return (await fetchAllPages((paging) => api.enumerateEmployeeRevisions(id(record), paging))).objects ?? [];
}

/** The people and employees that may have changed a definition, by id. */
async function readNames(): Promise<Map<string, string>> {
  const [names, employees] = await Promise.all([readPeople(), listEmployees().catch((): Employee[] => [])]);
  for (const employee of employees) names.set(employee.id, employee.name);
  return names;
}

async function pickRevision(record: ResourceRecord, revisions: EmployeeRevision[], names: Names): Promise<EmployeeRevision | undefined> {
  if (!revisions.length) {
    void vscode.window.showInformationMessage(tf(EMPLOYEE_TEXT.noRevisions, { name: text(record, 'name') }));
    return undefined;
  }
  const picked = await vscode.window.showQuickPick(revisions.map((revision) => ({
    label: tf(EMPLOYEE_TEXT.revisionNumber, { number: revision.number }),
    description: [stateWords(revision.state), changedBy(revision, names), new Date(revision.createdUtc).toLocaleString()].join(' \u00b7 '),
    detail: revision.reason ?? undefined,
    revision,
  })), { title: `${t(EMPLOYEE_TEXT.revisions)}: ${text(record, 'name')}`, matchOnDetail: true, matchOnDescription: true });
  return picked?.revision;
}

/** A revision as a document: who changed the employee and why, then what differs from the revision before it. */
export function revisionMarkdown(name: string, revision: EmployeeRevision, previous: EmployeeRevision | undefined, names: Names): string {
  const changes = previous
    ? definitionChanges(previous.definition, revision.definition, t)
    : definitionFields(revision.definition, t).map((field) => ({ field: field.field, before: '', after: field.text }));
  return [
    `# ${name}: ${tf(EMPLOYEE_TEXT.revisionNumber, { number: revision.number })}`,
    [
      `- **${t(SAY_TEXT.changedBy)}**: ${changedBy(revision, names)}`,
      revision.reason ? `- **${t(SAY_TEXT.reason)}**: ${revision.reason}` : '',
      `- **${t(SAY_TEXT.state)}**: ${stateWords(revision.state)}`,
      `- **${t(SAY_TEXT.created)}**: ${new Date(revision.createdUtc).toLocaleString()}`,
    ].filter(Boolean).join('\n'),
    changes.length ? `### ${t(SAY_TEXT.whatChanged)}\n\n${changesMarkdown(changes.map((change) => ({ field: change.field, class: null, before: change.before, after: change.after })))}` : '',
  ].filter(Boolean).join('\n\n') + '\n';
}

async function showRevision(record: ResourceRecord): Promise<undefined> {
  const [revisions, names] = await Promise.all([readRevisions(record), readNames()]);
  const revision = await pickRevision(record, revisions, names);
  if (!revision) return undefined;
  const previous = revisions.filter((r) => r.number < revision.number).sort((a, b) => b.number - a.number)[0];
  await showMarkdown(revisionMarkdown(text(record, 'name'), revision, previous, names));
  return undefined;
}

async function rollBack(record: ResourceRecord): Promise<unknown> {
  const [revisions, names] = await Promise.all([readRevisions(record), readNames()]);
  const revision = await pickRevision(record, revisions.filter((r) => r.id !== record.currentRevisionId), names);
  if (!revision) return undefined;
  const name = text(record, 'name');
  const reason = await vscode.window.showInputBox({ title: `${name}: ${tf(EMPLOYEE_TEXT.revisionNumber, { number: revision.number })}`, prompt: t(EMPLOYEE_TEXT.reasonHint), ignoreFocusOut: true });
  if (reason === undefined) return undefined;
  const result = await api.rollbackEmployee(id(record), revision.number, reason.trim() ? { reason: reason.trim() } : {});
  void vscode.window.showInformationMessage(tf(EMPLOYEE_TEXT.rolledBack, { name, number: revision.number }));
  return result;
}

/** Retires an employee after showing what stops with it (the same preview the Org Chart shows), asking who takes over its direct reports. */
async function retire(record: ResourceRecord): Promise<unknown> {
  const name = text(record, 'name');
  let preview = await api.previewRetire(id(record));
  let successorId: string | undefined;
  if (preview.directReports.length) {
    const others = (await listEmployees(true)).filter((e) => e.id !== id(record));
    const picked = await vscode.window.showQuickPick([
      { label: t(record.parentEmployeeId ? EMPLOYEE_TEXT.successorManager : EMPLOYEE_TEXT.successorNone), description: '', id: '' },
      ...others.map((e) => ({ label: e.name, description: employeeDescription(e), id: e.id })),
    ], { title: tf(EMPLOYEE_TEXT.successor, { name }), matchOnDescription: true });
    if (!picked) return undefined;
    successorId = picked.id || undefined;
    if (successorId) preview = await api.previewRetire(id(record), { successorId });
  }
  if (preview.refusals.length) {
    void vscode.window.showWarningMessage(tf(CHANGE_TEXT.refused, { reasons: preview.refusals.map((r) => r.message).join(' ') }));
    return undefined;
  }
  const reason = await vscode.window.showInputBox({ title: tf(SAY_TEXT.retireQuestion, { name }), prompt: t(EMPLOYEE_TEXT.retireReason), ignoreFocusOut: true });
  if (reason === undefined) return undefined;
  const confirm = retireConfirmation(preview);
  const button = t(EMPLOYEE_TEXT.retireButton);
  if ((await vscode.window.showWarningMessage(confirm.message, { modal: true, detail: confirm.detail }, button)) !== button) return undefined;
  const result = await api.retireEmployeeWithReason(id(record), { successorId: successorId ?? null, reason: reason.trim() || null });
  void vscode.window.showInformationMessage(tf(EMPLOYEE_TEXT.retiredNotice, { name }));
  return result;
}

/** Brings a retired employee back after saying what returns and what does not, under the manager it had or another one. */
async function restore(record: ResourceRecord): Promise<unknown> {
  const name = text(record, 'name');
  if (record.status !== 'Retired') {
    void vscode.window.showInformationMessage(`Armada: ${tf(RESTORE_TEXT.notRetired, { name })}`);
    return undefined;
  }
  const button = t(RESTORE_TEXT.button);
  const other = t(RESTORE_TEXT.otherManager);
  const choice = await vscode.window.showWarningMessage(tf(RESTORE_TEXT.question, { name }), { modal: true, detail: t(RESTORE_TEXT.effect) }, button, other);
  let managerId: string | undefined;
  if (choice === other) {
    const picked = await vscode.window.showQuickPick([
      { label: t(RESTORE_TEXT.oldManager), description: '', id: '' },
      ...(await listEmployees(true)).map((e) => ({ label: e.name, description: employeeDescription(e), id: e.id })),
    ], { title: tf(RESTORE_TEXT.managerTitle, { name }), matchOnDescription: true });
    if (!picked) return undefined;
    managerId = picked.id || undefined;
  } else if (choice !== button) return undefined;
  const result = await api.restoreEmployee(id(record), managerId ? { managerId } : {});
  void vscode.window.showInformationMessage(`Armada: ${tf(RESTORE_TEXT.done, { name })}`);
  return result;
}

async function previewPrompt(record: ResourceRecord): Promise<unknown> {
  const profiles = rowsOf(await listAll(api.listProjectProfiles));
  const picked = await vscode.window.showQuickPick(profiles.map((p) => ({ label: text(p, 'name'), description: text(p, 'scope'), id: id(p) })), { title: t(EMPLOYEE_TEXT.projectProfile) });
  return picked ? api.previewEmployeePrompt(picked.id, id(record)) : undefined;
}

/** The employee kind. */
export function employeeSpec(): ResourceSpec {
  const active = (record: ResourceRecord): boolean => record.status !== 'Retired';
  return {
    key: 'employee', label: 'Employee', plural: 'Employees', icon: 'account', view: 'organization',
    list: async () => rowsOf(await listEmployees()),
    get: async (i) => ({ ...(await api.getEmployee(i)) }),
    create: (data) => api.createEmployee({ ...data, name: text(data, 'name') } as Parameters<typeof api.createEmployee>[0]),
    update: (i, data) => api.updateEmployee(i, employeeUpdateBody(data)),
    editable: EDITABLE,
    describe: (record) => employeeDescription(record as unknown as Employee),
    present: (record) => ({ ...record, duties: ((record.duties as string[] | undefined) ?? []).map(dutyLine).join('; ') }),
    createFields: [
      { key: 'name', label: 'Name', type: 'text', required: true },
      { key: 'title', label: 'Title', type: 'text' },
      { key: 'description', label: 'Description', type: 'textarea' },
      { key: 'duties', label: EMPLOYEE_TEXT.duty, type: 'select', kind: 'lines', value: 'General', options: dutyOptions(), hint: EMPLOYEE_TEXT.dutyHint },
      { key: 'parentEmployeeId', label: EMPLOYEE_TEXT.manager, type: 'select', value: '', options: managerOptions([]), hint: EMPLOYEE_TEXT.managerHint },
      { key: 'promptTemplateName', label: EMPLOYEE_TEXT.template, type: 'text', hint: EMPLOYEE_TEXT.templateHint },
    ],
    prepareCreateFields: async (fields: CreateField[]) => {
      const employees = await listEmployees(true);
      // Built again here: the display language may have loaded after the spec was made.
      return fields.map((field) => {
        if (field.key === 'parentEmployeeId') return { ...field, options: managerOptions(employees) };
        return field.key === 'duties' ? { ...field, options: dutyOptions() } : field;
      });
    },
    prepareEditFields: async (fields, record) => {
      const employees = await listEmployees(true);
      const prepared = fields.map((field) => {
        if (field.key === 'parentEmployeeId') return { ...field, label: EMPLOYEE_TEXT.manager, type: 'select' as const, options: managerOptions(employees, id(record)), hint: EMPLOYEE_TEXT.managerHint };
        if (field.key === 'duties') return { ...field, hint: EMPLOYEE_TEXT.dutiesHint };
        const choice = CHOICES[field.key];
        if (!choice) return field;
        return { ...field, type: 'select' as const, options: [...(choice.inherits ? [{ value: '', label: t(EMPLOYEE_TEXT.inherit) }] : []), ...choice.values.map((value) => ({ value, label: t(STRATEGY_TEXT[value] ?? words(value)) }))] };
      });
      return [...prepared, { key: 'reason', label: EMPLOYEE_TEXT.reason, type: 'text' as const, fieldKind: 'string' as const, value: '', hint: EMPLOYEE_TEXT.reasonHint }];
    },
    actions: [
      { label: EMPLOYEE_TEXT.showDuties, showResult: TREE_TEXT.duties, run: async (r) => (await api.getEmployeeDuties(id(r))).duties },
      { label: EMPLOYEE_TEXT.showTrackRecord, run: async (r) => showTrackRecord(id(r)) },
      {
        label: EMPLOYEE_TEXT.showRevisions, showResult: EMPLOYEE_TEXT.revisions,
        run: async (r) => {
          const [page, names] = await Promise.all([api.enumerateEmployeeRevisions(id(r), { maxResults: 100 }), readNames()]);
          return (page.objects ?? []).map((revision) => ({ number: revision.number, state: stateWords(revision.state), changedBy: changedBy(revision, names), reason: revision.reason, created: revision.createdUtc, id: revision.id }));
        },
      },
      { label: EMPLOYEE_TEXT.showRevision, run: showRevision },
      { label: EMPLOYEE_TEXT.rollBack, when: active, run: rollBack },
      {
        label: EMPLOYEE_TEXT.cliPolicy, when: active,
        run: async (r) => {
          const policy = await pickCliPolicy(text(r, 'name'), t(EMPLOYEE_TEXT.cliPolicyInherit));
          return policy ? api.setEmployeeCliPermissionPolicy(id(r), policy.value) : undefined;
        },
      },
      { label: EMPLOYEE_TEXT.showBelow, showResult: 'Organization', run: async (r) => ({ outline: outline(await api.getOrganizationSubtree(id(r))) }) },
      { label: EMPLOYEE_TEXT.previewPriorities, when: active, showResult: EMPLOYEE_TEXT.captainPriorities, run: (r) => api.previewEmployeePriorities({ employee: id(r) }) },
      { label: EMPLOYEE_TEXT.previewPrompt, showResult: EMPLOYEE_TEXT.prompt, run: previewPrompt },
      { label: EMPLOYEE_TEXT.retire, when: (r) => active(r) && r.isBuiltIn !== true, run: retire },
      { label: RESTORE_TEXT.action, when: (r) => !active(r), run: restore },
      // The organization changes (orgChanges.ts), also offered here for the employee's page and Employee Actions.
      { label: CHANGE_TEXT.talkAction, when: active, run: async (r) => vscode.commands.executeCommand('armada.employee.talk', id(r)) },
      { label: SEND_TEXT.action, when: active, run: async (r) => vscode.commands.executeCommand('armada.employee.send', id(r)) },
      { label: EMPLOYEE_TEXT.wakesNext, when: active, run: async (r) => vscode.commands.executeCommand('armada.wake.next', id(r)) },
      { label: EMPLOYEE_TEXT.wakeOnce, when: active, run: async (r) => vscode.commands.executeCommand('armada.wake.schedule', id(r)) },
      { label: CHANGE_TEXT.hireAction, when: active, run: async (r) => vscode.commands.executeCommand('armada.employee.hire', id(r)) },
      { label: CHANGE_TEXT.moveAction, when: active, run: async (r) => vscode.commands.executeCommand('armada.employee.move', id(r)) },
      { label: CHANGE_TEXT.retuneAction, when: (r) => active(r) && r.isBuiltIn !== true, run: async (r) => vscode.commands.executeCommand('armada.employee.retune', id(r)) },
      { label: CHANGE_TEXT.trialsAction, run: async (r) => vscode.commands.executeCommand('armada.employee.trials', id(r)) },
    ],
    route: (record) => `/employees/${encodeURIComponent(id(record))}`,
  };
}

/** The index of an action in the spec's list, which is how the resource commands name one. */
export function employeeActionIndex(label: string): number {
  return (employeeSpec().actions ?? []).findIndex((action) => action.label === label);
}
