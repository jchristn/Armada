import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import type { Captain, CaptainAssignmentOverride, CaptainTarget } from 'armada-ai-client/types/models';
import EmployeeRef from '../employees/EmployeeRef';
import CaptainRef from '../shared/CaptainRef';
import { describeCaptainTarget, STRATEGY_TEXT } from '../../lib/captainTarget';
import { loginIdentity, runtimeLabel } from '../../lib/runtimeLogins';
import { useLoginLookup } from './useLoginLookup';

interface VoyageAssignmentsCardProps {
  assignments: CaptainAssignmentOverride[];
  /** The voyage's default captain target (1.6.0), applied to missions that name none. */
  target?: CaptainTarget | null;
  captains: Captain[];
}

/**
 * Who a voyage asked to run its work: the default captain target, and per employee a captain, any captain on a login,
 * or any captain of a runtime (with model and strategy), and whether it waits for that match or falls back.
 */
export default function VoyageAssignmentsCard({ assignments, target, captains }: VoyageAssignmentsCardProps) {
  const { t } = useLocale();
  const logins = useLoginLookup([target?.loginId, ...assignments.map((a) => a.loginId)]);
  if (assignments.length === 0 && !target) return null;
  const loginName = (id: string) => { const l = logins.get(id); return l ? loginIdentity(l) : null; };

  function who(a: CaptainAssignmentOverride) {
    if (a.loginId) {
      return <span>{t('Any captain on')}{' '}<Link to={`/captains/logins/${encodeURIComponent(a.loginId)}`}>{loginName(a.loginId) ?? a.loginId}</Link></span>;
    }
    if (a.runtime) {
      const runtime = a.model ? `${runtimeLabel(a.runtime)} (${a.model})` : runtimeLabel(a.runtime);
      return <span>{a.strategy === 'MostRemainingAllowance' ? t('Lowest usage of {{runtime}}', { runtime }) : t('Any {{runtime}}', { runtime })}</span>;
    }
    if (a.captainId) return <CaptainRef captainId={a.captainId} captains={captains} />;
    return <span className="text-dim">{t('Automatic')}</span>;
  }

  return (
    <div className="card voyage-assignments-card">
      <h3 title={t('Who this voyage asked to run its work, by employee. Strict assignments wait for their match; the others fall back to the usual routing when it is busy.')}>{t('Captain Assignments')}</h3>
      <div style={{ display: 'grid', gap: 8 }}>
        {target && (
          <div data-testid="voyage-default-target">
            <span className="text-muted" style={{ fontSize: 12 }}>{t('Every mission')}</span>
            <div>{describeCaptainTarget(target, t, { loginName, captainName: (id) => captains.find((c) => c.id === id)?.name })}</div>
          </div>
        )}
        {assignments.map((a, index) => (
          <div key={`${a.employeeName}-${index}`} data-testid="voyage-assignment">
            <span className="text-muted" style={{ fontSize: 12 }}><EmployeeRef name={a.employeeName} id={a.employeeId} /></span>
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', flexWrap: 'wrap' }}>
              {who(a)}
              {a.strategy && a.strategy !== 'MostRemainingAllowance' && <span className="text-muted" style={{ fontSize: 11 }}>{t(STRATEGY_TEXT[a.strategy])}</span>}
              {a.strictCaptain
                ? <span className="text-muted">{t('Strict: waits for this match')}</span>
                : a.fallbackTier
                  ? <span className="text-muted" style={{ fontSize: 11 }} title={t('Lowest capability tier dispatch may fall back to when this captain is busy.')}>{t('fallback: {{tier}}', { tier: t(a.fallbackTier) })}</span>
                  : null}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
