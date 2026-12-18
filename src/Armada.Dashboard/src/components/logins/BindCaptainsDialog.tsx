import { useEffect, useState } from 'react';
import { apiErrorMessage, listCaptains, updateCaptain } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import { useLocale } from '../../context/LocaleContext';
import type { Captain, Harbor, RuntimeLogin } from 'armada-ai-client/types/models';
import { captainLoginText, loginFailureText, loginHostLabel, loginIdentity, runtimeLabel } from '../../lib/runtimeLogins';
import { canBindCaptain, captainLaunchHost } from '../../lib/loginsTab';
import DialogShell from '../shared/DialogShell';
import LoadingIndicator from '../shared/LoadingIndicator';
import './LoginsPages.css';

interface BindCaptainsDialogProps {
  login: RuntimeLogin | null;
  hostLabel: string;
  /** Harbors, so a captain that launches elsewhere names its Harbor rather than its id. */
  harbors?: Pick<Harbor, 'id' | 'name'>[];
  onClose: () => void;
  /** Called after the binds, with how many captains were bound and how many failed. */
  onBound: (bound: number, failed: number) => void;
}

/**
 * Bind captains to a login: lists the captains of the login's harness, enables only those that launch on the login's
 * host, and sets their LoginId. Captains already on another login show it, so moving them is a visible choice.
 */
export default function BindCaptainsDialog({ login, hostLabel, harbors = [], onClose, onBound }: BindCaptainsDialogProps) {
  const { t } = useLocale();
  const [captains, setCaptains] = useState<Captain[] | null>(null);
  const [selected, setSelected] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!login) return;
    let live = true;
    setCaptains(null);
    setSelected([]);
    setError('');
    listAll(listCaptains).then((result) => {
      if (!live) return;
      const list = result.objects.filter((c) => c.runtime === login.runtime && c.loginId !== login.id);
      setCaptains(list);
      // One captain that can take the login is the common case: choose it so Bind is one click away.
      const bindable = list.filter((c) => canBindCaptain(c, login));
      if (bindable.length === 1) setSelected([bindable[0].id]);
    }).catch((err: unknown) => { if (live) { setCaptains([]); setError(apiErrorMessage(err, t('Failed to load captains.'))); } });
    return () => { live = false; };
  }, [login, t]);

  if (!login) return null;

  async function bind() {
    if (!login) return;
    setBusy(true);
    setError('');
    let failed = 0;
    let lastError = '';
    for (const id of selected) {
      try { await updateCaptain(id, { loginId: login.id }); } catch (err: unknown) {
        failed++;
        lastError = loginFailureText(err, t('Save failed.'), t);
      }
    }
    setBusy(false);
    if (failed > 0) setError(t('{{failed}} of {{total}} captains could not be bound: {{message}}', { failed, total: selected.length, message: lastError }));
    onBound(selected.length - failed, failed);
    if (failed === 0) onClose();
  }

  const list = captains ?? [];
  return (
    <DialogShell
      open
      title={t('Bind captains to {{name}}', { name: loginIdentity(login) })}
      subtitle={t('{{runtime}} captains that launch on {{host}} can run as this login.', { runtime: runtimeLabel(login.runtime), host: hostLabel })}
      onClose={onClose}
      dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn btn-primary" disabled={busy || selected.length === 0} onClick={() => void bind()}>{busy ? t('Saving...') : t('{count, plural, one {Bind # captain} other {Bind # captains}}', { count: selected.length })}</button>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
        </>
      )}
    >
      {captains === null ? <LoadingIndicator compact label={t('Loading captains...')} /> : list.length === 0 ? (
        <p className="text-dim">{t('No other {{runtime}} captains. Create one on the Captains tab first.', { runtime: runtimeLabel(login.runtime) })}</p>
      ) : (
        <fieldset className="wizard-choices">
          <legend className="sr-only">{t('Captains')}</legend>
          {list.map((c) => {
            const ok = canBindCaptain(c, login);
            return (
              <label key={c.id} className={`wizard-choice${selected.includes(c.id) ? ' selected' : ''}${ok ? '' : ' disabled'}`}>
                <input
                  type="checkbox"
                  disabled={!ok}
                  checked={selected.includes(c.id)}
                  onChange={(e) => setSelected((s) => (e.target.checked ? [...s, c.id] : s.filter((x) => x !== c.id)))}
                />
                <span>
                  <strong>{c.name}</strong>
                  <span className="text-dim">
                    {ok ? t('Now: {{login}}', { login: captainLoginText(c, t) })
                      : t('Launches on another host ({{host}}); bind a login there instead.', { host: loginHostLabel(captainLaunchHost(c) || null, harbors, t) })}
                  </span>
                </span>
              </label>
            );
          })}
        </fieldset>
      )}
      {error && <p className="alert alert-error" role="alert">{error}</p>}
    </DialogShell>
  );
}
