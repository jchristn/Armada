import { useEffect, useState, useMemo, useCallback } from 'react';
import { listTenants, createTenant, updateTenant, deleteTenant, apiErrorMessage } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { TenantMetadata, TenantCreateRequest } from 'armada-ai-client/types/models';
import DataTable, { type DataTableColumn } from '../../components/shared/DataTable';
import LoadingIndicator from '../../components/shared/LoadingIndicator';
import ActionMenu from '../../components/shared/ActionMenu';
import ConfirmDialog from '../../components/shared/ConfirmDialog';
import JsonViewer from '../../components/shared/JsonViewer';
import CopyButton from '../../components/shared/CopyButton';
import GeneratedPasswordDialog from '../../components/shared/GeneratedPasswordDialog';
import { useAutoRefresh } from '../../lib/useAutoRefresh';
import { useAuth } from '../../context/AuthContext';
import ErrorModal from '../../components/shared/ErrorModal';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { useProxySessionContext } from '../../lib/useProxySessionContext';
import { usePersistedPageSize } from '../../lib/usePersistedPageSize';
import { useDeleteProgress } from '../../lib/useDeleteProgress';
import ModalHeader from '../../components/shared/ModalHeader';

type SortField = 'name' | 'active' | 'createdUtc';
type SortDir = 'asc' | 'desc';

/** Minimum length the server accepts for a creator-supplied tenant admin password. */
const MIN_ADMIN_PASSWORD_LENGTH = 8;

/** A generated tenant admin sign-in, held only while its one-time dialog is open. */
interface GeneratedAdminSignIn {
  email: string;
  password: string;
}

export default function Tenants() {
  const { user, isAdmin } = useAuth();
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const deletion = useDeleteProgress();
  const { pushToast } = useNotifications();
  const proxyContext = useProxySessionContext();
  const [items, setItems] = useState<TenantMetadata[]>([]);
  const [loading, setLoading] = useState(true);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<TenantMetadata | null>(null);
  const [form, setForm] = useState({ name: '', active: true, adminPassword: '' });
  // The server-generated admin password, shown once; component state only, cleared when the dialog closes.
  const [generated, setGenerated] = useState<GeneratedAdminSignIn | null>(null);
  const [selected, setSelected] = useState<string[]>([]);
  const [sortField, setSortField] = useState<SortField>('name');
  const [sortDir, setSortDir] = useState<SortDir>('asc');
  const [colFilters, setColFilters] = useState({ name: '' });
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = usePersistedPageSize('admin-tenants', 25);
  const [jsonData, setJsonData] = useState<{ open: boolean; title: string; data: unknown }>({ open: false, title: '', data: null });
  const [confirm, setConfirm] = useState<{ open: boolean; title: string; message: string; resourceName?: string; onConfirm: () => void }>({ open: false, title: '', message: '', onConfirm: () => {} });
  const remoteProxyMode = Boolean(proxyContext?.selectedInstanceId);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      if (isAdmin) {
        const result = await listAll(listTenants);
        setItems(result.objects);
      } else {
        setItems(user?.tenant ? [user.tenant] : []);
      }
      setError('');
    } catch { setError(t('Failed to load tenants.')); }
    finally { setLoading(false); setLoaded(true); }
  }, [isAdmin, t, user?.tenant]);

  useEffect(() => { load(); }, [load]);
  const { seconds: refreshSeconds, setSeconds: setRefreshSeconds } = useAutoRefresh('tenants', load);

  const filtered = useMemo(() =>
    items.filter(t => !colFilters.name || t.name.toLowerCase().includes(colFilters.name.toLowerCase())),
    [items, colFilters]
  );

  const sorted = useMemo(() => {
    const arr = [...filtered];
    arr.sort((a, b) => {
      let va: string | number | boolean = '', vb: string | number | boolean = '';
      if (sortField === 'active') { va = a.active ? 1 : 0; vb = b.active ? 1 : 0; }
      else if (sortField === 'createdUtc') { va = a.createdUtc; vb = b.createdUtc; }
      else { va = a.name.toLowerCase(); vb = b.name.toLowerCase(); }
      if (va < vb) return sortDir === 'asc' ? -1 : 1;
      if (va > vb) return sortDir === 'asc' ? 1 : -1;
      return 0;
    });
    return arr;
  }, [filtered, sortField, sortDir]);

  const totalPages = Math.max(1, Math.ceil(sorted.length / pageSize));
  const currentPage = Math.min(pageNumber, totalPages);
  const paginated = useMemo(() => {
    const start = (currentPage - 1) * pageSize;
    return sorted.slice(start, start + pageSize);
  }, [sorted, currentPage, pageSize]);

  function handleSort(field: SortField) {
    if (sortField === field) setSortDir(d => d === 'asc' ? 'desc' : 'asc');
    else { setSortField(field); setSortDir('asc'); }
  }

  const allSelected = selected.length > 0 && selected.length === filtered.length;
  function toggleSelect(id: string) { setSelected(s => s.includes(id) ? s.filter(x => x !== id) : [...s, id]); }

  function openCreate() {
    if (remoteProxyMode) return;
    setForm({ name: '', active: true, adminPassword: '' });
    setEditing(null);
    setShowForm(true);
  }
  function openEdit(tenant: TenantMetadata) {
    if (remoteProxyMode) {
      setJsonData({ open: true, title: `${t('Tenant')}: ${tenant.name}`, data: tenant });
      return;
    }
    setForm({ name: tenant.name, active: tenant.active, adminPassword: '' });
    setEditing(tenant);
    setShowForm(true);
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!editing && form.adminPassword && form.adminPassword.length < MIN_ADMIN_PASSWORD_LENGTH) {
      setError(t('Admin password must be at least 8 characters.'));
      return;
    }
    try {
      if (editing) {
        await updateTenant(editing.id, { name: form.name, active: form.active });
      } else {
        const request: TenantCreateRequest = { name: form.name, active: form.active };
        if (form.adminPassword) request.adminPassword = form.adminPassword;
        const created = await createTenant(request);
        if (created?.adminPassword) {
          setGenerated({ email: created.adminEmail || 'admin@armada', password: created.adminPassword });
        }
      }
      setShowForm(false);
      setForm(f => ({ ...f, adminPassword: '' }));
      pushToast('success', editing
        ? t('Tenant "{{name}}" saved.', { name: form.name })
        : t('Tenant "{{name}}" created.', { name: form.name }));
      load();
    } catch (err: unknown) { setError(apiErrorMessage(err, t('Save failed.'))); }
  }

  function handleDelete(id: string, name: string) {
    setConfirm({
      open: true, title: t('Delete Tenant'),
      message: t('Delete tenant "{{name}}"? This is destructive and cannot be undone.', { name }),
      resourceName: name,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        if (!(await deletion.run({ kind: 'tenant', action: () => deleteTenant(id) }))) return;
        pushToast('warning', t('Tenant "{{name}}" deleted.', { name }));
        load();
      },
    });
  }

  function handleBulkDelete() {
    setConfirm({
      open: true, title: t('Delete Selected Tenants'),
      message: t('Delete {{count}} tenant(s)? This cannot be undone.', { count: selected.length }),
      resourceName: `${selected.length} tenant(s)`,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        const ids = [...selected]; setSelected([]);
        let failed = 0;
        await deletion.run({
          kind: 'tenant',
          count: ids.length,
          action: async () => {
            failed = 0;
            for (const id of ids) { try { await deleteTenant(id); } catch { failed++; } }
          },
        });
        const success = ids.length - failed;
        if (success > 0) {
          pushToast(failed > 0 ? 'warning' : 'success', failed > 0
            ? t('Deleted {{success}} tenants. {{failed}} failed.', { success, failed })
            : t('Deleted {{success}} tenants.', { success }));
        }
        if (failed > 0) setError(t('Deleted {{success}}, {{failed}} failed.', { success: ids.length - failed, failed }));
        load();
      },
    });
  }

  const columns: DataTableColumn<TenantMetadata>[] = [
    {
      key: 'id', label: t('ID'), headerTitle: t('Tenant ID (ten_ prefix), used by the API and when filtering other lists.'), required: true, cellClassName: 'mono text-dim table-id-cell',
      render: (tenant) => (
        <span className="id-display">
          <span className="id-value" title={tenant.id}>{tenant.id}</span>
          <CopyButton text={tenant.id} onClick={e => e.stopPropagation()} />
        </span>
      ),
    },
    {
      key: 'name', label: t('Name'), headerTitle: t('Display name of the tenant.'), required: true, sortKey: 'name',
      filter: <input type="text" className="col-filter" aria-label={t('Filter by name')} value={colFilters.name} onChange={e => { setColFilters({ name: e.target.value }); setPageNumber(1); }} placeholder={t('Search...')} />,
      render: (tenant) => <strong>{tenant.name}</strong>,
    },
    { key: 'active', label: t('Active'), headerTitle: t('Whether the tenant is enabled. Users of an inactive tenant cannot sign in.'), sortKey: 'active', render: (tenant) => (tenant.active ? t('Yes') : t('No')) },
    {
      key: 'createdUtc', label: t('Created'), headerTitle: t('When the tenant was created.'), sortKey: 'createdUtc', cellClassName: 'text-dim cell-nowrap',
      cellTitle: (tenant) => formatDateTime(tenant.createdUtc), render: (tenant) => formatRelativeTime(tenant.createdUtc),
    },
    {
      key: 'lastUpdateUtc', label: t('Last Updated'), headerTitle: t('When the tenant name or active state last changed.'), cellClassName: 'text-dim cell-nowrap',
      cellTitle: (tenant) => formatDateTime(tenant.lastUpdateUtc), render: (tenant) => formatRelativeTime(tenant.lastUpdateUtc),
    },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (tenant) => (
        <ActionMenu id={tenant.id} items={[
          ...(isAdmin && !remoteProxyMode ? [{ label: 'Edit', onClick: () => openEdit(tenant) }] : []),
          { label: 'View JSON', onClick: () => setJsonData({ open: true, title: `${t('Tenant')}: ${tenant.name}`, data: tenant }) },
          ...(isAdmin && !remoteProxyMode ? [{ label: 'Delete', danger: true as const, onClick: () => handleDelete(tenant.id, tenant.name) }] : []),
        ]} />
      ),
    },
  ];

  return (
    <div>
      <div className="view-header">
        <div>
          <h2>{t('Tenants')}</h2>
          <p className="text-dim view-subtitle">
            {isAdmin
              ? t('Manage tenants in the system. Each tenant is an isolated organizational unit.')
              : t('View your tenant information.')}
          </p>
        </div>
        <div className="view-actions">
          {isAdmin && !remoteProxyMode && selected.length > 0 && <button className="btn btn-sm btn-danger" onClick={handleBulkDelete} title={t('Permanently delete the selected tenants and everything in them: users, credentials, fleets, vessels, and history. Cannot be undone. Asks first.')}>{t('Delete Selected')} ({selected.length})</button>}
          {isAdmin && !remoteProxyMode && <button className="btn btn-primary btn-sm" onClick={openCreate} title={t('Create a new isolated tenant with its own users, fleets, and vessels. An admin@armada account is created for it.')}>+ {t('Tenant')}</button>}
        </div>
      </div>

      <ErrorModal error={error} onClose={() => setError('')} />
      {remoteProxyMode && (
        <div className="alert alert-warning" style={{ marginBottom: '1rem' }}>
          {t(
            'This page is connected through Armada.Proxy for {{instanceId}}. Tenant create, edit, and delete actions are blocked in remote mode.',
            { instanceId: proxyContext?.selectedInstanceId ?? t('the selected deployment') },
          )}
        </div>
      )}

      {showForm && (
        <div className="modal-overlay" onClick={() => setShowForm(false)}>
          <form className="modal" onClick={e => e.stopPropagation()} onSubmit={handleSubmit}>
            <ModalHeader onClose={() => setShowForm(false)}><h3>{editing ? t('Edit Tenant') : t('Create Tenant')}</h3></ModalHeader>
            <label title={t('Display name of the tenant, for example Acme Corp. Shown in menus and lists; can be changed later.')}>{t('Name')}<input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} required title={t('Display name of the tenant, for example Acme Corp. Shown in menus and lists; can be changed later.')} /></label>
            {!editing && (
              <label title={t('Password for the tenant admin account admin@armada, at least 8 characters. Leave blank to generate one, shown once after creation.')}>
                {t('Admin Password (optional)')}
                <input
                  type="password"
                  title={t('Password for the tenant admin account admin@armada, at least 8 characters. Leave blank to generate one, shown once after creation.')}
                  autoComplete="new-password"
                  value={form.adminPassword}
                  minLength={MIN_ADMIN_PASSWORD_LENGTH}
                  onChange={e => setForm({ ...form, adminPassword: e.target.value })}
                  placeholder={t('Leave blank to generate one')}
                />
              </label>
            )}
            {editing && (
              <label className="checkbox-label" title={t('Uncheck to deactivate the tenant. Its users can no longer sign in or use the API until it is turned back on; data is kept.')}><input type="checkbox" title={t('Uncheck to deactivate the tenant. Its users can no longer sign in or use the API until it is turned back on; data is kept.')} checked={form.active} onChange={e => setForm({ ...form, active: e.target.checked })} /> {t('Active')}</label>
            )}
            <div className="modal-actions">
              <button type="submit" className="btn btn-primary" title={editing ? t('Save the tenant changes.') : t('Create the tenant. If no password was entered, the generated admin password is shown once.')}>{t('Save')}</button>
              <button type="button" className="btn" onClick={() => setShowForm(false)}>{t('Cancel')}</button>
            </div>
          </form>
        </div>
      )}

      <GeneratedPasswordDialog
        open={generated !== null}
        title={t('Tenant admin password (shown once)')}
        message={t('Copy this password now. It is shown only once and cannot be retrieved later.')}
        email={generated?.email ?? ''}
        password={generated?.password ?? ''}
        onClose={() => setGenerated(null)}
      />
      <JsonViewer open={jsonData.open} title={jsonData.title} data={jsonData.data} onClose={() => setJsonData({ open: false, title: '', data: null })} />
      {deletion.dialog}
      <ConfirmDialog open={confirm.open} title={confirm.title} message={confirm.message} resourceName={confirm.resourceName} danger requireDeleteConfirm onConfirm={confirm.onConfirm} onCancel={() => setConfirm(c => ({ ...c, open: false }))} />

      <DataTable
        tableKey="tenants"
        columns={columns}
        rows={paginated}
        rowKey={(tenant) => tenant.id}
        onRowClick={(tenant) => (isAdmin && !remoteProxyMode
          ? openEdit(tenant)
          : setJsonData({ open: true, title: `${t('Tenant')}: ${tenant.name}`, data: tenant }))}
        sort={{ field: sortField, dir: sortDir, onSort: (f) => handleSort(f as SortField) }}
        pagination={{
          pageNumber: currentPage, pageSize, totalPages, totalRecords: sorted.length,
          onPageChange: (p) => setPageNumber(p),
          onPageSizeChange: (s) => { setPageSize(s); setPageNumber(1); },
        }}
        autoRefresh={{ seconds: refreshSeconds, onChange: setRefreshSeconds }}
        onRefresh={load}
        refreshTitle="Refresh tenants"
        selection={{
          isSelected: (tenant) => selected.includes(tenant.id),
          onToggle: (tenant) => toggleSelect(tenant.id),
          allSelected,
          onToggleAll: (checked) => (checked ? setSelected(filtered.map(tenant => tenant.id)) : setSelected([])),
          selectAllLabel: t('Select all tenants'),
          rowLabel: () => t('Select this tenant'),
        }}
        loading={loading}
        emptyMessage={t('No tenants match filters.')}
        placeholder={items.length > 0 ? undefined : !loaded
          ? <LoadingIndicator compact label={t('Loading...')} />
          : <p className="text-dim">{t('No tenants found.')}</p>}
      />
    </div>
  );
}
