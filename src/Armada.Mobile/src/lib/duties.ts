import type { EmployeeStatus } from 'armada-ai-client/types/models';
import { DUTIES, DUTY_DESCRIPTIONS, DUTY_EXPLANATION, dutyName } from '@dashboard/lib/duties';
import type { StatusTone } from '../components/ui/StatusBadge';

/** Duties in words: the dashboard's, so both clients say the same. English source strings for t(). */
export { DUTIES, DUTY_DESCRIPTIONS, DUTY_EXPLANATION, dutyName };

/** What to say about an employee that has the duty General. */
export const GENERAL_NOTICE = 'General has no output contract, so Armada cannot check what this employee hands in. Edit the employee and choose the duty that fits its work.';

/** Pure: the names of some duties in one line, in the catalog's order; unknown duties keep the server's word. */
export function dutyNames(duties: readonly string[] | null | undefined, t: (text: string) => string): string {
  const list = duties ?? [];
  const known = DUTIES.filter((duty) => list.includes(duty)).map((duty) => dutyName(duty, t));
  const unknown = list.filter((duty) => !(DUTIES as readonly string[]).includes(duty));
  return [...known, ...unknown].join(', ');
}

/** The badge of an employee's status. */
export function employeeStatusBadge(t: (text: string) => string, status: EmployeeStatus): { label: string; tone: StatusTone } {
  if (status === 'Active') return { label: t('Active'), tone: 'success' };
  return status === 'Frozen' ? { label: t('Frozen'), tone: 'warning' } : { label: t('Retired'), tone: 'cancelled' };
}
