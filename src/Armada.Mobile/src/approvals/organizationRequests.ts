import type { DefinitionChange, HireRequest, RetuneRequest } from 'armada-ai-client/types/models';

/** The tool of a hire request (HiringService.Tool): an employee's hire past a guard, or asked for without Hire. */
export const HIRE_TOOL = 'hire_employee';
/** The tool of a retune request: a retune an employee asked for without the Retune authority it needs. */
export const RETUNE_TOOL = 'retune_employee';

export type OrganizationRequestKind = 'hire' | 'retune';

/** The address of Needs You on the dashboard, where a hire or retune request can be edited before it is approved. */
export const DESKTOP_EDIT_PATH = '/inbox';

/** Pure: whether a proposal is a hire request or a retune request, from the tool it would call. */
export function organizationRequestKind(toolName: string | null | undefined): OrganizationRequestKind | null {
  if (toolName === HIRE_TOOL) return 'hire';
  if (toolName === RETUNE_TOOL) return 'retune';
  return null;
}

function parse(argumentsText: string | null | undefined): Record<string, unknown> | null {
  if (!argumentsText) return null;
  try {
    const value: unknown = JSON.parse(argumentsText);
    return value && typeof value === 'object' && !Array.isArray(value) ? value as Record<string, unknown> : null;
  } catch {
    return null;
  }
}

/** Pure: the hire a hire request's arguments ask for (camel case, as hire_employee takes them), or null. */
export function hireOf(argumentsText: string | null | undefined): HireRequest | null {
  return parse(argumentsText) as HireRequest | null;
}

/** A retune request: whom it changes and the change, as retune_employee was called. */
export interface RetuneAsked {
  employeeId: string;
  request: RetuneRequest;
}

/** Pure: the employee and the change a retune request's arguments name, or null when they name no employee. */
export function retuneOf(argumentsText: string | null | undefined): RetuneAsked | null {
  const args = parse(argumentsText);
  if (!args || typeof args.employeeId !== 'string' || !args.employeeId) return null;
  const { employeeId, ...request } = args;
  return { employeeId, request: request as RetuneRequest };
}

/** Pure: a short, readable form of one side of a change; long text is cut with an ellipsis and an empty side is a dash. */
export function changeSide(value: string | null | undefined, max = 280): string {
  const text = (value ?? '').trim();
  if (!text) return '-';
  return text.length > max ? `${text.slice(0, max - 3)}...` : text;
}

/** Pure: the changes in the order a person reads them: instructions first, then the rest by field name. */
export function orderedChanges(changes: readonly DefinitionChange[]): DefinitionChange[] {
  const rank = (change: DefinitionChange) => (change.class === 'Instructions' ? 0 : 1);
  return [...changes].sort((a, b) => rank(a) - rank(b) || a.field.localeCompare(b.field));
}
