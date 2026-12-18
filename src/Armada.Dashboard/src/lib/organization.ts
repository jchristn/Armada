import type {
  AuthorityItem, Duty, Employee, HireRequest, OrganizationAdvice, OrganizationAdviceKind, OrganizationTreeNode, RetuneRequest,
} from 'armada-ai-client/types/models';
import { dutyName } from './duties';
import { ownTeamIds } from './employees';

/**
 * The organization as the Org Chart, the employee page and Needs You use it: advice by employee, where somebody came
 * from, where an employee may move, and the hire and retune requests that a proposal carries. No React and no DOM, so
 * the mobile app and VS Code share it.
 */

type Translate = (text: string, params?: Record<string, string | number | null | undefined>) => string;

/** What each kind of advice says, in a few words (English, translate with t()). */
export const ADVICE_KIND_TEXT: Record<OrganizationAdviceKind, string> = {
  Idle: 'No work in thirty days',
  AtSpanLimit: 'At its limit of direct reports',
  DuplicateDefinition: 'Same definition as another employee',
  NoCaptain: 'No captain can serve it',
  CardLint: 'Its Agent Card needs work',
};

/** The advice about each employee, in the order the server gave it. */
export function adviceByEmployee(advice: readonly OrganizationAdvice[]): Map<string, OrganizationAdvice[]> {
  const byEmployee = new Map<string, OrganizationAdvice[]>();
  for (const entry of advice) byEmployee.set(entry.employeeId, [...(byEmployee.get(entry.employeeId) ?? []), entry]);
  return byEmployee;
}

/** What is known about where an employee came from, with names already looked up. */
export interface ProvenanceFacts {
  /** The day it was created, already formatted. */
  date: string;
  /** The employee that hired it, when an employee did. */
  hiredBy?: string | null;
  /** The person who created it, when a person did. */
  createdBy?: string | null;
  /** The person whose message started the hire. */
  directedBy?: string | null;
}

/** One sentence: "Hired by VP of Product on 12 March, directed by Joel". */
export function provenanceText(t: Translate, facts: ProvenanceFacts): string {
  if (facts.hiredBy && facts.directedBy) return t('Hired by {{hirer}} on {{date}}, directed by {{person}}', { hirer: facts.hiredBy, date: facts.date, person: facts.directedBy });
  if (facts.hiredBy) return t('Hired by {{hirer}} on {{date}}', { hirer: facts.hiredBy, date: facts.date });
  if (facts.createdBy) return t('Created by {{person}} on {{date}}', { person: facts.createdBy, date: facts.date });
  return t('Created on {{date}}', { date: facts.date });
}

/** Every employee of the trees, managers first. */
export function treeEmployees(trees: readonly OrganizationTreeNode[]): Employee[] {
  return trees.flatMap((node) => [node.employee, ...treeEmployees(node.reports)]);
}

/** The managers an employee may move under: anyone working who is not the employee or below it, by name. */
export function moveTargets(employee: Pick<Employee, 'id' | 'parentEmployeeId'>, employees: readonly Employee[]): Employee[] {
  const team = ownTeamIds(employee.id, employees);
  return employees
    .filter((candidate) => !team.has(candidate.id) && candidate.status !== 'Retired' && candidate.id !== employee.parentEmployeeId)
    .sort((a, b) => a.name.localeCompare(b.name));
}

/** Whether dropping one employee on another is a move that could be asked for: not onto itself, its own team or its manager. */
export function canDropOn(dragged: Pick<Employee, 'id' | 'parentEmployeeId'>, target: Employee, employees: readonly Employee[]): boolean {
  return target.status !== 'Retired' && target.id !== dragged.parentEmployeeId && !ownTeamIds(dragged.id, employees).has(target.id);
}

/** The data type a dragged org chart node carries. */
export const ORG_DRAG_TYPE = 'application/x-armada-employee';

/** The tool behind a hire request and behind a retune request, as a proposal names it. */
export const HIRE_TOOL = 'hire_employee';
export const RETUNE_TOOL = 'retune_employee';

/** A retune request as its proposal stores it: the tool's arguments, with the employee it changes. */
export interface RetuneProposalArguments extends RetuneRequest {
  employeeId?: string | null;
}

function camel(key: string): string {
  return key ? key.charAt(0).toLowerCase() + key.slice(1) : key;
}

/** The arguments of a proposal as an object with camel-case keys, or null when they are not a JSON object. */
export function readToolArguments<T>(text: string | null | undefined): T | null {
  if (!text) return null;
  try {
    const value: unknown = JSON.parse(text);
    if (!value || typeof value !== 'object' || Array.isArray(value)) return null;
    return Object.fromEntries(Object.entries(value as Record<string, unknown>).map(([key, field]) => [camel(key), field])) as T;
  } catch {
    return null;
  }
}

/** One line of a proposed definition: an English label and its text. */
export interface DefinitionLine {
  label: string;
  text: string;
  /** Long text that reads better below its label. */
  long?: boolean;
}

/** The definition a hire request proposes, one line per field it sets. */
export function hireDefinitionLines(hire: HireRequest, t: Translate, managerName?: string | null): DefinitionLine[] {
  const lines: DefinitionLine[] = [];
  const add = (label: string, text: string | null | undefined, long = false) => { if (text) lines.push({ label, text, long }); };
  add('Name', hire.name);
  add('Title', hire.title);
  add('Manager', managerName ?? hire.parentEmployeeId);
  add('Duties', (hire.duties ?? []).map((duty: Duty) => dutyName(duty, t)).join(', '));
  add('Template', hire.templateId);
  add('Prompt Template Name', hire.promptTemplateName);
  add('Description', hire.description);
  add('Authority asked for', (hire.authority ?? []).map((grant) => grant.kind).join(', '));
  add('Reason', hire.reason);
  add('Instructions', hire.instructions, true);
  return lines;
}

/** Whether an authority item could be passed down to an employee below: it applies now and may be passed on. */
export function canPassDown(item: Pick<AuthorityItem, 'delegable' | 'state'>): boolean {
  return item.delegable && item.state === 'Active';
}

/** How an item came about and whether it was ever needed (English, translate with t()). */
export function authorityUseText(item: Pick<AuthorityItem, 'fromProposalId' | 'lastUsedUtc'>): string[] {
  const notes: string[] = [];
  if (item.fromProposalId) notes.push('From an approval card');
  if (!item.lastUsedUtc) notes.push('Never used');
  return notes;
}
