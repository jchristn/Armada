import type { SelectHTMLAttributes } from 'react';
import type { Duty, Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { dutyName, DUTY_EXPLANATION } from '../../lib/duties';

type SelectProps = Omit<SelectHTMLAttributes<HTMLSelectElement>, 'value' | 'onChange'>;

interface EmployeeSelectProps extends SelectProps {
  employees: readonly Employee[];
  /** The employee's name; '' is none. */
  value: string;
  /** Called with the name, and with the employee when the list holds it. */
  onChange: (name: string, employee: Employee | null) => void;
  /** Already-translated text of the empty choice. */
  emptyLabel: string;
}

/** Choose an employee by name; each choice says which duties it has. */
export function EmployeeSelect({ employees, value, onChange, emptyLabel, ...select }: EmployeeSelectProps) {
  const { t } = useLocale();
  // Two people can each have a personal employee with one name; the server picks, so one choice is enough.
  const choices = employees.filter((employee, index) => employees.findIndex((other) => other.name === employee.name) === index);
  return (
    <select {...select} value={value} onChange={(event) => onChange(event.target.value, choices.find((employee) => employee.name === event.target.value) ?? null)}>
      <option value="">{emptyLabel}</option>
      {value && !choices.some((employee) => employee.name === value) && <option value={value}>{value}</option>}
      {choices.map((employee) => (
        <option key={employee.id} value={employee.name}>
          {employee.duties?.length ? `${employee.name} (${employee.duties.map((duty) => dutyName(duty, t)).join(', ')})` : employee.name}
        </option>
      ))}
    </select>
  );
}

interface DutySelectProps extends SelectProps {
  /** The employee that does the work, or null when it is not known. */
  employee: Employee | null | undefined;
  /** The duties to offer when no employee is chosen. */
  duties?: readonly Duty[];
  /** null is the employee's default duty. */
  value: Duty | null;
  onChange: (duty: Duty | null) => void;
}

/** Choose which of an employee's duties some work has. An employee takes only the duties it has. */
export function DutySelect({ employee, duties: offered, value, onChange, ...select }: DutySelectProps) {
  const { t } = useLocale();
  const duties = employee?.duties ?? offered ?? [];
  return (
    <select title={t(DUTY_EXPLANATION)} aria-label={t('Duty')} {...select} value={value ?? ''} onChange={(event) => onChange((event.target.value || null) as Duty | null)}>
      <option value="">{employee && duties.length > 0 ? t('Default duty ({{duty}})', { duty: dutyName(duties[0], t) }) : t('Default duty')}</option>
      {value && !duties.includes(value) && <option value={value}>{dutyName(value, t)}</option>}
      {duties.map((duty) => <option key={duty} value={duty}>{dutyName(duty, t)}</option>)}
    </select>
  );
}
