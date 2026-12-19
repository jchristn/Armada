import { useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, createRegistry, enumerateSecrets, listVessels, updateRegistry } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { PackageRegistry, RegistryKind, RegistryPackage, Secret, Vessel } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { REGISTRY_ARTIFACT_EXAMPLE, REGISTRY_KIND_TEXT, REGISTRY_KINDS, registryBody, registryDraft, registryDraftError, withKind, withPackageName, type RegistryDraft } from '../../lib/registries';
import { isGrantable } from '../../lib/secretGrants';
import DialogShell from '../shared/DialogShell';
import SecretFormDialog from '../vault/SecretFormDialog';
import './Registries.css';

interface RegistryFormDialogProps {
  /** The stored registry, when one is changed. */
  registry?: PackageRegistry;
  onClose: () => void;
  onSaved: (registry: PackageRegistry) => void;
}

/** Add a registry or change one. Its key is chosen from the vault or added there, and never typed into the registry. */
export default function RegistryFormDialog({ registry, onClose, onSaved }: RegistryFormDialogProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<RegistryDraft>(() => registryDraft(registry));
  const [secrets, setSecrets] = useState<Secret[] | null>(null);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [adding, setAdding] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<RegistryDraft>) => setDraft((current) => ({ ...current, ...part }));
  const problem = registryDraftError(draft);

  useEffect(() => {
    listAll(enumerateSecrets).then((page) => setSecrets(page.objects.filter(isGrantable))).catch(() => setSecrets([]));
    listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined);
  }, []);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    try {
      setBusy(true);
      setError('');
      const body = registryBody(draft, registry);
      onSaved(registry ? await updateRegistry(registry.id, body) : await createRegistry(body));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The registry could not be saved.')));
      setBusy(false);
    }
  }

  const setPackage = (index: number, part: Partial<RegistryPackage>) => change({ packages: draft.packages.map((entry, at) => (at === index ? { ...entry, ...part } : entry)) });
  const addPackage = () => change({ packages: [...draft.packages, { registryId: registry?.id ?? '', vesselId: '', tenantId: registry?.tenantId ?? '', package: '', artifactPattern: '' }] });
  const chosen = secrets?.find((row) => row.id === draft.secretId);
  if (adding) return <SecretFormDialog mode="create" start={{ kind: 'RegistryKey' }} onClose={() => setAdding(false)} onSaved={(saved) => { setAdding(false); setSecrets((current) => [...(current ?? []), saved]); change({ secretId: saved.id }); }} />;
  return (
    <DialogShell open size="lg" title={registry ? t('Edit {{name}}', { name: registry.name }) : t('Add a registry')} onClose={onClose} dismissible={!busy}
      subtitle={t('A place that packages are published to. Nothing is published by adding it.')}
      footer={(
        <>
          {problem && draft.name && <span className="text-dim">{t(problem)}</span>}
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="registry-form" className="btn btn-primary" disabled={!!problem || busy}>{busy ? t('Saving...') : t('Save')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="registry-form" className="form-stack" onSubmit={(event) => void submit(event)} autoComplete="off">
        <label className="form-field"><span>{t('Name')}</span><input type="text" value={draft.name} onChange={(event) => change({ name: event.target.value })} disabled={busy} required maxLength={128} /></label>
        <label className="form-field">
          <span>{t('Kind')}</span>
          <select value={draft.kind} onChange={(event) => setDraft((current) => withKind(current, event.target.value as RegistryKind))} disabled={busy || !!registry} title={registry ? t('The kind of a registry does not change. Add another one.') : undefined}>{REGISTRY_KINDS.map((kind) => <option key={kind} value={kind}>{t(REGISTRY_KIND_TEXT[kind])}</option>)}</select>
        </label>
        <label className="form-field"><span>{t('Address')}</span><input type="text" className="mono" value={draft.url} onChange={(event) => change({ url: event.target.value })} disabled={busy} required spellCheck={false} /></label>
        {(draft.kind === 'PyPi' || draft.publishUrl) && <label className="form-field"><span>{t('Address for uploads, when it is another one')}</span><input type="text" className="mono" value={draft.publishUrl} onChange={(event) => change({ publishUrl: event.target.value })} disabled={busy} spellCheck={false} /></label>}
        <div className="form-field">
          <span id="registry-key-label">{t('Key from the vault')}</span>
          <div className="registry-key-row">
            <select aria-labelledby="registry-key-label" value={draft.secretId} onChange={(event) => change({ secretId: event.target.value })} disabled={busy || !secrets}>
              <option value="">{secrets ? t('None: it takes pushes without a key') : t('Loading...')}</option>
              {draft.secretId && secrets && !chosen && <option value={draft.secretId}>{draft.secretId}</option>}
              {secrets?.map((row) => <option key={row.id} value={row.id}>{row.name}</option>)}
            </select>
            <button type="button" className="btn btn-sm" onClick={() => setAdding(true)} disabled={busy}>{t('Add a key')}</button>
          </div>
        </div>
        {draft.secretId && (
          <>
            <label className="form-field">
              <span>{t('What the key itself can reach (optional)')}</span>
              <input type="text" value={draft.keyReach} onChange={(event) => change({ keyReach: event.target.value })} disabled={busy} placeholder={t('For example: push to Acme.Widgets only')} aria-describedby="registry-reach-help" />
              <span id="registry-reach-help" className="text-dim">{t('Armada cannot read this from the key. Whoever has the key can do all of it.')}</span>
            </label>
            <div className="registry-dates">
              <label className="form-field"><span>{t('Key made on (optional)')}</span><input type="date" value={draft.keyIssued} onChange={(event) => change({ keyIssued: event.target.value })} disabled={busy} /></label>
              <label className="form-field"><span>{t('Key expires on (optional)')}</span><input type="date" value={draft.keyExpires} onChange={(event) => change({ keyExpires: event.target.value })} disabled={busy} /></label>
            </div>
            <span className="text-dim">{chosen?.expiresUtc ? t('The date on the secret counts before this one.') : t('With a date, Armada warns you before the key expires and says which releases it would stop.')}</span>
          </>
        )}
        <label className="checkbox-row"><input type="checkbox" checked={draft.brokered} onChange={(event) => change({ brokered: event.target.checked })} disabled={busy} /> <span><strong>{t('Armada pushes itself')}</strong> <span className="text-dim">{t('The employee never has the key. Choose this where you can.')}</span></span></label>
        <label className="checkbox-row"><input type="checkbox" checked={draft.enabled} onChange={(event) => change({ enabled: event.target.checked })} disabled={busy} /> <span>{t('Releases may publish here')}</span></label>
        <div className="registry-packages" role="group" aria-labelledby="registry-packages">
          <span id="registry-packages">{t('Packages')}</span>
          {draft.packages.map((entry, index) => (
            <div key={index} className="registry-package">
              <label className="form-field"><span>{t('Vessel')}</span>
                <select value={entry.vesselId} onChange={(event) => setPackage(index, { vesselId: event.target.value })} disabled={busy}><option value="">{t('Choose a vessel')}</option>{vessels.map((vessel) => <option key={vessel.id} value={vessel.id}>{vessel.name}</option>)}</select>
              </label>
              <label className="form-field"><span>{t('Package')}</span><input type="text" className="mono" value={entry.package} onChange={(event) => setPackage(index, withPackageName(draft.kind, entry, event.target.value))} disabled={busy} spellCheck={false} /></label>
              <label className="form-field"><span>{t('Its built files')}</span><input type="text" className="mono" value={entry.artifactPattern} placeholder={REGISTRY_ARTIFACT_EXAMPLE[draft.kind]} onChange={(event) => setPackage(index, { artifactPattern: event.target.value })} disabled={busy} spellCheck={false} /></label>
              {draft.kind === 'Oci' && <label className="form-field"><span>{t('Platforms (optional)')}</span><input type="text" className="mono" value={entry.platforms ?? ''} placeholder="linux/amd64,linux/arm64" onChange={(event) => setPackage(index, { platforms: event.target.value || null })} disabled={busy} spellCheck={false} /></label>}
              <button type="button" className="btn btn-sm" onClick={() => change({ packages: draft.packages.filter((_, at) => at !== index) })} disabled={busy} aria-label={t('Remove {{name}}', { name: entry.package || String(index + 1) })}>{t('Remove')}</button>
            </div>
          ))}
          <div><button type="button" className="btn btn-sm" onClick={addPackage} disabled={busy}>{t('Add a package')}</button></div>
        </div>
      </form>
    </DialogShell>
  );
}
