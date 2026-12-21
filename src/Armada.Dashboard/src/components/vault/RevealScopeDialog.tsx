import { useEffect, useState } from 'react';
import { apiErrorMessage, enumerateSecrets, getRevealScope, setRevealScope } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Credential, RevealScope, Secret } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';
import { ErrorState, LoadingState } from '../shared/StateBlocks';

const MAX_SECRETS = 100;

/** Choose the secrets that a personal token may read, so that a script gets only what it needs. */
export default function RevealScopeDialog({ credential, onClose, onSaved }: { credential: Credential; onClose: () => void; onSaved: (scope: RevealScope) => void }) {
  const { t, formatDateTime } = useLocale();
  const [secrets, setSecrets] = useState<Secret[] | null>(null);
  const [scope, setScope] = useState<RevealScope | null>(null);
  const [chosen, setChosen] = useState<string[]>([]);
  const [filter, setFilter] = useState('');
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const name = credential.name || credential.id;

  useEffect(() => {
    let active = true;
    Promise.all([listAll(enumerateSecrets), getRevealScope(credential.id)]).then(([page, read]) => {
      if (!active) return;
      setSecrets(page.objects);
      setScope(read);
      setChosen(read.secrets.map((row) => row.secretId));
    }).catch((err: unknown) => { if (active) setLoadError(apiErrorMessage(err, t('The secrets could not be read.'))); });
    return () => { active = false; };
  }, [credential.id, t]);

  async function save() {
    try {
      setBusy(true);
      setError('');
      onSaved(await setRevealScope(credential.id, chosen));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The change could not be saved.')));
      setBusy(false);
    }
  }

  const shown = (secrets ?? []).filter((secret) => secret.name.toLowerCase().includes(filter.trim().toLowerCase()));
  const suspended = scope?.secrets.some((row) => row.suspended) ?? false;
  return (
    <DialogShell open title={t('Secrets that {{name}} can read', { name })} onClose={onClose} dismissible={!busy}
      subtitle={t('Whoever has this token can read the values you tick, without a password or a reason. Each read is recorded.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void save()} disabled={busy || !scope || chosen.length > MAX_SECRETS}>{busy ? t('Saving...') : chosen.length === 0 ? t('Save: it reads nothing') : t('{count, plural, one {Save: it reads # secret} other {Save: it reads # secrets}}', { count: chosen.length })}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {loadError ? <ErrorState message={loadError} /> : !secrets || !scope ? <LoadingState /> : secrets.length === 0 ? <p className="text-dim">{t('The vault is empty. Add a secret first, in Settings > Security > Vault.')}</p> : (
        <>
          {suspended && <p className="alert alert-warning" role="note">{t('The person who gave this is no longer an administrator, so the token reads nothing now. Save to give it again in your name.')}</p>}
          {secrets.length > 10 && <label className="form-field"><span>{t('Filter by name')}</span><input type="search" value={filter} onChange={(event) => setFilter(event.target.value)} /></label>}
          <ul className="secret-choices">
            {shown.map((secret) => {
              const row = scope.secrets.find((entry) => entry.secretId === secret.id);
              return (
                <li key={secret.id}>
                  <label className="checkbox-row"><input type="checkbox" checked={chosen.includes(secret.id)} disabled={busy} onChange={(event) => setChosen(event.target.checked ? [...chosen, secret.id] : chosen.filter((id) => id !== secret.id))} /> <span>{secret.name}</span></label>
                  {row?.lastRevealedUtc && <span className="text-dim">{t('Last read {{time}}', { time: formatDateTime(row.lastRevealedUtc) })}</span>}
                </li>
              );
            })}
          </ul>
          {shown.length === 0 && <p className="text-dim">{t('No secret has that name.')}</p>}
        </>
      )}
    </DialogShell>
  );
}
