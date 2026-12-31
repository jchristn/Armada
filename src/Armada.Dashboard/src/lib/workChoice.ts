import type { Duty, Employee } from 'armada-ai-client/types/models';
import { DUTIES, dutyName, isDuty } from './duties';

/**
 * Who does work that a form dispatches: a pipeline, an employee, or whoever holds a duty. One field offers all three,
 * because they replace each other. No React and no DOM, so the mobile app shares it.
 */
export interface WorkChoice {
  pipeline: string;
  /** Employee id, or '' for whoever holds the duty. */
  employee: string;
  /** null is the employee's default duty. */
  duty: Duty | null;
}

export interface WorkChoiceGroup {
  /** Already translated. */
  label: string;
  options: { value: string; label: string }[];
}

/** What a form says beside the field. */
export const WORK_CHOICE_HINT = 'An employee or a duty does the work in one stage. Only a pipeline adds stages, such as a review.';

/** These duties run as turns of an employee and take no missions. */
const TURN_DUTIES: readonly Duty[] = ['Manage', 'Converse'];

/** The duties that dispatched work can have. */
export const WORK_DUTIES: readonly Duty[] = DUTIES.filter((duty) => !TURN_DUTIES.includes(duty));

const PIPELINE = 'pipeline:';
const EMPLOYEE = 'employee:';
const DUTY = 'duty:';

/** The choice as the value of one field; '' when nothing is chosen. */
export function workChoiceValue(choice: WorkChoice): string {
  if (choice.pipeline) return PIPELINE + choice.pipeline;
  if (choice.employee) return EMPLOYEE + choice.employee + (choice.duty ? `:${choice.duty}` : '');
  return choice.duty ? DUTY + choice.duty : '';
}

/** What a value of the field says. */
export function readWorkChoice(value: string): WorkChoice {
  const none: WorkChoice = { pipeline: '', employee: '', duty: null };
  const asDuty = (text: string | undefined) => (text && isDuty(text) ? text : null);
  if (value.startsWith(PIPELINE)) return { ...none, pipeline: value.slice(PIPELINE.length) };
  if (value.startsWith(DUTY)) return { ...none, duty: asDuty(value.slice(DUTY.length)) };
  if (!value.startsWith(EMPLOYEE)) return none;
  const [employee, duty] = value.slice(EMPLOYEE.length).split(':');
  return { ...none, employee, duty: asDuty(duty) };
}

/**
 * The choices of the field: the employees that take missions, once more for each further duty they hold, then the duties
 * somebody holds, then the pipelines. What is chosen now stays in the list when it is no longer offered.
 */
export function workChoiceGroups(t: (text: string) => string, employees: readonly Pick<Employee, 'id' | 'name' | 'duties'>[], pipelines: readonly { value: string; label: string }[], current: WorkChoice): WorkChoiceGroup[] {
  const workers = employees
    .map((employee) => ({ ...employee, work: (employee.duties ?? []).filter((duty) => WORK_DUTIES.includes(duty)) }))
    .filter((employee) => employee.work.length > 0 || !employee.duties?.length)
    .sort((a, b) => a.name.localeCompare(b.name));
  const groups: WorkChoiceGroup[] = [
    {
      label: t('Employees'),
      options: workers.flatMap((employee) => [
        { value: workChoiceValue({ pipeline: '', employee: employee.id, duty: null }), label: employee.name },
        ...(employee.work.length > 1 ? employee.work.map((duty) => ({ value: workChoiceValue({ pipeline: '', employee: employee.id, duty }), label: `${employee.name}: ${dutyName(duty, t)}` })) : []),
      ]),
    },
    {
      label: t('Whoever holds the duty'),
      options: WORK_DUTIES.filter((duty) => workers.some((employee) => employee.work.includes(duty))).map((duty) => ({ value: DUTY + duty, label: dutyName(duty, t) })),
    },
    { label: t('Pipelines'), options: pipelines.map((pipeline) => ({ value: PIPELINE + pipeline.value, label: pipeline.label })) },
  ];
  const chosen = workChoiceValue(current);
  if (chosen && !groups.some((group) => group.options.some((option) => option.value === chosen))) {
    const at = chosen.startsWith(PIPELINE) ? 2 : chosen.startsWith(DUTY) ? 1 : 0;
    groups[at].options.push({ value: chosen, label: workChoiceText(t, current, (id) => employees.find((employee) => employee.id === id)?.name) });
  }
  return groups.filter((group) => group.options.length > 0);
}

/** An employee or a duty in words, or the pipeline. '' when nothing is chosen. */
export function workChoiceText(t: (text: string) => string, choice: WorkChoice, employeeName: (id: string) => string | null | undefined = () => null): string {
  if (choice.pipeline) return choice.pipeline;
  const duty = choice.duty ? dutyName(choice.duty, t) : '';
  if (!choice.employee) return duty ? `${t('Whoever holds the duty')}: ${duty}` : '';
  const name = employeeName(choice.employee) ?? choice.employee;
  return duty ? `${name}: ${duty}` : name;
}
