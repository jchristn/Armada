import { useEffect, useState } from 'react';
import { apiErrorMessage, drainRuntimeLogin, listRuntimeLoginCaptains } from '../../api/client';
import { useLocale } from '../../context/LocaleContext';
import type { Captain, RuntimeLogin, RuntimeLoginDrainResult } from '../../types/models';
import { loginIdentity, runtimeLoginErrorDetail, runtimeLoginErrorText } from '../../lib/runtimeLogins';
import DialogShell from '../shared/DialogShell';
import LoadingIndicator from '../shared/LoadingIndicator';
import './LoginsPages.css';

interface DrainLoginDialogProps {
  login: RuntimeLogin | null;
  onClose: () => void;
  onDrained: (result: RuntimeLoginDrainResult) => void;
}

/** Most captains the dialog names; the rest are counted. */
const NAMED_CAPTAINS = 100;

/**
 * Confirms draining a login and names exactly which captains stop taking new missions, so the operator sees the
 * effect before it happens. Running missions finish; Activate undoes it.
 */
export default function DrainLoginDialog({ login, onClose, onDrained }: DrainLoginDialogProps) {
  const { t } = useLocale();
  const [captains, setCaptains] = useState<Captain[] | null>(null);
  const [total, setTotal] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!login) return;
    let live = true;
    setCaptains(null);
    setError('');
    listRuntimeLoginCaptains(login.id, 1, NAMED_CAPTAINS).then((page) => {
      if (!live) return;
      setCaptains(page.objects ?? []);
      setTotal(page.totalRecords ?? (page.objects ?? []).length);
    }).catch((err: unknown) => {
      if (!live) return;
      setCaptains([]);
      setError(apiErrorMessage(err, t('Could not load the captains bound to this login.')));
    });
    return () => { live = false; };
  }, [login, t]);

  if (!login) return null;

  async function confirm() {
    if (!login) return;
    setBusy(true);
    setError('');
    try {
      onDrained(await drainRuntimeLogin(login.id));
    } catch (err: unknown) {
      const detail = runtimeLoginErrorDetail(err);
      const known = detail ? runtimeLoginErrorText(detail.code) : null;
      setError(known ? t(known) : apiErrorMessage(err, t('Save failed.')));
    } finally {
      setBusy(false);
    }
  }

  const list = captains ?? [];
  return (
    <DialogShell
      open
      title={t('Drain {{name}}', { name: loginIdentity(login) })}
      onClose={onClose}
      dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn btn-primary" onClick={() => void confirm()} disabled={busy || captains === null}>{busy ? t('Working...') : t('Drain login')}</button>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
        </>
      )}
    >
      {captains === null ? <LoadingIndicator compact label={t('Loading the captains bound to this login...')} /> : (
        <div className="delete-login">
          <p>{t('No new missions start on this login. Missions already running finish first. Activate it again at any time.')}</p>
          {total > 0 ? (
            <>
              <p><strong>{t('These captains stop taking new missions ({{count}}):', { count: total })}</strong></p>
              <ul className="delete-login-captains">
                {list.map((c) => <li key={c.id}>{c.name} <span className="mono text-dim">{c.id}</span></li>)}
                {total > list.length && <li className="text-dim">{t('and {{count}} more', { count: total - list.length })}</li>}
              </ul>
            </>
          ) : <p className="text-dim">{t('No captains run as this login, so no captain is affected.')}</p>}
          {error && <p className="alert alert-error" role="alert">{error}</p>}
        </div>
      )}
    </DialogShell>
  );
}
