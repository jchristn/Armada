import { enumerateEmployees } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, EmployeeCreateRequest, EmployeeRevisionDefinition, EmployeeStatus, EmployeeUpdateRequest, OrganizationTreeNode, ScopeEnum } from 'armada-ai-client/types/models';
import { STRATEGY_TEXT } from './captainTarget';
import { dutyName } from './duties';
import { employeeRoutingForm, prioritySummary, validateEmployeePriorities, type EmployeeRoutingForm, type PrioritySummaryNames } from './employeePriorities';
import { emptyStageTimeForm, STAGE_OVERRUN_ACTION_TEXT, stageTimeFormError, stageTimeFormFrom, stageTimePayload, type StageTimeForm } from './stageTime';

/**
 * Employees as the clients use them: the list a picker needs, the edit form, the tree as rows, and what changed between
 * two revisions. No React and no DOM, so the mobile app shares it.
 */

/** Every employee that can be given work. Retired ones take none, so pickers never offer them. */
export async function listWorkingEmployees(): Promise<Employee[]> {
  const result = await listAll(enumerateEmployees, { excludeRetired: true });
  return result.objects ?? [];
}

/** The names of the employees, sorted, without repeats. */
export function employeeNames(employees: readonly Pick<Employee, 'name'>[]): string[] {
  return [...new Set(employees.map((e) => e.name))].sort((a, b) => a.localeCompare(b));
}

/** English tooltip for the CLI tool permissions of an employee. */
export const EMPLOYEE_CLI_POLICY_TOOLTIP = 'How this employee handles shell commands, file edits, and fetches that need permission. Inherit uses the policy of its captain, then the server default.';

/** Address of an employee's page. */
export function employeeHref(id: string): string {
  return `/employees/${encodeURIComponent(id)}`;
}

/** The form that creates and edits an employee. */
export interface EmployeeForm {
  name: string;
  title: string;
  description: string;
  managerId: string;
  duties: Employee['duties'];
  promptTemplateName: string;
  defaultCaptainId: string | null;
  scope: ScopeEnum;
  shared: boolean;
  routing: EmployeeRoutingForm;
  stageTime: StageTimeForm;
  /** Why the definition changes; kept on the revision. */
  reason: string;
}

/** An empty form, or the form of a stored employee. */
export function employeeForm(employee: Employee | null, scope: ScopeEnum): EmployeeForm {
  return {
    name: employee?.name ?? '',
    title: employee?.title ?? '',
    description: employee?.description ?? '',
    managerId: employee?.parentEmployeeId ?? '',
    duties: [...(employee?.duties ?? ['Build'])],
    promptTemplateName: employee?.promptTemplateName ?? '',
    defaultCaptainId: employee?.defaultCaptainId ?? null,
    scope: employee?.scope ?? scope,
    shared: employee?.shared ?? false,
    routing: employeeRoutingForm(employee ?? undefined),
    stageTime: employee ? stageTimeFormFrom(employee) : emptyStageTimeForm(),
    reason: '',
  };
}

/** Why the form cannot be saved (English, translate with t()), or null when it can. */
export function employeeFormError(form: EmployeeForm): string | null {
  if (!form.name.trim()) return 'Enter a name for the employee.';
  if (form.duties.length === 0) return 'Choose at least one duty.';
  if (form.shared && form.scope !== 'TenantWide') return 'A shared employee must be tenant-wide.';
  return validateEmployeePriorities(form.routing.captainPriorities)
    ?? validateEmployeePriorities(form.routing.ladder)
    ?? stageTimeFormError(form.stageTime);
}

function commonFields(form: EmployeeForm) {
  return {
    promptTemplateName: form.promptTemplateName,
    duties: form.duties,
    defaultCaptainId: form.defaultCaptainId,
    ...form.routing,
    ...stageTimePayload(form.stageTime),
    ...(form.reason.trim() ? { reason: form.reason.trim() } : {}),
  };
}

/** The body that creates the employee. */
export function employeeCreateBody(form: EmployeeForm): EmployeeCreateRequest {
  return {
    name: form.name.trim(),
    title: form.title.trim() || null,
    description: form.description.trim() || null,
    parentEmployeeId: form.managerId || null,
    scope: form.scope,
    shared: form.shared,
    ...commonFields(form),
  };
}

/**
 * The body that changes the employee. The name, the place in the tree and who may see it are sent only when they
 * changed, so that saving a new description never asks for a permission the person does not need.
 */
export function employeeUpdateBody(form: EmployeeForm, stored: Employee): EmployeeUpdateRequest {
  const body: EmployeeUpdateRequest = { title: form.title.trim(), description: form.description.trim(), ...commonFields(form) };
  if (form.name.trim() !== stored.name) body.name = form.name.trim();
  if ((form.managerId || null) !== (stored.parentEmployeeId ?? null)) body.parentEmployeeId = form.managerId || null;
  if (form.scope !== stored.scope) body.scope = form.scope;
  if (form.shared !== stored.shared) body.shared = form.shared;
  return body;
}

/** One employee of the tree as a row, with its depth below the root of its tree. */
export interface OrganizationRow {
  node: OrganizationTreeNode;
  depth: number;
  parentId: string | null;
  /** 1-based place among its siblings, and how many there are. */
  position: number;
  siblings: number;
  expanded: boolean;
}

/** The rows a person sees: every employee whose managers are all expanded, managers first. */
export function organizationRows(trees: readonly OrganizationTreeNode[], collapsed: ReadonlySet<string>): OrganizationRow[] {
  const rows: OrganizationRow[] = [];
  function visit(nodes: readonly OrganizationTreeNode[], depth: number, parentId: string | null): void {
    nodes.forEach((node, index) => {
      const expanded = node.reports.length > 0 && !collapsed.has(node.employee.id);
      rows.push({ node, depth, parentId, position: index + 1, siblings: nodes.length, expanded });
      if (expanded) visit(node.reports, depth + 1, node.employee.id);
    });
  }
  visit(trees, 0, null);
  return rows;
}

/** Ids of every employee that has reports, which is what "collapse all" closes. */
export function managerIds(trees: readonly OrganizationTreeNode[]): string[] {
  return trees.flatMap((node) => (node.reports.length > 0 ? [node.employee.id, ...managerIds(node.reports)] : []));
}

/** How many people stand below the employee. */
export function teamSize(node: OrganizationTreeNode): number {
  return node.reports.reduce((total, report) => total + 1 + teamSize(report), 0);
}

/** Ids of the employee and everyone below it: none of them can become its manager. */
export function ownTeamIds(employeeId: string, employees: readonly Pick<Employee, 'id' | 'parentEmployeeId'>[]): Set<string> {
  const team = new Set([employeeId]);
  let added = true;
  while (added) {
    added = false;
    for (const employee of employees) {
      if (employee.parentEmployeeId && team.has(employee.parentEmployeeId) && !team.has(employee.id)) {
        team.add(employee.id);
        added = true;
      }
    }
  }
  return team;
}

/** What each employee status means (English, translate with t()). */
export const EMPLOYEE_STATUS_TEXT: Record<EmployeeStatus, string> = {
  Active: 'Takes new work.',
  Frozen: 'Takes no new work until a person unfreezes it.',
  Retired: 'Takes no new work. Its record and its history stay.',
};

/** An employee in a list to choose from: its name, with the job title when that says more than the name. */
export function employeeLabel(employee: Pick<Employee, 'name'> & { title?: string | null }): string {
  return jobTitle(employee) ? `${employee.name} (${employee.title})` : employee.name;
}

/** The job title to show beside the name, or null when there is none or it only repeats the name. */
export function jobTitle(employee: Pick<Employee, 'name'> & { title?: string | null }): string | null {
  return employee.title && employee.title.trim().toLowerCase() !== employee.name.trim().toLowerCase() ? employee.title : null;
}

/** One field that differs between two definitions, as text. */
export interface DefinitionChange {
  /** English field name. */
  field: string;
  before: string;
  after: string;
  /** Long text that reads better below its label than beside it. */
  long: boolean;
}

type Translate = (text: string, params?: Record<string, string | number | null | undefined>) => string;

/** Every field of a definition as a label and its text. */
export function definitionFields(definition: EmployeeRevisionDefinition, t: Translate, names: PrioritySummaryNames = {}): { field: string; text: string; long: boolean }[] {
  const none = t('None');
  const inherit = t('Inherit');
  return [
    { field: 'Description', text: definition.description || none, long: false },
    { field: 'Duties', text: (definition.duties ?? []).map((duty) => dutyName(duty, t)).join(', ') || none, long: false },
    { field: 'Prompt Template Name', text: definition.promptTemplateName || none, long: false },
    { field: 'Default Captain', text: definition.defaultCaptainId ? names.captainName?.(definition.defaultCaptainId) ?? definition.defaultCaptainId : none, long: false },
    { field: 'Captain priorities', text: (definition.captainPriorities ?? []).map((p) => prioritySummary(p, names)).join(' \u2192 ') || none, long: false },
    { field: 'Tier-up ladder', text: (definition.ladder ?? []).map((p) => prioritySummary(p, names)).join(' \u2192 ') || none, long: false },
    { field: 'Selection strategy', text: definition.selectionStrategy ? t(STRATEGY_TEXT[definition.selectionStrategy]) : t('Server setting'), long: false },
    { field: 'When a priority is unavailable', text: t(definition.priorityAvailability === 'WaitForFirstPriority' ? 'Wait for the first priority' : 'Try lower priorities'), long: false },
    { field: 'When all priorities are unavailable', text: t(definition.priorityExhaustion === 'UseEligibleCaptain' ? 'Use any eligible captain' : 'Wait'), long: false },
    { field: 'First-response timeout (seconds)', text: definition.firstResponseTimeoutMs != null ? String(Math.round(definition.firstResponseTimeoutMs / 1000)) : inherit, long: false },
    { field: 'Stage budget (minutes)', text: definition.stageBudgetMinutes != null ? String(definition.stageBudgetMinutes) : inherit, long: false },
    { field: 'On overrun', text: definition.overrunAction ? t(STAGE_OVERRUN_ACTION_TEXT[definition.overrunAction]) : inherit, long: false },
    { field: 'Prompt text', text: definition.promptTemplateContent || none, long: true },
  ];
}

/** The fields that differ, in the order a definition lists them. */
export function definitionChanges(before: EmployeeRevisionDefinition, after: EmployeeRevisionDefinition, t: Translate, names: PrioritySummaryNames = {}): DefinitionChange[] {
  const earlier = definitionFields(before, t, names);
  return definitionFields(after, t, names).flatMap((field, index) => (earlier[index].text === field.text
    ? []
    : [{ field: field.field, before: earlier[index].text, after: field.text, long: field.long }]));
}
