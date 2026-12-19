import { useLocale } from '../../context/LocaleContext';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useUserNames } from '../../lib/useUserNames';
import EmployeeRef from '../employees/EmployeeRef';
import './Feedback.css';

interface ActorProps {
  employeeId?: string | null;
  /** The name the record kept, for an employee that may not be read. */
  name?: string | null;
  userId?: string | null;
  names: ActorNames;
  /** Already-localized text when neither is known. */
  empty?: string;
}

export interface ActorNames { employee: (id: string | null | undefined) => string | null; user: (id: string | null | undefined) => string | null }

/** Names for the employees and people of one page. */
export function useActorNames(employeeIds: readonly (string | null | undefined)[]): ActorNames {
  return { employee: useEmployeeNames(employeeIds), user: useUserNames() };
}

/** Who did something: an employee with a link to its page, or a person. */
export default function Actor({ employeeId, name, userId, names, empty }: ActorProps) {
  const { t } = useLocale();
  if (employeeId) return <EmployeeRef name={names.employee(employeeId) ?? name ?? employeeId} id={employeeId} />;
  if (userId) return <span data-i18n-skip="true">{names.user(userId) ?? t('A person')}</span>;
  return name ? <EmployeeRef name={name} /> : <span className="text-dim">{empty ?? '-'}</span>;
}
