import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { listRegistries } from 'armada-ai-client';
import type { PackageRegistry, PageParams } from 'armada-ai-client/types/models';
import HostTools from '../components/registries/HostTools';
import RegistryFormDialog from '../components/registries/RegistryFormDialog';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState } from '../components/shared/StateBlocks';
import WordBadge from '../components/shared/WordBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { keyBadge, REGISTRY_KIND_TEXT, registryHref } from '../lib/registries';
import { secretHref } from '../lib/secrets';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useServerTable } from '../lib/useServerTable';
import '../components/vault/Vault.css';

/** Delivery > Registries: where packages are published, how each key stands, and the tools each computer has for it. */
export default function Registries() {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const navigate = useNavigate();
  const { hash } = useLocation();
  const { pushToast } = useNotifications();
  const read = useCallback((page: PageParams) => listRegistries(page), []);
  const table = useServerTable(read, 'registries', t('The registries could not be read.'));
  useLiveRefresh(['registry.', 'secret.', 'release.'], () => void table.reload());
  const [adding, setAdding] = useState(false);
  useEffect(() => { if (hash === '#tools' && table.loaded) document.getElementById('tools')?.scrollIntoView?.(); }, [hash, table.loaded]);
  const add = admin && <button type="button" className="btn btn-primary btn-sm" onClick={() => setAdding(true)}>+ {t('Registry')}</button>;

  const columns: DataTableColumn<PackageRegistry>[] = [
    { key: 'name', label: t('Name'), required: true, interactive: true, render: (row) => <><Link to={registryHref(row.id)}><strong>{row.name}</strong></Link>{!row.enabled && <div className="text-dim">{t('Turned off')}</div>}</> },
    { key: 'kind', label: t('Kind'), render: (row) => <>{t(REGISTRY_KIND_TEXT[row.kind] ?? row.kind)}<div className="text-dim mono cell-clip" title={row.url}><span>{row.url}</span></div></> },
    { key: 'packages', label: t('Packages'), render: (row) => (row.packages.length === 0 ? <span className="text-dim">{t('None')}</span> : <span className="mono">{row.packages.slice(0, 3).map((entry) => entry.package).join(', ')}{row.packages.length > 3 && ` ${t('and {{count}} more', { count: row.packages.length - 3 })}`}</span>) },
    { key: 'key', label: t('Key'), interactive: true, render: (row) => <><WordBadge badge={keyBadge(row)} />{row.secretId && <div><Link to={secretHref(row.secretId)}>{row.key?.secretName ?? row.secretId}</Link></div>}</> },
    { key: 'expires', label: t('Key expires'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.key?.expiresUtc), render: (row) => (row.key?.expiresUtc ? formatRelativeTime(row.key.expiresUtc) : '-') },
    { key: 'blocked', label: t('Releases it blocks'), headerTitle: t('Releases under way that need a key which has expired, was refused, or expires soon.'), render: (row) => (row.key && row.key.window !== 'None' && row.key.window !== 'Fine' || row.key?.state === 'Suspect' ? row.key?.blockedReleaseIds.length ?? 0 : '-') },
    { key: 'pushes', label: t('Who pushes'), render: (row) => (row.brokered ? t('Armada itself') : t('The employee')) },
  ];
  return (
    <div>
      <PageHeader title={t('Registries')} subtitle={t('Where your packages are published, such as NuGet or npm. Each names its key in the vault and never holds it.')} actions={add} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {table.loaded && !table.error && table.total === 0
        ? <EmptyState title={t('There are no registries yet.')} actions={add || undefined}>{admin ? t('Add one before the first release that publishes a package. Without one, a release only makes a tag.') : t('An administrator can add one before the first release that publishes a package.')}</EmptyState>
        : <DataTable tableKey="registries" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(registryHref(row.id))} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Registries')} />}
      <HostTools />
      {adding && <RegistryFormDialog onClose={() => setAdding(false)} onSaved={(saved) => { setAdding(false); pushToast('success', t('{{name}} is saved.', { name: saved.name })); navigate(registryHref(saved.id)); }} />}
    </div>
  );
}
