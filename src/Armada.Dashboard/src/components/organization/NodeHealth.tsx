import type { Employee, Freeze, OrganizationAdvice } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { EMPLOYEE_STATUS_TEXT } from '../../lib/employees';
import { ADVICE_KIND_TEXT } from '../../lib/organization';
import StatusBadge from '../shared/StatusBadge';

interface NodeHealthProps {
  employee: Employee;
  advice: readonly OrganizationAdvice[];
  /** The freeze that holds it, on itself or on a team it is in. */
  freeze?: Freeze;
}

/** A dot that says whether an employee works without advice about it. A retired one has none. */
export function HealthDot({ employee, advice, freeze }: NodeHealthProps) {
  const { t } = useLocale();
  if (employee.status === 'Retired') return null;
  const healthy = advice.length === 0 && employee.status === 'Active' && !freeze;
  const health = healthy ? t('Healthy') : t('Needs attention');
  return <span className={`org-health-dot ${healthy ? 'is-healthy' : 'is-attention'}`} role="img" aria-label={health} title={healthy ? t('Working, and no advice about it.') : health} />;
}

/**
 * The status of an employee when it is not simply active, and a marker for each piece of advice about it. Advice is a
 * suggestion and changes nothing by itself.
 */
export default function NodeHealth({ employee, advice, freeze }: NodeHealthProps) {
  const { t } = useLocale();
  const status = freeze && employee.status === 'Active' ? 'Frozen' : employee.status;
  if (status === 'Active' && advice.length === 0) return null;
  return (
    <span className="org-node-health">
      {status !== 'Active' && <StatusBadge status={status} title={[t(EMPLOYEE_STATUS_TEXT[status] ?? ''), freeze?.reason].filter(Boolean).join(' ')} />}
      {advice.map((entry, index) => (
        <span key={`${entry.kind}-${index}`} className="org-advice-marker" title={`${entry.message} ${entry.suggestion}`.trim()}>
          <span aria-hidden="true">!</span> {t(ADVICE_KIND_TEXT[entry.kind] ?? entry.kind)}
        </span>
      ))}
    </span>
  );
}
