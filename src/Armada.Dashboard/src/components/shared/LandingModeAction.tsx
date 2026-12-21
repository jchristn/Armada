import { useState } from 'react';
import { getMissionLandingPreview, getVessel, getVesselLandingPreview, setVesselLandingMode, setVoyageLandingMode } from 'armada-ai-client';
import type { LandingPreviewResult } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { findLandingMode, getLandingModes, getVoyageLandingModes } from '../../lib/vesselForm';
import { setupLandingWorkingDirectoryError } from '../../lib/setupLanding';
import DialogShell from './DialogShell';

interface Props {
  issueCode: string;
  preview: LandingPreviewResult;
  onSaved: () => void | Promise<void>;
}

/** The same permission-gated action and dialog on every landing preview. */
export default function LandingModeAction({ issueCode, preview, onSaved }: Props) {
  const { isAdmin, isTenantAdmin } = useAuth();
  const { t } = useLocale();
  const [open, setOpen] = useState(false);
  const [current, setCurrent] = useState(preview);
  const [mode, setMode] = useState('MergeAndPush');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const voyage = current.effectiveLandingModeSource === 'Voyage';
  const modes = voyage ? getVoyageLandingModes(t) : getLandingModes(t);

  if (issueCode !== 'manual_landing_only' || !(isAdmin || isTenantAdmin) || !preview.effectiveLandingModeSource) return null;

  const refresh = () => preview.missionId
    ? getMissionLandingPreview(preview.missionId)
    : getVesselLandingPreview(preview.vesselId, preview.sourceBranch);

  async function save() {
    setBusy(true);
    setError('');
    try {
      // Recheck the deciding level before writing: another operator may have changed it since this card loaded.
      const fresh = await refresh();
      if (!fresh || !fresh.effectiveLandingModeSource) throw new Error(t('Landing preview is not available. Reload the page and try again.'));
      if (fresh.effectiveLandingModeSource !== current.effectiveLandingModeSource || fresh.voyageId !== current.voyageId || fresh.effectiveLandingMode !== current.effectiveLandingMode) {
        setCurrent(fresh);
        throw new Error(t('The landing settings changed. Review the current source before saving again.'));
      }
      if (mode === 'LocalMerge') {
        const vessel = await getVessel(fresh.vesselId);
        const invalid = setupLandingWorkingDirectoryError(mode, vessel.workingDirectory || '')
          || (!vessel.localPath?.trim() ? 'Local Merge needs a local path.' : null);
        if (invalid) throw new Error(t(invalid));
      }
      let saved: { landingMode: string | null };
      if (fresh.effectiveLandingModeSource === 'Voyage') {
        if (!fresh.voyageId) throw new Error(t('Landing preview is not available. Reload the page and try again.'));
        saved = await setVoyageLandingMode(fresh.voyageId, mode || null);
      } else {
        saved = await setVesselLandingMode(fresh.vesselId, mode || null);
      }
      if (!saved || saved.landingMode !== (mode || null)) throw new Error(t('Failed to save landing mode.'));
      await onSaved();
      setOpen(false);
    } catch (e) {
      setError(e instanceof Error ? e.message : t('Failed to save landing mode.'));
    } finally {
      setBusy(false);
    }
  }

  return <>
    <button type="button" className="btn btn-sm" onClick={() => { setCurrent(preview); setMode('MergeAndPush'); setError(''); setOpen(true); }}>
      {t('Set landing mode')}
    </button>
    <DialogShell open={open} title={t('Set landing mode')} onClose={() => { if (!busy) setOpen(false); }} dismissible={!busy}
      footer={<>
        <button type="button" className="btn" disabled={busy} onClick={() => setOpen(false)}>{t('Cancel')}</button>
        <button type="button" className="btn btn-primary" disabled={busy} onClick={() => { void save(); }}>{t('Save')}</button>
      </>}>
      <p>{voyage
        ? t('The landing mode comes from this voyage. This change affects every mission of the voyage.')
        : current.effectiveLandingModeSource === 'Vessel'
          ? t('The landing mode comes from this vessel. This change affects every mission on the vessel without a voyage override.')
          : t('The landing mode comes from the server default. This saves an override on this vessel for missions without a voyage override; the server default stays unchanged.')}</p>
      <p>{t('Saving does not land finished work or release a held landing. Use the existing Land action afterwards.')}</p>
      <label className="form-group">
        <span>{t('Landing mode')}</span>
        <select value={mode} onChange={e => setMode(e.target.value)} disabled={busy}>
          {modes.map(option => <option key={option.value} value={option.value}>{option.label}</option>)}
        </select>
      </label>
      <p className="text-dim">{findLandingMode(modes, mode).description}</p>
      {error && <div role="alert" className="error-message">{error}</div>}
    </DialogShell>
  </>;
}
