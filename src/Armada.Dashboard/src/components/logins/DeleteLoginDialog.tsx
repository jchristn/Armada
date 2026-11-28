import { useEffect, useState } from 'react';
import { apiErrorMessage, deleteRuntimeLogin, listRuntimeLoginCaptains, listRuntimeLogins } from '../../api/client';
import { useLocale } from '../../context/LocaleContext';
import type { Captain, RuntimeLogin, RuntimeLoginDeleteResult } from '../../types/models';
import { loginIdentity, runtimeLoginErrorDetail, runtimeLoginErrorText } from '../../lib/runtimeLogins';
import { replacementLogins } from '../../lib/loginsTab';
import DialogShell from '../shared/DialogShell';
import LoadingIndicator from '../shared/LoadingIndicator';
import './LoginsPages.css';

interface DeleteLoginDialogProps {
  login: RuntimeLogin | null;
  onClose: () => void;
  onDeleted: (result: RuntimeLoginDeleteResult) => void;
}

/** Most bound captains the dialog names; the rest are counted. */
const NAMED_CAPTAINS = 100;

/**
 * Confirms deleting a login. When captains are bound it names them and asks where they go: to another login of the
 * same harness and host, or back to the host default login. The delete sends exactly that choice.
 */
export default function DeleteLoginDialog({ login, onClose, onDeleted }: DeleteLoginDialogProps) {
  const { t } = useLocale();
  const [captains, setCaptains] = useState<Captain[] | null>(null);
  const [captainTotal, setCaptainTotal] = useState(0);
  const [replacements, setReplacements] = useState<RuntimeLogin[]>([]);
  const [choice, setChoice] = useState<'unbind' | 'reassign'>('unbind');
  const [replacementId, setReplacementId] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!login) return;
    let live = true;
    setCaptains(null);
    setError('');
    setChoice('unbind');
    setReplacementId('');
    Promise.all([
      listRuntimeLoginCaptains(login.id, 1, NAMED_CAPTAINS),
      listRuntimeLogins({ runtime: login.runtime, harborId: login.harborId ?? undefined, admiralHostOnly: login.harborId ? undefined : true, pageSize: 1000 }),
    ]).then(([bound, same]) => {
      if (!live) return;
      setCaptains(bound.objects ?? []);
      setCaptainTotal(bound.totalRecords ?? (bound.objects ?? []).length);
      setReplacements(replacementLogins(same.objects ?? [], login));
    }).catch((err: unknown) => {
      if (!live) return;
      setCaptains([]);
      setError(apiErrorMessage(err, t('Could not load the captains bound to this login.')));
    });
    return () => { live = false; };
  }, [login, t]);

  if (!login) return null;
  const bound = captains ?? [];
  const hasCaptains = captainTotal > 0;

  async function confirm() {
    if (!login) return;
    if (hasCaptains && choice === 'reassign' && !replacementId) { setError(t('Choose the login the captains move to.')); return; }
    setBusy(true);
    setError('');
    try {
      const result = await deleteRuntimeLogin(login.id, hasCaptains
        ? (choice === 'reassign' ? { replacementLoginId: replacementId } : { unbind: true })
        : {});
      onDeleted(result ?? { loginId: login.id, captainIds: [] });
    } catch (err: unknown) {
      const detail = runtimeLoginErrorDetail(err);
      const known = detail ? runtimeLoginErrorText(detail.code) : null;
      setError(known ? t(known) : apiErrorMessage(err, t('Delete failed.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <DialogShell
      open
      title={t('Delete login {{name}}', { name: loginIdentity(login) })}
      onClose={onClose}
      dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn btn-danger" onClick={() => void confirm()} disabled={busy || captains === null}>{busy ? t('Deleting...') : t('Delete login')}</button>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
        </>
      )}
    >
      {captains === null ? <LoadingIndicator compact label={t('Loading the captains bound to this login...')} /> : (
        <div className="delete-login">
          <p>{t('Armada stops tracking this login. The CLI\'s files on the host are not deleted. This cannot be undone.')}</p>
          {hasCaptains ? (
            <>
              <p><strong>{t('{{count}} captain(s) run as this login:', { count: captainTotal })}</strong></p>
              <ul className="delete-login-captains">
                {bound.map((c) => <li key={c.id}>{c.name} <span className="mono text-dim">{c.id}</span></li>)}
                {captainTotal > bound.length && <li className="text-dim">{t('and {{count}} more', { count: captainTotal - bound.length })}</li>}
              </ul>
              <fieldset className="delete-login-choice">
                <legend>{t('Where should these captains go?')}</legend>
                <label className="checkbox-row">
                  <input type="radio" name="delete-login-choice" checked={choice === 'unbind'} onChange={() => setChoice('unbind')} />
                  <span>{t('Back to the host default login')}</span>
                </label>
                <label className="checkbox-row">
                  <input type="radio" name="delete-login-choice" checked={choice === 'reassign'} onChange={() => setChoice('reassign')} disabled={replacements.length === 0} />
                  <span>{replacements.length === 0 ? t('Move to another login (none on this harness and host)') : t('Move to another login')}</span>
                </label>
                {choice === 'reassign' && (
                  <select aria-label={t('Replacement login')} value={replacementId} onChange={(e) => setReplacementId(e.target.value)}>
                    <option value="">{t('Choose a login...')}</option>
                    {replacements.map((r) => <option key={r.id} value={r.id}>{loginIdentity(r)}{r.accountEmail && r.accountEmail !== r.name ? ` (${r.name})` : ''}</option>)}
                  </select>
                )}
              </fieldset>
            </>
          ) : <p className="text-dim">{t('No captains run as this login.')}</p>}
          {error && <p className="alert alert-error" role="alert">{error}</p>}
        </div>
      )}
    </DialogShell>
  );
}
