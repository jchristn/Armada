/*
 * The words of the organization surfaces: duties, employee statuses, and the labels and sentences of the Organization
 * view, the employee pages and the employee commands. Every one is an English catalog key passed through t() or tf();
 * ORGANIZATION_KEYS lists them, so a test can check that each has a translation in every locale. Pure, for tests.
 */

import type { Duty } from 'armada-ai-client/types/models';
import { DUTY_EXPLANATION, dutyName as translatedDutyName } from '@dashboard/lib/duties';
import { TRACK_RECORD_TEXT } from '@dashboard/lib/trackRecord';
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
  Research: 'answers a question with a report and its sources',
  Triage: 'sorts incoming items and says who should take them',
  Release: 'prepares releases and publishes verified packages',
  Operate: 'builds and pushes images, deploys and runs scripts',
  SecurityReview: 'reviews for security defects and recommends fixes',
  Document: 'writes and updates documentation',
});

/** Navigation tooltips. */
export const ORGANIZATION_TEXT = keys({
  hub: 'Employees, the duties each one has, and who reports to whom',
  chart: 'Every employee under its manager',
  employees: 'Employees with their duties, instructions, captains and revisions. A duty is a kind of work an employee may be given, such as Build or Judge.',
  directory: 'Find an employee by what it does, and see how to reach it.',
  templates: 'Job descriptions to hire from: title, duties, instructions and the role each usually reports to.',
});

/** Navigation labels (navLayout.ts holds them as literals). */
keys({ organization: 'Organization', chart: 'Org Chart', employees: 'Employees', directory: 'Directory', templates: 'Templates' });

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
  wakesNext: 'When it wakes',
  wakeOnce: 'Wake it once',
  dutyExplanation: DUTY_EXPLANATION,
  duty: 'Duty',
  dutyHint: 'The kind of work it may be given. Add more duties when you edit the employee.',
  dutiesHint: 'JSON array of duties: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Manage, Converse, Research, Triage, Release, Operate, SecurityReview, Document. A duty is a kind of work the employee may be given.',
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
  showTrackRecord: 'Show Track Record',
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
  retireReason: 'Reason (optional)',
  retireButton: 'Retire',
  retiredNotice: 'Armada: retired {{name}}.',
  builtIn: 'built in',
  pick: 'Which employee?',
  notFound: 'Armada: there is no employee "{{name}}".',
});

// The track record's words are the dashboard's (lib/trackRecord.ts).
keys({ ...TRACK_RECORD_TEXT });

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

/** Hiring, moving, retuning, trials and talking from the Organization view. */
export const CHANGE_TEXT = keys({
  hireAction: 'Hire Under It...',
  moveAction: 'Move To...',
  retuneAction: 'Retune...',
  trialsAction: 'Trials...',
  talkAction: 'Talk...',
  hireTitle: 'Hire an Employee',
  hireIntro: 'Hire someone into your organization. Start from a template or write the definition out. The preview below says what the hire would do before anything is created.',
  hireSubmit: 'Hire',
  template: 'Template',
  noTemplate: 'None (write it out)',
  templateHint: 'A job description to start from. The fields you fill in replace what it suggests.',
  instructions: 'Instructions',
  instructionsHint: 'How it does its work. Empty keeps the instructions of its template or its duty.',
  nameRequired: 'Name is required.',
  preview: 'What would happen',
  outcomeHired: 'It would be hired now.',
  outcomeRequested: 'It would wait for a person\'s approval in Needs You.',
  outcomeRefused: 'It would be refused.',
  authorityCut: '{{kind}} would be cut down: {{why}}',
  hired: 'Armada: hired {{name}}.',
  hireRequested: 'Armada: the hire of {{name}} waits for approval in Needs You.',
  moveTitle: 'Move {{name}} under...',
  moveConfirm: 'Move {{name}} from {{from}} to {{to}}?',
  moveButton: 'Move',
  moving: '{count, plural, one {# employee moves} other {# employees move}}, counting those below it.',
  authorityLost: 'Permissions taken back, because the new manager cannot pass them on:',
  noAuthorityLost: 'No permission is taken back.',
  treeTop: 'the top of the tree',
  moved: 'Armada: moved {{name}} under {{to}}.',
  refused: 'Armada: refused. {{reasons}}',
  retuneTitle: 'Retune {{name}}',
  retuneIntro: 'Change how this employee works. Each change becomes a new revision with a diff and your reason, and can be rolled back.',
  retuneSubmit: 'Retune',
  dutiesList: 'Duties',
  dutiesListHint: 'Comma-separated: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Manage, Converse, Research, Triage, Release, Operate, SecurityReview, Document.',
  newInstructionsHint: 'Replaces its instructions. Empty leaves them as they are.',
  additionalInstructions: 'Additional instructions',
  additionalInstructionsHint: 'Added after its instructions. Empty leaves them as they are.',
  trial: 'Try it first',
  trialNone: 'No: use it now',
  trialShare: 'Trial: on a share of its real missions',
  trialShadow: 'Shadow run: replay finished missions, read only',
  reasonRequired: 'Say why it changes.',
  nothingChanges: 'Nothing changes yet.',
  effectActivates: 'It takes effect now as a new revision.',
  effectStartsTrial: 'It starts a trial; the revision is used on a share of missions until the trial decides.',
  effectStartsShadowRun: 'It starts a shadow run that replays finished missions read only.',
  effectWritesProjectOverride: 'It is written as an override for one vessel or fleet.',
  effectBecomesRequest: 'It needs a person\'s approval.',
  effectRefused: 'It would be refused.',
  retuned: 'Armada: retuned {{name}}: revision {{number}}.',
  trialStarted: 'Armada: a trial of {{name}} started.',
  retuneRequested: 'Armada: the retune of {{name}} waits for approval in Needs You.',
  talkTitle: 'Talk with {{name}}',
  trials: 'Trials of {{name}}',
  noTrials: 'Armada: {{name}} has no trials.',
  stopTrial: 'Stop this trial',
  stopTrialHint: 'Its revision is rolled back. Optional: say why.',
  trialStopped: 'Armada: the trial was stopped and its revision rolled back.',
  showTrial: 'Show the trial',
  trialCounts: 'New revision: {{candidatePassed}} of {{candidateRuns}} missions passed. Revision in use: {{baselinePassed}} of {{baselineRuns}}.',
  trialNoRuns: 'No missions have finished yet.',
  hiredBy: 'Hired by {{name}}',
  createdByPerson: 'Created by a person',
  since: 'Since {{date}}',
  advice: 'Advice',
  adviceCount: '{count, plural, one {# piece of advice} other {# pieces of advice}}',
});

/** The directory search, retired employees and remote employees in the Organization view. */
export const DIRECTORY_TEXT = keys({
  search: 'Search the directory',
  searchPrompt: 'Words from the name, title or description. Narrow it with duty:Build, skill:name or tag:name.',
  searchExample: 'For example: payments duty:Build',
  unknownDuty: 'There is no duty "{{duty}}". Use one of: {{duties}}.',
  showing: 'Directory: "{{search}}"',
  matches: '{count, plural, one {# employee matches} other {# employees match}}. Clear the search to see the whole organization.',
  noMatch: 'Nobody matches. Try fewer words, or another duty.',
  retiredShown: 'with retired',
  skills: 'Skills: {{skills}}',
  remote: 'An agent outside Armada does its work.',
  exposedTenant: 'Other agents of your organization may reach it with a credential.',
  exposedPublic: 'Anyone may read its Agent Card. Sending it a task needs a credential.',
});

/** Bringing back a retired employee. */
export const RESTORE_TEXT = keys({
  action: 'Bring Back...',
  pick: 'Whom do you bring back?',
  nobody: 'No employee is retired.',
  question: 'Bring {{name}} back?',
  effect: 'It takes work again with the definition it had, under its old manager if that one still works here. Permissions that stopped stay stopped, and the employees that moved stay where they are.',
  button: 'Bring back',
  otherManager: 'Choose another manager...',
  managerTitle: 'Who manages {{name}} now?',
  oldManager: 'The manager it had',
  done: '{{name}} is back.',
  notRetired: '{{name}} is not retired.',
});

/** Sending a message, with the code selected in the editor, to an employee. */
export const SEND_TEXT = keys({
  action: 'Send a Message...',
  title: 'Send to {{name}}',
  prompt: 'What do you want it to do? Its answer arrives in the chat.',
  promptSelection: 'What do you want it to do? The selected lines of {{file}} go with it. Its answer arrives in the chat.',
  promptFile: 'What do you want it to do? The path of {{file}} goes with it. Its answer arrives in the chat.',
  empty: 'Write a message.',
  promptOutside: 'What should {{name}} do or answer? The text leaves Armada for the agent behind it.',
  promptOutsideSelection: 'What should {{name}} do or answer? The text and the selected lines of {{file}} leave Armada for the agent behind it.',
  promptOutsideFile: 'What should {{name}} do or answer? The text and the path of {{file}} leave Armada for the agent behind it.',
  waiting: 'Waiting for {{name}} to answer',
  goesOn: 'The task for {{name}} goes on. Read its answer on the dashboard, under Activity, Tasks.',
  answer: 'Answer of {{name}}',
  outside: 'An agent outside Armada wrote this. Check it before you act on it.',
  failed: '{{name}} did not finish the task: {{reason}}',
});

/** Permissions, states, fields, retirements and revisions in words (organizationSay.ts). */
export const SAY_TEXT = keys({
  retireQuestion: 'Retire {{name}}',
  retireEffect: '{{name}} takes no new work. Its inbox closes, its permissions stop, and every record stays.',
  openWork: 'Work that is not finished:',
  noReports: 'It has no direct reports.',
  reportsMove: 'Its direct reports move to {{successor}}:',
  treeTop: 'the top of the tree',
  permissionsStop: 'Permissions that stop with it:',
  standingOrders: 'Standing orders it holds: {{count}}.',
  secretGrants: 'Secret grants it holds: {{count}}.',
  aPerson: 'a person',
  askedBy: '{{name}}, asked by {{person}}',
  onItsOwn: '{{name}}, on its own',
  changedBy: 'Changed by',
  state: 'State',
  created: 'Created',
  reason: 'Reason',
  whatChanged: 'What changed',
  trial: 'Trial',
  shadowRun: 'Shadow run',
  trialLine: '{{kind}} of revision {{number}}: {{state}}',
});

/** Hire and retune requests in Needs You. */
export const REQUEST_TEXT = keys({
  hireRequest: 'Hire request',
  retuneRequest: 'Retune request',
  askedBy: 'Asked by {{name}}',
  why: 'Why',
  proposed: 'Proposed definition',
  changes: 'Changes',
  before: 'Before',
  after: 'After',
  name: 'Name',
  title: 'Title',
  manager: 'Manager',
  hirer: 'The employee that asks',
  approve: 'Approve',
  approveHint: 'Runs it as you.',
  allow: 'Approve and allow from now on',
  allowHint: 'It does this now, and does not ask you again for what is listed here.',
  edit: 'Edit, Then Approve...',
  editHint: 'Change the hire before it runs.',
  deny: 'Deny...',
  denyHint: 'It never runs. The employee reads your reason.',
  openConversation: 'Open the Conversation',
  decide: 'What do you decide?',
  approved: 'Armada: approved. {{result}}',
  denied: 'Armada: denied. Nothing was run.',
  editTitle: 'Edit the Hire',
  editSubmit: 'Approve',
  unreadable: 'This request could not be read.',
  previewUnavailable: 'The diff could not be read: {{error}}',
});
