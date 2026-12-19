import type { Employee, Freeze, FreezeScope } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { ownTeamIds } from './employees';

/** Settings tab that lists the freezes. */
export const FREEZES_PATH = '/server?tab=guards';

/** Event the server sends when a freeze is placed or released. */
export const FREEZE_EVENT_PREFIX = 'freeze.';

/** What a freeze of each scope stops, as a catalog key. */
export const FREEZE_SCOPE_TEXT: Record<FreezeScope, string> = {
  Employee: 'One employee',
  Subtree: 'An employee and its team',
  Lineage: 'One piece of work and what it started',
  Tenant: 'All work in this tenant',
  Server: 'All work on this server',
};

/** Whether this person may end a freeze. The server decides; this only hides a button that would be refused. */
export function canRelease(freeze: Pick<Freeze, 'scope'>, viewer: { isAdmin: boolean; isTenantAdmin: boolean }): boolean {
  return viewer.isAdmin || (viewer.isTenantAdmin && freeze.scope !== 'Server');
}

/** The active freeze that holds each employee: one on it, on the team it is in, or on everything. */
export function freezeByEmployee(freezes: readonly Freeze[], employees: readonly Pick<Employee, 'id' | 'parentEmployeeId'>[]): Map<string, Freeze> {
  const held = new Map<string, Freeze>();
  for (const freeze of freezes) {
    if (freeze.state !== 'Active' || freeze.scope === 'Lineage') continue;
    const ids = freeze.scope === 'Tenant' || freeze.scope === 'Server' ? employees.map((employee) => employee.id)
      : !freeze.scopeId ? [] : freeze.scope === 'Employee' ? [freeze.scopeId] : ownTeamIds(freeze.scopeId, employees);
    for (const id of ids) if (!held.has(id)) held.set(id, freeze);
  }
  return held;
}

/** Who placed it: a person, a manager, or a limit that was reached. */
export function freezePlacerText(t: Translate, freeze: Pick<Freeze, 'placedBy' | 'guard' | 'placedByUserId' | 'placedByEmployeeId'>, names: { user: string | null; employee: string | null }): string {
  if (freeze.placedBy === 'Guard') return t(freeze.guard ? GUARD_TEXT[freeze.guard] ?? 'A limit was reached' : 'A limit was reached');
  return (freeze.placedBy === 'Manager' ? names.employee ?? freeze.placedByEmployeeId : names.user ?? freeze.placedByUserId) ?? t('Unknown');
}

/** The limits that can stop work, as catalog keys. */
export const GUARD_TEXT: Record<string, string> = {
  LineageWork: 'Limit: too much work from one start',
  LineageAge: 'Limit: one piece of work ran too long',
  RootsOpened: 'Limit: too many new pieces of work in a short time',
  RunsPerDay: 'Limit: too many runs in one day',
  DelegationDepth: 'Limit: assignments nested too deep',
};

/** The page of what is frozen, or null for a scope without one. */
export function freezeSubjectHref(freeze: Pick<Freeze, 'scope' | 'scopeId'>): string | null {
  if (!freeze.scopeId) return null;
  if (freeze.scope === 'Lineage') return `/lineages/${encodeURIComponent(freeze.scopeId)}`;
  return freeze.scope === 'Employee' || freeze.scope === 'Subtree' ? `/employees/${encodeURIComponent(freeze.scopeId)}` : null;
}

/** The page of a piece of work that a freeze holds, or null when it has none of its own. */
export function heldWorkHref(item: { kind: string; id: string }): string | null {
  const id = encodeURIComponent(item.id);
  if (item.kind === 'Mission') return `/missions/${id}`;
  if (item.kind === 'CheckRun') return `/checks/${id}`;
  if (item.kind === 'FleetActionRun') return `/fleet-actions/runs/${id}`;
  return null;
}
