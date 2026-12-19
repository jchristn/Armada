import { useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, releaseFreeze } from 'armada-ai-client';
import type { Freeze } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { FREEZE_SCOPE_TEXT } from '../../lib/freezes';
import DialogShell from '../shared/DialogShell';

/** End a freeze, so that the work it holds starts again. */
export default function ReleaseFreezeDialog({ freeze, onClose, onReleased }: { freeze: Freeze; onClose: () => void; onReleased: () => void }) {
  const { t } = useLocale();
  const noteId = useId();
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function release() {
    setBusy(true);
    setError('');
    try {
      await releaseFreeze(freeze.id, note.trim() || null);
      onReleased();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The freeze was not released.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={t('Release this freeze?')} subtitle={t('The work that waits starts again.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void release()} disabled={busy}>{busy ? t('Working...') : t('Release Freeze')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <p><strong>{t(FREEZE_SCOPE_TEXT[freeze.scope])}</strong>{freeze.subjectTitle && ` (${freeze.subjectTitle})`}: {freeze.reason}</p>
      {freeze.placedBy === 'Guard' && freeze.scope === 'Lineage' && <p>{t('It may use as much again before it is stopped. To give it another limit or to end it, answer it in Needs You.')} <Link to="/inbox" onClick={onClose}>{t('Open Needs You')}</Link></p>}
      <div className="form-group">
        <label htmlFor={noteId}>{t('Note (optional)')}</label>
        <input id={noteId} value={note} maxLength={500} onChange={(e) => setNote(e.target.value)} title={t('Why it may go on. It is kept with the freeze.')} />
      </div>
    </DialogShell>
  );
}
