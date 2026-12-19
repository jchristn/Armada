import { useId, useState } from 'react';
import { apiErrorMessage, setEmployeeExposure } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { EXPOSURE_TEXT, EXPOSURES, isWider, knownExposure, type Exposure } from '../../lib/exposure';
import DialogShell from '../shared/DialogShell';
import { LoadingState } from '../shared/StateBlocks';
import ReachText from './ReachText';
import { useActivePeers } from './useActivePeers';
import { useMayDoAlone } from './useMayDoAlone';

const SAVE_TEXT: Record<Exposure, string> = { None: 'Stop exposing it', Tenant: 'Expose it to your tenant and its peers', Public: 'Make its card public' };

/** Choose who outside Armada may reach an employee. It says who that is, and what they can do, before anything changes. */
export default function ExposureDialog({ employee, onClose, onChanged }: { employee: Employee; onClose: () => void; onChanged: (employee: Employee) => void }) {
  const { t } = useLocale();
  const name = useId();
  const current = knownExposure(employee.exposure);
  const [chosen, setChosen] = useState<Exposure>(current);
  const [sure, setSure] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const peers = useActivePeers();
  const alone = useMayDoAlone(employee.id);
  const askSure = chosen === 'Public' && isWider(chosen, current);
  const ready = chosen !== current && (!askSure || sure);

  async function save() {
    try {
      setSaving(true);
      setError('');
      onChanged(await setEmployeeExposure(employee.id, chosen));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The exposure could not be changed.')));
      setSaving(false);
    }
  }

  return (
    <DialogShell open title={t('Who can reach {{name}} from outside?', { name: employee.name })} onClose={onClose} dismissible={!saving}
      subtitle={t('Now: {{exposure}}. Nothing changes until you press the button below.', { exposure: t(EXPOSURE_TEXT[current]) })}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
          <button type="button" className={`btn ${isWider(chosen, current) || chosen === current ? 'btn-primary' : 'btn-danger'}`} onClick={() => void save()} disabled={!ready || saving}>
            {saving ? t('Saving...') : chosen === current ? t('Choose another exposure') : t(SAVE_TEXT[chosen])}
          </button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <fieldset className="form-fieldset exposure-choices" disabled={saving}>
        <legend>{t('Exposure')}</legend>
        {EXPOSURES.map((exposure) => (
          <label key={exposure} className="checkbox-row">
            <input type="radio" name={name} value={exposure} checked={chosen === exposure} onChange={() => { setChosen(exposure); setSure(false); }} /> {t(EXPOSURE_TEXT[exposure])}
          </label>
        ))}
      </fieldset>
      <div aria-live="polite">{peers === undefined || alone === undefined ? <LoadingState /> : <ReachText employee={employee} exposure={chosen} peers={peers} alone={alone} />}</div>
      {askSure && (
        <label className="checkbox-row">
          <input type="checkbox" checked={sure} onChange={(event) => setSure(event.target.checked)} disabled={saving} /> {t('I want anybody to be able to read this card.')}
        </label>
      )}
    </DialogShell>
  );
}
