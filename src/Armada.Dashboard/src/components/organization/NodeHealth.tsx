import type { Employee, OrganizationAdvice } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { EMPLOYEE_STATUS_TEXT } from '../../lib/employees';
import { ADVICE_KIND_TEXT } from '../../lib/organization';
import StatusBadge from '../shared/StatusBadge';

/**
 * The status of an employee, whether it looks healthy, and a marker for each piece of advice about it. Advice is a
 * suggestion and changes nothing by itself.
 */
export default function NodeHealth({ employee, advice }: { employee: Employee; advice: readonly OrganizationAdvice[] }) {
  const { t } = useLocale();
  const healthy = advice.length === 0 && employee.status === 'Active';
  const health = healthy ? t('Healthy') : t('Needs attention');
  return (
    <span className="org-node-health">
      {employee.status !== 'Active' && <StatusBadge status={employee.status} title={t(EMPLOYEE_STATUS_TEXT[employee.status] ?? '')} />}
      <span className={`org-health-dot ${healthy ? 'is-healthy' : 'is-attention'}`} role="img" aria-label={health} title={healthy ? t('Working, and no advice about it.') : health} />
      {advice.map((entry, index) => (
        <span key={`${entry.kind}-${index}`} className="org-advice-marker" title={`${entry.message} ${entry.suggestion}`.trim()}>
          <span aria-hidden="true">!</span> {t(ADVICE_KIND_TEXT[entry.kind] ?? entry.kind)}
        </span>
      ))}
    </span>
  );
}
