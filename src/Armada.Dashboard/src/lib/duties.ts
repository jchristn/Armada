import type { Duty, Employee } from 'armada-ai-client/types/models';

/**
 * The words for duties, shared by the dashboard and the mobile app. A duty is the kind of work a stage asks for; the
 * server's DutyCatalog decides what each one submits. English text, translated by each client.
 */

/** Every duty, in the server's order. */
export const DUTIES: readonly Duty[] = ['General', 'Plan', 'Specify', 'Build', 'Test', 'Lint', 'ReviewUsability', 'Judge', 'Record', 'Manage', 'Converse', 'Research', 'Triage', 'Release', 'Operate', 'SecurityReview', 'Document'];

/** The name of each duty. */
export const DUTY_LABELS: Record<Duty, string> = {
  General: 'General',
  Plan: 'Plan',
  Specify: 'Specify',
  Build: 'Build',
  Test: 'Test',
  Lint: 'Lint',
  ReviewUsability: 'Review usability',
  Judge: 'Judge',
  Record: 'Record',
  Manage: 'Manage',
  Converse: 'Converse',
  Research: 'Research',
  Triage: 'Triage',
  Release: 'Release',
  Operate: 'Operate',
  SecurityReview: 'Review security',
  Document: 'Document',
};

/** What the catalog key of a duty's name starts with. */
export const DUTY_NAME_PREFIX = 'Duty name: ';

/** What each duty does and what it has to submit. */
export const DUTY_DESCRIPTIONS: Record<Duty, string> = {
  General: 'Free-form work with no output contract: Armada takes whatever comes back and checks nothing. Choose a more specific duty to have the result checked.',
  Plan: 'Breaks the work into a typed plan of small slices that can be checked one by one.',
  Specify: 'Writes the requirements: who it is for, what it must do and how to tell that it works.',
  Build: 'Changes the code and submits a result.',
  Test: 'Writes and runs tests, and submits a result with a test report.',
  Lint: 'Checks style and correctness, fixes what is clear and submits a style report.',
  ReviewUsability: 'Reviews how the work is to use and submits a usability report.',
  Judge: 'Reviews work that others did and submits a verdict with findings.',
  Record: 'Reads what happened in the voyage and records memories for later work.',
  Manage: 'Plans the work of a team in turns of its own, assigns it to direct reports and answers their requests.',
  Converse: 'Talks with people in turns of its own and directs the organization below it.',
  Research: 'Answers a question from sources and submits a report that names them. It can read everything and change nothing.',
  Triage: 'Sorts an incoming item: how important it is, what it repeats and who should take it. It submits a decision and changes nothing.',
  Release: 'Prepares releases and publishes packages that another employee verified. A person approves every version.',
  Operate: 'Builds and pushes container images, deploys, operates servers and runs scripts. A failed run is never repeated on its own; it waits for a person.',
  SecurityReview: 'Reviews work for security defects and submits a report of findings, exploit paths and recommended fixes. It changes nothing and does not decide whether the work lands.',
  Document: 'Writes and updates README files, guides, API documents and changelogs, and checks them against the code.',
};

/** What a duty is, for the first place a screen names one. */
export const DUTY_EXPLANATION = 'A duty is the kind of work a stage asks for. It decides what the employee must submit, which tools it gets and how Armada recovers a failed stage.';

/** The built-in employee that holds each duty; General has none. */
export const DUTY_BUILT_IN_EMPLOYEE: Partial<Record<Duty, string>> = {
  Plan: 'Principal Architect',
  Specify: 'Product Manager',
  Build: 'Software Engineer',
  Test: 'QA Engineer',
  Lint: 'Code Quality Engineer',
  ReviewUsability: 'UX Designer',
  Judge: 'Code Reviewer',
  Record: 'Technical Writer',
  Release: 'Release Engineer',
  Operate: 'DevOps Engineer',
  Research: 'Researcher',
  Triage: 'Triager',
  SecurityReview: 'Security Engineer',
  Document: 'Technical Writer',
};

/** The name each had before the company structure. Pipelines and organizations of before still use them. */
const DUTY_EARLIER_EMPLOYEE: Partial<Record<Duty, string>> = {
  Plan: 'Architect',
  Build: 'Worker',
  Test: 'Test Engineer',
  Lint: 'Linter',
  ReviewUsability: 'Usability Engineer',
  Judge: 'Judge',
  Record: 'Recorder',
};

/** Whether a value is a duty this client knows. A newer Admiral may send others. */
export function isDuty(value: string | null | undefined): value is Duty {
  return !!value && (DUTIES as readonly string[]).includes(value);
}

/** English name of a duty; one this client does not know keeps its own name. */
export function dutyLabel(duty: string): string {
  return isDuty(duty) ? DUTY_LABELS[duty] : duty;
}

/**
 * Name of a duty in the reader's language. Duties have catalog keys of their own, because words such as "Plan" already
 * stand for something else there (a pricing plan).
 */
export function dutyName(duty: string, t: (text: string) => string): string {
  const label = dutyLabel(duty);
  const key = `${DUTY_NAME_PREFIX}${label}`;
  const translated = t(key);
  return translated.startsWith(DUTY_NAME_PREFIX) || translated === '' ? label : translated;
}

/** English description of a duty, or '' for one this client does not know. */
export function dutyDescription(duty: string): string {
  return isDuty(duty) ? DUTY_DESCRIPTIONS[duty] : '';
}

/** Adds or removes a duty. The order matters, because the first one is the default: a new duty goes last. */
export function toggleDuty(duties: readonly Duty[], duty: Duty): Duty[] {
  return duties.includes(duty) ? duties.filter((d) => d !== duty) : [...duties, duty];
}

/** Moves a duty to the front, which makes it the default. */
export function makeDefaultDuty(duties: readonly Duty[], duty: Duty): Duty[] {
  return [duty, ...duties.filter((d) => d !== duty)];
}

/** Whether a captain that is limited to `allowed` may work as the employee; an empty list allows everything. */
export function employeeAllowed(name: string, allowed: readonly Duty[] | null | undefined, employees: readonly Pick<Employee, 'name' | 'duties'>[] = []): boolean {
  if (!allowed || allowed.length === 0) return true;
  const known = employees.find((e) => e.name.toLowerCase() === name.toLowerCase());
  const builtIn = DUTIES.filter((duty) => sameName(DUTY_BUILT_IN_EMPLOYEE[duty], name) || sameName(DUTY_EARLIER_EMPLOYEE[duty], name));
  const duties = builtIn.length > 0 ? builtIn : known?.duties ?? ['General'];
  return duties.some((duty) => allowed.includes(duty as Duty));
}

/** Names match without case or spaces, as "TestEngineer" and "Test Engineer" do on the server. */
function sameName(left: string | undefined, right: string): boolean {
  return !!left && left.replace(/\s+/g, '').toLowerCase() === right.replace(/\s+/g, '').toLowerCase();
}
