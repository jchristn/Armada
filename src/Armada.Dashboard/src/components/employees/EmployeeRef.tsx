import { Link } from 'react-router-dom';
import type { Duty } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeHref } from '../../lib/employees';
import DutyBadges from './DutyBadges';

interface EmployeeRefProps {
  name: string | null | undefined;
  id?: string | null;
  /** Duty the work ran with; shown beside the name. */
  duty?: Duty | null;
  /** Shown when no employee is recorded. */
  empty?: string;
}

/** The employee that did some work, as a link to its page when the record knows its id, with the duty it had. */
export default function EmployeeRef({ name, id, duty, empty = '-' }: EmployeeRefProps) {
  const { t } = useLocale();
  if (!name && !duty) return <span className="text-dim">{empty}</span>;
  return (
    <span className="employee-ref">
      {id
        ? <Link data-i18n-skip="true" to={employeeHref(id)} title={t('Open {{name}} to see its duties, its definition and its history.', { name: name ?? id })} onClick={(event) => event.stopPropagation()}>{name ?? id}</Link>
        : name && <span data-i18n-skip="true">{name}</span>}
      {duty && <DutyBadges duties={[duty]} />}
    </span>
  );
}
