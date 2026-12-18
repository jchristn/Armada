import { Link } from 'react-router-dom';
import type { FreezeWork } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { heldWorkHref } from '../../lib/freezes';
import StatusBadge from '../shared/StatusBadge';

/** The work a freeze holds: the counts, and the first pieces by name. */
export default function FreezeWorkList({ work }: { work: FreezeWork }) {
  const { t } = useLocale();
  const items = [...work.running, ...work.held];
  const rest = work.heldCount + work.runningCount - items.length;
  return (
    <>
      <p>{t('{{held}} waiting, {{running}} running', { held: work.heldCount, running: work.runningCount })}</p>
      {items.length > 0 && (
        <ul className="freeze-work">
          {items.map((item) => {
            const href = heldWorkHref(item);
            return <li key={`${item.kind}:${item.id}`}>{href ? <Link to={href}>{item.title || item.id}</Link> : item.title || item.id} <StatusBadge status={item.status} /></li>;
          })}
        </ul>
      )}
      {rest > 0 && <p className="text-dim">{t('and {{count}} more', { count: rest })}</p>}
    </>
  );
}
