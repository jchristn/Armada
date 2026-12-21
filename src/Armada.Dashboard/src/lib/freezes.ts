import type { Employee, Freeze, FreezeScope } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { ownTeamIds } from './employees';

/** Settings tab that lists the freezes. */
export const FREEZES_PATH = '/server?tab=security&part=guards';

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

/** The freeze that holds the most, to name first when there are several. */
export function widestFreeze(freezes: readonly Freeze[]): Freeze | undefined {
  return freezes.find((freeze) => freeze.scope === 'Server') ?? freezes.find((freeze) => freeze.scope === 'Tenant') ?? (freezes.length === 1 ? freezes[0] : undefined);
}

/** Whether this person may end a freeze, as the server says with each one; events carry no such answer, so rights decide then. */
export function canRelease(freeze: Pick<Freeze, 'scope' | 'mayRelease'>, viewer: { isAdmin: boolean; isTenantAdmin: boolean }): boolean {
  return freeze.mayRelease ?? (viewer.isAdmin || (viewer.isTenantAdmin && freeze.scope !== 'Server'));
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
  HopLimit: 'Limit: handed on too many times',
  FanOutWidth: 'Limit: too many assignments at once',
  ConsultStack: 'Limit: questions nested too deep',
  ConsultTime: 'Limit: a question took too long',
  RepeatEscalation: 'Limit: the same question again',
  ReviewRounds: 'Limit: too many review rounds',
  NoProgress: 'Limit: reviews with nothing new',
  PingPong: 'Limit: back and forth with nothing new',
  ThreadSize: 'Limit: too many messages in one thread',
  SendRate: 'Limit: too many messages in a minute',
  WakeRate: 'Limit: woken too often',
  EscalationServiceTime: 'Limit: a manager did not answer in time',
  ReEscalation: 'Limit: a question came back too often',
  InboundPeerRate: 'Limit: too many tasks from another organization',
  ChatPostRate: 'Limit: too many posts in one chat channel',
  ChatReplies: 'Limit: employees post in a chat thread with no person in it',
  TreeDepth: 'Limit: too many levels of managers',
  Span: 'Limit: too many direct reports',
  Headcount: 'Limit: too many employees',
  HireRate: 'Limit: too many hires in one day',
  RetuneInterval: 'Limit: an employee changed again too soon',
  RetuneOscillation: 'Limit: an employee changed back',
  ShadowReplays: 'Limit: too many replays in a trial',
  Budget: 'A budget is used up',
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
