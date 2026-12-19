import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, deleteRegistry, getRegistry, listVessels } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { PackageRegistry, Vessel } from 'armada-ai-client/types/models';
import RegistryFormDialog from '../components/registries/RegistryFormDialog';
import RegistryProbeCard from '../components/registries/RegistryProbeCard';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import WordBadge from '../components/shared/WordBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { keyBadge, keyBlocksText, REGISTRIES_PATH, REGISTRY_KIND_TEXT, REGISTRY_PERMANENCE_TEXT } from '../lib/registries';
import { giveSecretHref, releaseHref } from '../lib/releases';
import { secretHref } from '../lib/secrets';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import '../components/artifacts/Artifacts.css';
import '../components/registries/Registries.css';

/** One registry: its packages, its key and what that key would stop, what a publish there makes permanent, and the probe. */
export default function RegistryDetail() {
  const { t, formatDateTime } = useLocale();
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const { pushToast } = useNotifications();
  const [registry, setRegistry] = useState<PackageRegistry | null>(null);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [editing, setEditing] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [error, setError] = useState('');
  const load = useCallback(async () => {
    try {
      setRegistry(await getRegistry(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The registry could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setRegistry(null); void load(); }, [load]);
  useEffect(() => { listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined); }, []);
  useLiveRefresh(['registry.', 'secret.', 'release.'], () => void load());

  const breadcrumb = [{ label: t('Registries'), to: REGISTRIES_PATH }, { label: registry?.name ?? id }];
  if (!registry) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Registry')} />
        {problem === 'missing' ? <EmptyState title={t('Registry not found.')} actions={<Link className="btn btn-primary" to={REGISTRIES_PATH}>{t('Open Registries')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  async function remove() {
    if (!registry) return;
    setRemoving(false);
    try {
      await deleteRegistry(registry.id);
      pushToast('warning', t('{{name}} is removed.', { name: registry.name }));
      navigate(REGISTRIES_PATH);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The registry could not be removed.')));
    }
  }

  const key = registry.key;
  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={registry.name} subtitle={t(REGISTRY_KIND_TEXT[registry.kind] ?? registry.kind)}
        actions={admin && (
          <>
            <button type="button" className="btn btn-sm" onClick={() => setEditing(true)}>{t('Edit')}</button>
            <button type="button" className="btn btn-sm btn-danger" onClick={() => setRemoving(true)}>{t('Remove')}</button>
          </>
        )} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      {!registry.enabled && <p className="alert alert-info" role="note">{t('It is turned off, so no release publishes here.')}</p>}
      <div className="card artifact-card">
        <dl className="approval-facts">
          <div><dt>{t('Address')}</dt><dd><code>{registry.url}</code></dd></div>
          {registry.publishUrl && <div><dt>{t('Address for uploads')}</dt><dd><code>{registry.publishUrl}</code></dd></div>}
          <div><dt>{t('Who pushes')}</dt><dd>{registry.brokered ? t('Armada itself. The employee never has the key.') : t('The employee, with the key in its run.')}</dd></div>
          <div><dt>{t('What cannot be undone')}</dt><dd>{t(REGISTRY_PERMANENCE_TEXT[registry.kind] ?? '')}</dd></div>
        </dl>
      </div>
      <section className="card artifact-card" aria-labelledby="registry-key-card">
        <div className="authority-sections-head">
          <h3 id="registry-key-card">{t('Key')}</h3>
          {admin && registry.secretId && !registry.brokered && <Link className="btn btn-sm" to={giveSecretHref({ secretId: registry.secretId, registryId: registry.id })}>{t('Give it to an employee')}</Link>}
        </div>
        {!registry.secretId ? <p className="text-dim">{t('It takes pushes without a key.')}</p> : (
          <dl className="approval-facts">
            <div><dt>{t('Secret')}</dt><dd><Link to={secretHref(registry.secretId)}>{key?.secretName ?? registry.secretId}</Link> <WordBadge badge={keyBadge(registry)} /></dd></div>
            <div><dt>{t('Expires')}</dt><dd>{key?.expiresUtc ? formatDateTime(key.expiresUtc) : t('No date entered')}</dd></div>
            {registry.keyReach && <div><dt>{t('What the key can reach')}</dt><dd>{registry.keyReach}</dd></div>}
            {key?.suspectReason && <div><dt>{t('What the registry said')}</dt><dd>{key.suspectReason}</dd></div>}
            {key && <div><dt>{t('Releases')}</dt><dd>{keyBlocksText(t, key)} {key.blockedReleaseIds.map((release, index) => <span key={release}>{index > 0 && ', '}<Link to={releaseHref(release)}><code>{release}</code></Link></span>)}</dd></div>}
            {key?.keyPageUrl && <div><dt>{t('New key')}</dt><dd><a href={key.keyPageUrl} target="_blank" rel="noreferrer">{t('Open the key page of the registry')}</a></dd></div>}
          </dl>
        )}
      </section>
      <section className="card artifact-card" aria-labelledby="registry-packages-card">
        <h3 id="registry-packages-card">{t('Packages')}</h3>
        {registry.packages.length === 0 ? <p className="text-dim">{t('No vessel publishes here yet. Edit the registry to add a package.')}</p> : (
          <div className="table-wrap"><table>
            <thead><tr><th scope="col">{t('Package')}</th><th scope="col">{t('Vessel')}</th><th scope="col">{t('Its built files')}</th></tr></thead>
            <tbody>{registry.packages.map((entry) => <tr key={`${entry.vesselId}:${entry.package}`}><td className="mono">{entry.package}</td><td><Link to={`/vessels/${encodeURIComponent(entry.vesselId)}`}>{vessels.find((vessel) => vessel.id === entry.vesselId)?.name ?? entry.vesselId}</Link></td><td className="mono">{entry.artifactPattern}</td></tr>)}</tbody>
          </table></div>
        )}
      </section>
      <RegistryProbeCard key={registry.id} registry={registry} onAsked={() => void load()} />
      {editing && <RegistryFormDialog registry={registry} onClose={() => setEditing(false)} onSaved={(saved) => { setEditing(false); setRegistry(saved); pushToast('success', t('{{name}} is saved.', { name: saved.name })); }} />}
      <ConfirmDialog open={removing} title={t('Remove {{name}}?', { name: registry.name })} message={t('Releases no longer publish here. What was published stays, and so do the key in the vault and the record.')} confirmLabel={t('Remove')} danger onConfirm={() => void remove()} onCancel={() => setRemoving(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
