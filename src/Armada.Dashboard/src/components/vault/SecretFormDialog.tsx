import { useState, type FormEvent } from 'react';
import { apiErrorMessage, createSecret, updateSecret } from 'armada-ai-client';
import type { Secret, SecretKind } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { SECRET_KIND_TEXT, SECRET_KINDS, secretNameError } from '../../lib/secrets';
import DialogShell from '../shared/DialogShell';

export type SecretFormMode = 'create' | 'edit' | 'replace';

interface SecretFormDialogProps {
  mode: SecretFormMode;
  /** The stored secret, when one is edited or its value is replaced. */
  secret?: Secret;
  onClose: () => void;
  onSaved: (secret: Secret) => void;
}

/** Add a secret, rename and describe it, or replace its value. A value is typed here and never read back. */
export default function SecretFormDialog({ mode, secret, onClose, onSaved }: SecretFormDialogProps) {
  const { t } = useLocale();
  const [name, setName] = useState(secret?.name ?? '');
  const [kind, setKind] = useState<SecretKind>(secret?.kind ?? 'Token');
  const [description, setDescription] = useState(secret?.description ?? '');
  const [value, setValue] = useState('');
  const [visible, setVisible] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const nameProblem = mode !== 'replace' && name ? secretNameError(name) : null;
  const ready = (mode === 'replace' || (!!name.trim() && !nameProblem)) && (mode === 'edit' || value.length > 0);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!ready) return;
    try {
      setBusy(true);
      setError('');
      onSaved(mode === 'create' ? await createSecret(name.trim(), value, kind, description.trim() || undefined)
        : await updateSecret(secret?.id ?? '', mode === 'replace' ? { value } : { name: name.trim(), description: description.trim() }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The secret could not be saved.')));
      setBusy(false);
    }
  }

  const title = mode === 'create' ? t('Add a secret') : mode === 'edit' ? t('Edit {{name}}', { name: secret?.name ?? '' }) : t('Replace the value of {{name}}', { name: secret?.name ?? '' });
  return (
    <DialogShell open title={title} onClose={onClose} dismissible={!busy}
      subtitle={mode === 'replace' ? t('Everything in Armada that uses this secret uses the new value from now on. The old value cannot be read again.') : mode === 'create' ? t('Armada encrypts the value. It is shown again only to somebody who gives a reason.') : undefined}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="secret-form" className="btn btn-primary" disabled={!ready || busy}>{busy ? t('Saving...') : mode === 'replace' ? t('Replace value') : t('Save')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="secret-form" className="form-stack" onSubmit={(event) => void submit(event)} autoComplete="off">
        {mode !== 'replace' && (
          <>
            <label className="form-field">
              <span>{t('Name')}</span>
              <input type="text" value={name} onChange={(event) => setName(event.target.value)} disabled={busy} required aria-invalid={!!nameProblem} aria-describedby="secret-name-help" />
              <span id="secret-name-help" className={nameProblem ? 'form-error' : 'text-dim'}>{nameProblem ? t(nameProblem) : t('Scripts ask for the secret by this name.')}</span>
            </label>
            {mode === 'create' && (
              <label className="form-field">
                <span>{t('Kind')}</span>
                <select value={kind} onChange={(event) => setKind(event.target.value as SecretKind)} disabled={busy}>{SECRET_KINDS.map((option) => <option key={option} value={option}>{t(SECRET_KIND_TEXT[option])}</option>)}</select>
              </label>
            )}
            <label className="form-field"><span>{t('Description (optional)')}</span><input type="text" value={description} onChange={(event) => setDescription(event.target.value)} disabled={busy} /></label>
          </>
        )}
        {mode !== 'edit' && (
          <>
            <label className="form-field">
              <span>{mode === 'replace' ? t('New value') : t('Value')}</span>
              <textarea rows={3} className={`mono${visible ? '' : ' is-masked'}`} value={value} onChange={(event) => setValue(event.target.value)} disabled={busy} required autoComplete="off" spellCheck={false} maxLength={65536} />
              {mode === 'replace' && secret?.kind === 'PeerCredential' && <span className="text-dim">{t('The credential of a peer begins with {{prefix}}. Give the peer the new one, because the old one stops working.', { prefix: 'armada_peer_' })}</span>}
            </label>
            <label className="checkbox-row"><input type="checkbox" checked={visible} onChange={(event) => setVisible(event.target.checked)} /> {t('Show what I type')}</label>
          </>
        )}
      </form>
    </DialogShell>
  );
}
