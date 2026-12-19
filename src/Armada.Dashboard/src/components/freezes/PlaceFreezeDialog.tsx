import { useEffect, useId, useState } from 'react';
import { apiErrorMessage, createFreeze, previewFreeze } from 'armada-ai-client';
import type { FreezeDetail, FreezePreview, FreezeScope } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { FREEZE_SCOPE_TEXT } from '../../lib/freezes';
import DialogShell from '../shared/DialogShell';
import LoadingIndicator from '../shared/LoadingIndicator';
import FreezeWorkList from './FreezeWorkList';

interface PlaceFreezeDialogProps {
  /** What can be frozen from here, the suggested one first. */
  scopes: FreezeScope[];
  /** The employee or the lineage, for the scopes that name one. */
  scopeId?: string | null;
  /** Its name, for the title. */
  name?: string | null;
  onClose: () => void;
  onPlaced: (placed: FreezeDetail) => void;
}

/** Stop work until a person releases it. It shows what would stop before anything does. */
export default function PlaceFreezeDialog({ scopes, scopeId, name, onClose, onPlaced }: PlaceFreezeDialogProps) {
  const { t } = useLocale();
  const id = useId();
  const [scope, setScope] = useState<FreezeScope>(scopes[0]);
  const [cancel, setCancel] = useState(false);
  const [reason, setReason] = useState('');
  const [preview, setPreview] = useState<FreezePreview | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const target = scope === 'Tenant' || scope === 'Server' ? null : scopeId ?? null;

  useEffect(() => {
    let active = true;
    setPreview(null);
    setError('');
    previewFreeze({ scope, scopeId: target, cancel })
      .then((next) => { if (active) setPreview(next); })
      .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('What would stop could not be read.'))); });
    return () => { active = false; };
  }, [scope, target, cancel, t]);

  async function place() {
    setBusy(true);
    setError('');
    try {
      onPlaced(await createFreeze({ scope, scopeId: target, cancel, reason: reason.trim() }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Nothing was frozen.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={name ? t('Freeze {{name}}', { name }) : t('Freeze work')} subtitle={t('New work waits until a person releases the freeze.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-danger" onClick={() => void place()} disabled={busy || !reason.trim()} title={reason.trim() ? t('Hold the work back until a person releases it.') : t('Write a reason first.')}>{busy ? t('Working...') : t('Freeze')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {scopes.length > 1 && (
        <div className="form-group">
          <label htmlFor={`${id}-scope`}>{t('What to freeze')}</label>
          <select id={`${id}-scope`} value={scope} onChange={(e) => setScope(e.target.value as FreezeScope)}>
            {scopes.map((option) => <option key={option} value={option}>{t(FREEZE_SCOPE_TEXT[option])}</option>)}
          </select>
        </div>
      )}
      <label className="checkbox-row"><input type="checkbox" checked={cancel} onChange={(e) => setCancel(e.target.checked)} /> <span>{t('Also stop what runs now. What it did so far is kept.')}</span></label>
      <div className="form-group">
        <label htmlFor={`${id}-reason`}>{t('Reason')}</label>
        <input id={`${id}-reason`} value={reason} maxLength={500} required onChange={(e) => setReason(e.target.value)} placeholder={t('For example: the release must wait.')} title={t('Everybody who finds their work waiting reads this.')} />
      </div>
      <h4>{t('What this stops')}</h4>
      {preview ? <FreezeWorkList work={preview.work} /> : !error && <LoadingIndicator compact label={t('Loading...')} />}
    </DialogShell>
  );
}
