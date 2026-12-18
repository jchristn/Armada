/*
 * The words of the organization surfaces: duties, employee statuses, and the labels and sentences of the Organization
 * view, the employee pages and the employee commands. Every one is an English catalog key passed through t() or tf();
 * ORGANIZATION_KEYS lists them, so a test can check that each has a translation in every locale. Pure, for tests.
 */

import type { Duty } from 'armada-ai-client/types/models';
import { DUTY_EXPLANATION, dutyName as translatedDutyName } from '@dashboard/lib/duties';
import { t } from '../../i18n';

/** Every display string of the organization surfaces. */
export const ORGANIZATION_KEYS: string[] = [];

/** Records catalog keys in ORGANIZATION_KEYS and returns them. */
function keys<T extends Record<string, string>>(table: T): T {
  for (const value of Object.values(table)) if (!ORGANIZATION_KEYS.includes(value)) ORGANIZATION_KEYS.push(value);
  return table;
}

/** What each duty does, short enough for a pick list. */
export const DUTY_TEXT: Record<Duty, string> = keys({
  General: 'free-form work with no output contract, so nothing is checked; choose a more specific duty',
  Plan: 'breaks work into missions',
  Specify: 'writes requirements',
  Build: 'changes a repository',
  Test: 'writes and runs tests',
  Lint: 'checks style',
  ReviewUsability: 'reviews usability',
  Judge: 'verifies the work of others and gives a verdict',
  Record: 'records memories',
  Manage: 'plans and assigns the work of a team',
  Converse: 'talks with people',
});

/** Navigation tooltips. */
export const ORGANIZATION_TEXT = keys({
  hub: 'Employees, the duties each one has, and who reports to whom',
  chart: 'Every employee under its manager',
  employees: 'Employees with their duties, instructions, captains and revisions. A duty is a kind of work an employee may be given, such as Build or Judge.',
});

/** Navigation labels (navLayout.ts holds them as literals). */
keys({ organization: 'Organization', chart: 'Org Chart', employees: 'Employees' });

/** How a mission page and a captain page name the employee behind the work. */
export const EMPLOYEE_WORK = keys({
  employee: 'Employee',
  duty: 'Duty',
  allowedDuties: 'Allowed duties',
  tierUps: 'Tier-ups',
  reworkTieredUp: 'Rework moved up a tier',
  tieredUp: 'moved up a tier',
});

/** The answers to a model alert that name an employee. */
export const ALERT_ACTIONS = keys({
  moveDown: 'Move the model down the employee\'s priorities',
  remove: 'Remove the model from the employee',
});

/** The Organization view. */
export const TREE_TEXT = keys({
  duties: 'Duties',
  frozen: 'Frozen',
  retired: 'Retired',
  shared: 'Every manager may give it work.',
  root: 'Answers to a person',
  reportsTo: 'Reports to {{name}}',
  reports: '{count, plural, one {# direct report} other {# direct reports}}',
  empty: 'No employees yet',
  failed: 'Could not load the organization: {{error}}',
});

/** The employee pages, forms and actions. */
export const EMPLOYEE_TEXT = keys({
  dutyExplanation: DUTY_EXPLANATION,
  duty: 'Duty',
  dutyHint: 'The kind of work it may be given. Add more duties when you edit the employee.',
  dutiesHint: 'JSON array of duties: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Manage, Converse. A duty is a kind of work the employee may be given.',
  manager: 'Manager',
  managerHint: 'The employee it reports to. With none, it answers to a person.',
  noManager: 'None (answers to a person)',
  template: 'Prompt template',
  templateHint: 'Its instructions. Empty uses the template of its duty.',
  reason: 'Reason',
  reasonHint: 'Why the definition changes. Kept on the new revision.',
  inherit: 'Server default',
  stagesHint: 'JSON array of stages. Each stage names the employee that does it.',
  cliPolicy: 'Set CLI Tool Permission Policy...',
  cliPolicyInherit: 'Inherit (captain, then server default)',
  showDuties: 'Show Duties',
  showRevisions: 'Show Revisions',
  showRevision: 'Show a Revision...',
  rollBack: 'Roll Back to a Revision...',
  showBelow: 'Show Everyone Below It',
  previewPriorities: 'Preview Captain Priorities',
  previewPrompt: 'Preview Prompt for a Project Profile...',
  projectProfile: 'Project profile',
  retire: 'Retire...',
  revisions: 'Revisions',
  captainPriorities: 'Captain priorities',
  prompt: 'Prompt',
  revisionNumber: 'Revision {{number}}',
  noRevisions: 'Armada: {{name}} has no earlier revision.',
  rolledBack: 'Armada: {{name}} uses the definition of revision {{number}} again, as a new revision.',
  successor: 'Who takes over the direct reports of {{name}}?',
  successorManager: 'Its manager',
  successorNone: 'Nobody: each of them answers to a person',
  retireConfirm: 'Retire {{name}}? It takes no more work. Its record, revisions and history stay, and its name stays taken. This cannot be undone.',
  retireButton: 'Retire',
  retiredNotice: 'Armada: retired {{name}}.',
  builtIn: 'built in',
  pick: 'Which employee?',
  notFound: 'Armada: there is no employee "{{name}}".',
});

/** The hint of a pipeline's stages field. */
export const STAGES_HINT = EMPLOYEE_TEXT.stagesHint;

/** A duty's name in the reader's language, as the dashboard says it ("Review usability"). */
export function dutyName(duty: string): string {
  return translatedDutyName(duty, t);
}

/** A duty with what it does ("Build: changes a repository"); the name alone for one this build does not know. */
export function dutyLine(duty: string): string {
  const text = (DUTY_TEXT as Record<string, string | undefined>)[duty];
  return text ? `${dutyName(duty)}: ${t(text)}` : dutyName(duty);
}
