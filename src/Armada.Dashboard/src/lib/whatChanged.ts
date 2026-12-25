import type { Captain, Employee, EmployeeCaptainPriority, EmployeeUpdateRequest, EnumerationResult, UpgradeFinding, UpgradeFindingKind, UpgradeReport } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { serverWords } from './serverWords';

/** Content of the What Changed page (AG-2.31), shared with the mobile app. A finding comes from the server as a catalog key with its values. */

export const WHAT_CHANGED_PATH = '/server?tab=what-changed';
export const SIGN_IN_COMMAND = 'armada login';
export const CONNECT_COMMAND = 'armada mcp install';

export interface WhatMoved {
  title: string;
  text: string;
  action: string;
  path: string;
}

export const WHAT_MOVED: readonly WhatMoved[] = [
  { title: 'Ask Armada', text: 'You now talk to an executive: an agent that answers, plans and sends out work. Your old conversations are still there.', action: 'Open Conversations', path: '/executives' },
  { title: 'Employees', text: 'Roles are now employees of a company, with the same instructions: Ask Armada is the CEO, Worker the Software Engineer and Judge the Code Reviewer. Old names keep working. You find everyone under Organization, on the Employees tab.', action: 'Open Employees', path: '/organization?tab=employees' },
  { title: 'Planning sessions', text: 'You plan in a conversation. Ask your executive for a plan, then say what to change or tell it to start.', action: 'Open Conversations', path: '/executives' },
];

export const HARBORS_PATH = '/configuration?tab=harbors';

export interface FindingGroup {
  key: 'check' | 'approvals' | 'settings' | 'notes';
  title: string;
  text: string;
  findings: UpgradeFinding[];
}

/** What a finding is about, in the person's language. */
export function findingSubject(t: Translate, finding: UpgradeFinding): string {
  return serverWords(t, { key: finding.subjectKey, params: finding.messageParams }, finding.subject);
}

/** What was found and what to do, in the person's language. */
export function findingMessage(t: Translate, finding: UpgradeFinding): string {
  return serverWords(t, { key: finding.messageKey, params: finding.messageParams }, finding.message);
}

const SETTINGS: readonly UpgradeFindingKind[] = ['Setting', 'SettingsTemplate', 'MuxDirectory', 'ProjectProfile'];

/** The findings in the order a person should read them; groups without findings are left out. */
export function findingGroups(report: UpgradeReport): FindingGroup[] {
  const groups: FindingGroup[] = [
    { key: 'check', title: 'Please check', text: 'The update could not settle these by itself.', findings: [] },
    { key: 'approvals', title: 'Acting without asking', text: 'Armada could act without asking you in these places. Check that each one still does what you want.', findings: [] },
    { key: 'settings', title: 'Settings that moved', text: 'These settings have a new name or a new place.', findings: [] },
    { key: 'notes', title: 'Good to know', text: 'You do not have to do anything about these.', findings: [] },
  ];
  for (const finding of report.detail.findings) {
    // "Harbors to update" lists them as they are now; this finding repeats how they were.
    if (finding.kind === 'Client' && finding.subject === 'Harbors') continue;
    const key = finding.kind === 'AutoApprove' ? 'approvals' : SETTINGS.includes(finding.kind) ? 'settings' : finding.severity === 'Info' ? 'notes' : 'check';
    groups.find((group) => group.key === key)?.findings.push(finding);
  }

  return groups.filter((group) => group.findings.length > 0);
}

/** Where the person settles a finding of the approvals group: a permission to give, the rules for commands, or nothing to do. */
export function approvalAnswer(finding: Pick<UpgradeFinding, 'kind' | 'subject'>): 'grant' | 'rules' | null {
  if (finding.kind !== 'AutoApprove') return null;
  return finding.subject.startsWith('conversation ') ? 'grant' : 'rules';
}

export interface LeftOutList {
  title: string;
  text: string;
  items: string[];
}

/** What the upgrade removed or left behind; lists without entries are left out. */
export function reportLists(report: UpgradeReport): LeftOutList[] {
  const { mismatches, dropped, clearTextFiles } = report.detail;
  return [
    { title: 'Numbers that do not match', text: 'Fewer or more records than expected were carried over. Keep your backup until you know why.', items: mismatches },
    { title: 'Files with readable secrets', text: 'These older files still hold passwords or keys. Delete them when you no longer need them.', items: clearTextFiles },
    { title: 'Removed', text: 'This version no longer uses these parts of the database.', items: dropped },
  ].filter((list) => list.items.length > 0);
}

/** True for a finding that "Keep as it was" settles: captains that preferred an employee's work in 1.x. */
export function keepsAsItWas(finding: Pick<UpgradeFinding, 'kind' | 'messageParams'>): boolean {
  return finding.kind === 'CaptainPreference' && !!finding.messageParams?.employee && !!finding.messageParams?.captains;
}

/** What "Keep as it was" needs from the server. */
export interface KeepAsItWasApi {
  getEmployeeByName: (name: string) => Promise<Employee>;
  listCaptains: (params: { maxResults: number }) => Promise<EnumerationResult<Captain>>;
  updateEmployee: (id: string, body: EmployeeUpdateRequest) => Promise<Employee>;
}

/** What "Keep as it was" did: the captains it put first in the employee's priorities, and those it could not find. */
export interface KeptAsItWas {
  employee: Employee;
  added: string[];
  missing: string[];
}

/**
 * Keeps the 1.x preference of captains for an employee's work: each captain the finding names is added to the end of the
 * employee's captain priorities, unless a priority names it already. Captains that no longer exist are left out and named.
 */
export async function keepAsItWas(finding: UpgradeFinding, api: KeepAsItWasApi): Promise<KeptAsItWas> {
  const names = (finding.messageParams?.captains ?? '').split(', ').map((name) => name.trim()).filter(Boolean);
  const employee = await api.getEmployeeByName(finding.messageParams?.employee ?? '');
  const captains = (await api.listCaptains({ maxResults: 1000 })).objects ?? [];
  const priorities: EmployeeCaptainPriority[] = [...(employee.captainPriorities ?? [])];
  const added: string[] = [];
  const missing: string[] = [];
  for (const name of names) {
    const captain = captains.find((c) => c.name === name);
    if (!captain) { missing.push(name); continue; }
    if (priorities.some((p) => p.captainId === captain.id)) continue;
    priorities.push({ captainId: captain.id });
    added.push(name);
  }
  if (added.length === 0) return { employee, added, missing };
  const saved = await api.updateEmployee(employee.id, { captainPriorities: priorities, reason: 'Kept the captains that preferred its work before the update.' });
  return { employee: saved, added, missing };
}
