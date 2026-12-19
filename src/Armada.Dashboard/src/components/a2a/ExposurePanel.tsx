import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { cardUrl, EXPOSURE_TEXT, knownExposure } from '../../lib/exposure';
import CopyButton from '../shared/CopyButton';
import { LoadingState } from '../shared/StateBlocks';
import ExposureDialog from './ExposureDialog';
import ReachText from './ReachText';
import TryItPanel from './TryItPanel';
import { useActivePeers } from './useActivePeers';

/** Who can reach an employee over A2A, at which address, the way to change it, and a message to try it with. */
export default function ExposurePanel({ employee, canChange, onChanged }: { employee: Employee; canChange: boolean; onChanged?: (employee: Employee) => void }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [changing, setChanging] = useState(false);
  const peers = useActivePeers();
  const exposure = knownExposure(employee.exposure);
  const url = employee.handle ? cardUrl(window.location.origin, employee.tenantId ?? 'default', employee.handle) : null;

  return (
    <>
      <section className="card" aria-labelledby="agent-reach">
        <div className="authority-sections-head">
          <h3 id="agent-reach">{t('Reach from outside')} <span className={`tag exposure-${exposure.toLowerCase()}`}>{t(EXPOSURE_TEXT[exposure])}</span></h3>
          {canChange && <button type="button" className="btn btn-sm" onClick={() => setChanging(true)} title={t('You see who could reach it before anything changes.')}>{t('Change exposure')}</button>}
        </div>
        {peers === undefined ? <LoadingState /> : <ReachText employee={employee} exposure={exposure} peers={peers} />}
        <p className="reach-links">
          <Link to={`/employees/${encodeURIComponent(employee.id)}?tab=authority`}>{t('See what it may do alone')}</Link>
          <Link to="/organization?tab=peers">{t('See peers')}</Link>
        </p>
        {exposure !== 'None' && url && (
          <div className="card-address">
            <span className="text-dim">{t('Address of its card')}</span> <code>{url}</code> <CopyButton text={url} title={t('Copy the address of the card.')} />
          </div>
        )}
      </section>
      {exposure !== 'None' && employee.handle && (
        <section className="card" aria-labelledby="agent-try">
          <h3 id="agent-try">{t('Try it')}</h3>
          <TryItPanel employee={employee} />
        </section>
      )}
      {changing && <ExposureDialog employee={employee} onClose={() => setChanging(false)} onChanged={(saved) => {
        setChanging(false);
        pushToast('success', t('{{name}} is now: {{exposure}}.', { name: saved.name, exposure: t(EXPOSURE_TEXT[knownExposure(saved.exposure)]) }));
        onChanged?.(saved);
      }} />}
    </>
  );
}
