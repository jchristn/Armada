import { Link } from 'react-router-dom';
import type { Employee, Freeze, NextWake, OrganizationAdvice } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { FREEZES_PATH } from '../../lib/freezes';
import NextWakeLine from '../orders/NextWakeLine';

interface EmployeeFocusBarProps {
  employee: Employee;
  /** Where it came from, as one sentence. */
  provenance: string;
  advice: readonly OrganizationAdvice[];
  freeze?: Freeze;
  nextWake?: NextWake | null;
  onMove: () => void;
  onHire: () => void;
  onRetire: () => void;
}

/** The employee chosen in the chart or the outline: where it came from, what the advice about it says in full, and what can be done. */
export default function EmployeeFocusBar({ employee, provenance, advice, freeze, nextWake, onMove, onHire, onRetire }: EmployeeFocusBarProps) {
  const { t } = useLocale();
  const retired = employee.status === 'Retired';
  return (
    <section className="org-chart-focus" aria-label={t('About {{name}}', { name: employee.name })}>
      <div className="org-chart-focus-text">
        <p><strong data-i18n-skip="true">{employee.name}</strong>: {provenance}</p>
        {!retired && nextWake && <p><NextWakeLine next={nextWake} /></p>}
        {freeze && <p>{t('Frozen')}: {freeze.reason} <Link to={FREEZES_PATH}>{t('See freezes')}</Link></p>}
        {advice.map((entry, index) => <p key={`${entry.kind}-${index}`} className="text-dim">{`${entry.message} ${entry.suggestion}`.trim()}</p>)}
      </div>
      {!retired && (
        <div className="row-actions">
          <button type="button" className="btn btn-sm" onClick={onHire} title={t('Hire an employee that reports to this one.')} aria-label={`${t('Hire under it')}: ${employee.name}`}>{t('Hire under it')}</button>
          <button type="button" className="btn btn-sm" onClick={onMove} title={t('Choose a new manager. You see the authority it would lose before it moves.')} aria-label={`${t('Move to...')} ${employee.name}`}>{t('Move to...')}</button>
          {!employee.isBuiltIn && <button type="button" className="btn btn-sm btn-danger" onClick={onRetire} title={t('Stop giving this employee work. Its record and history stay. You confirm first.')} aria-label={t('Retire {{name}}', { name: employee.name })}>{t('Retire')}</button>}
        </div>
      )}
    </section>
  );
}
