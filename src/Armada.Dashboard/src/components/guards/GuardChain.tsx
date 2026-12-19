import { Link } from 'react-router-dom';
import type { GuardAct } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { lineageHref } from '../../lib/lineages';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import EmployeeRef from '../employees/EmployeeRef';

const ACT_KIND_TEXT: Record<GuardAct['kind'], string> = { Lineage: 'Started', Mission: 'Mission', Turn: 'Answer' };

/** The acts that led to a trip, oldest first. */
export default function GuardChain({ acts }: { acts: readonly GuardAct[] }) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const employeeName = useEmployeeNames(acts.map((act) => act.employeeId));
  return (
    <ol className="lineage-timeline">
      {acts.map((act) => {
        const href = act.kind === 'Mission' ? `/missions/${encodeURIComponent(act.id)}` : act.kind === 'Lineage' ? lineageHref(act.id) : null;
        return (
          <li key={`${act.kind}-${act.id}`}>
            <time dateTime={act.createdUtc} title={formatDateTime(act.createdUtc)}>{formatRelativeTime(act.createdUtc)}</time>
            <div>
              <strong>{t(ACT_KIND_TEXT[act.kind] ?? act.kind)}</strong>
              {href ? <Link to={href}>{act.title || act.id}</Link> : <span>{act.title}</span>}
              {act.employeeId && <EmployeeRef name={employeeName(act.employeeId) ?? act.employeeId} id={act.employeeId} />}
              {act.hop != null && <span className="text-dim">{t('Hop {{hop}}', { hop: act.hop })}</span>}
            </div>
          </li>
        );
      })}
    </ol>
  );
}
