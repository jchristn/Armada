import type { A2APeer, Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { peerScope } from '../../lib/peers';
import EmployeeRef from '../employees/EmployeeRef';

/** Which employees a peer can send tasks to now, and which it names that are not exposed. */
export default function PeerScopeText({ scope, employees }: { scope: Pick<A2APeer, 'employees' | 'duties'>; employees: readonly Employee[] }) {
  const { t } = useLocale();
  const { reachable, hidden } = peerScope(scope, employees);
  const names = (list: Employee[]) => <ul className="peer-scope-names">{list.map((employee) => <li key={employee.id}><EmployeeRef name={employee.name} id={employee.id} /></li>)}</ul>;
  return (
    <div className="peer-scope">
      {reachable.length === 0 ? <p>{t('It can send tasks to nobody now.')}</p> : <><p>{t('It can send tasks to:')}</p>{names(reachable)}</>}
      {hidden.length > 0 && <><p className="text-dim">{t('In its list, but not exposed, so it cannot reach them:')}</p>{names(hidden)}</>}
    </div>
  );
}
