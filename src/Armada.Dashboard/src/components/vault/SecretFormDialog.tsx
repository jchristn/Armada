import { useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, createSecretReference, updateSecret } from 'armada-ai-client';
import type { Secret, SecretKind, SecretProvider } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import {
  endOfDay, MIN_SECRET_LENGTH, SECRET_KIND_TEXT, SECRET_KINDS, SECRET_PROVIDER_TEXT, SECRET_PROVIDERS, SECRET_REFERENCE_TEXT, secretChange, secretDraft, secretDraftError, secretNameError, secretRequest, takesValue, type SecretDraft,
} from '../../lib/secrets';
import { useHarbors } from '../../lib/useHarbors';
import DialogShell from '../shared/DialogShell';

export type SecretFormMode = 'create' | 'edit' | 'replace';

interface SecretFormDialogProps {
  mode: SecretFormMode;
  /** The stored secret, when one is edited or its value is replaced. */
  secret?: Secret;
  /** What a new one starts with, such as the kind of a registry key. */
  start?: Partial<SecretDraft>;
  onClose: () => void;
  onSaved: (secret: Secret) => void;
}

/** Add a secret, change what is known about it, or replace its value. A value is typed here, goes into one request and is never read back. */
export default function SecretFormDialog({ mode, secret, start, onClose, onSaved }: SecretFormDialogProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<SecretDraft>(() => secretDraft(secret, mode === 'replace' ? { expires: '' } : start));
  const [value, setValue] = useState('');
  const [visible, setVisible] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const { harbors, harborName } = useHarbors();
  const change = (part: Partial<SecretDraft>) => setDraft((current) => ({ ...current, ...part }));
  const creating = mode === 'create';
  const asksValue = mode === 'replace' || (creating && takesValue(draft));
  const nameProblem = mode !== 'replace' && draft.name ? secretNameError(draft.name) : null;
  const problem = mode === 'replace' ? (value.trim().length < MIN_SECRET_LENGTH ? 'Enter at least 8 characters. A shorter value cannot be removed from logs safely.' : null)
    : secretDraftError(draft, creating ? value.trim().length : MIN_SECRET_LENGTH);
  const reference = draft.provider === 'Stored' ? null : SECRET_REFERENCE_TEXT[draft.provider];
  // A value that the chosen place does not take does not wait in the form.
  useEffect(() => { if (!asksValue) setValue(''); }, [asksValue]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    try {
      setBusy(true);
      setError('');
      onSaved(creating ? await createSecretReference({ ...secretRequest(draft), ...(asksValue ? { value } : {}) })
        : await updateSecret(secret?.id ?? '', mode === 'replace' ? { value, ...(draft.expires ? { expiresUtc: endOfDay(draft.expires) } : {}) } : secretChange(draft, secret as Secret)));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The secret could not be saved.')));
      setBusy(false);
    }
  }

  const title = creating ? t('Add a secret') : mode === 'edit' ? t('Edit {{name}}', { name: secret?.name ?? '' }) : t('Replace the value of {{name}}', { name: secret?.name ?? '' });
  return (
    <DialogShell open title={title} onClose={onClose} dismissible={!busy}
      subtitle={mode === 'replace' ? t('Everything in Armada that uses this secret uses the new value from now on. The old value cannot be read again.') : creating ? t('Nobody receives it until you give it to an employee. A value that Armada keeps is encrypted.') : undefined}
      footer={(
        <>
          {problem && (draft.name || value) && <span className="text-dim">{t(problem)}</span>}
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="secret-form" className="btn btn-primary" disabled={!!problem || busy}>{busy ? t('Saving...') : mode === 'replace' ? t('Replace value') : t('Save')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="secret-form" className="form-stack" onSubmit={(event) => void submit(event)} autoComplete="off">
        {mode !== 'replace' && (
          <>
            <label className="form-field">
              <span>{t('Name')}</span>
              <input type="text" value={draft.name} onChange={(event) => change({ name: event.target.value })} disabled={busy} required aria-invalid={!!nameProblem} aria-describedby="secret-name-help" />
              <span id="secret-name-help" className={nameProblem ? 'form-error' : 'text-dim'}>{nameProblem ? t(nameProblem) : t('Scripts ask for the secret by this name.')}</span>
            </label>
            {creating && (
              <label className="form-field">
                <span>{t('Kind')}</span>
                <select value={draft.kind} onChange={(event) => change({ kind: event.target.value as SecretKind })} disabled={busy}>{SECRET_KINDS.map((option) => <option key={option} value={option}>{t(SECRET_KIND_TEXT[option])}</option>)}</select>
              </label>
            )}
            <label className="form-field"><span>{t('Description (optional)')}</span><input type="text" value={draft.description} onChange={(event) => change({ description: event.target.value })} disabled={busy} /></label>
          </>
        )}
        {creating && (
          <>
            <label className="form-field">
              <span>{t('Where the value comes from')}</span>
              <select value={draft.provider} onChange={(event) => change({ provider: event.target.value as SecretProvider })} disabled={busy}>{SECRET_PROVIDERS.map((option) => <option key={option} value={option}>{t(SECRET_PROVIDER_TEXT[option])}</option>)}</select>
            </label>
            <label className="form-field">
              <span>{reference ? t('Which computer reads it') : t('Which computer keeps it')}</span>
              <select value={draft.harborId} onChange={(event) => change({ harborId: event.target.value })} disabled={busy} aria-describedby="secret-host-help">
                <option value="">{t('The Admiral\'s computer')}</option>
                {harbors.map((harbor) => <option key={harbor.id} value={harbor.id}>{harbor.name}</option>)}
              </select>
              <span id="secret-host-help" className="text-dim">
                {reference ? t('Armada keeps only where to find the value, and reads it when a run needs it.') : draft.harborId ? t('The value never leaves that computer. After you save, enter it there: open the Harbor app and choose Status, then Secrets.') : t('Armada keeps it encrypted and shows it again only to an administrator who gives a reason.')}
              </span>
            </label>
            {reference && (
              <>
                <label className="form-field"><span>{t(reference.label)}</span><input type="text" className="mono" value={draft.referenceKey} placeholder={reference.example} onChange={(event) => change({ referenceKey: event.target.value })} disabled={busy} required spellCheck={false} /></label>
                {reference.field && <label className="form-field"><span>{t(reference.field)}</span><input type="text" className="mono" value={draft.referenceField} onChange={(event) => change({ referenceField: event.target.value })} disabled={busy} spellCheck={false} /></label>}
                {draft.provider === 'LeaseTokenExchange' && <label className="form-field"><span>{t('Variable on that computer that holds what is traded in')}</span><input type="text" className="mono" value={draft.subjectKey} onChange={(event) => change({ subjectKey: event.target.value })} disabled={busy} required spellCheck={false} /></label>}
              </>
            )}
          </>
        )}
        {asksValue && (
          <>
            <label className="form-field">
              <span>{mode === 'replace' ? t('New value') : t('Value')}</span>
              <textarea rows={3} className={`mono${visible ? '' : ' is-masked'}`} value={value} onChange={(event) => setValue(event.target.value)} disabled={busy} required autoComplete="off" spellCheck={false} maxLength={65536} />
              {mode === 'replace' && secret?.kind === 'PeerCredential' && <span className="text-dim">{t('The credential of a peer begins with {{prefix}}. Give the peer the new one, because the old one stops working.', { prefix: 'armada_peer_' })}</span>}
            </label>
            <label className="checkbox-row"><input type="checkbox" checked={visible} onChange={(event) => setVisible(event.target.checked)} /> {t('Show what I type')}</label>
          </>
        )}
        <label className="form-field">
          <span>{t('Expires on (optional)')}</span>
          <input type="date" value={draft.expires} onChange={(event) => change({ expires: event.target.value })} disabled={busy} aria-describedby="secret-expiry-help" />
          <span id="secret-expiry-help" className="text-dim">{mode === 'replace' ? t('The day the new value expires. The old date goes with the old value, and Armada warns you only when it knows a date.') : t('The day the other system stops accepting it. Armada warns you before.')}</span>
        </label>
        {mode === 'edit' && secret?.harborId && secret.location === 'Harbor' && <p className="text-dim">{t('The value is only on {{harbor}}. Replace it there.', { harbor: harborName(secret.harborId) })}</p>}
      </form>
    </DialogShell>
  );
}
