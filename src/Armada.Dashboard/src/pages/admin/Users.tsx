import { useEffect, useState, useMemo, useCallback } from 'react';
import { listUsers, createUser, updateUser, deleteUser, listTenants, isApiStatus } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { UserMaster, TenantMetadata, UserUpsertRequest } from 'armada-ai-client/types/models';
import DataTable, { type DataTableColumn } from '../../components/shared/DataTable';
import LoadingIndicator from '../../components/shared/LoadingIndicator';
import ActionMenu from '../../components/shared/ActionMenu';
import ConfirmDialog from '../../components/shared/ConfirmDialog';
import JsonViewer from '../../components/shared/JsonViewer';
import CopyButton from '../../components/shared/CopyButton';
import { useAutoRefresh } from '../../lib/useAutoRefresh';
import { useAuth } from '../../context/AuthContext';
import { MIN_PASSWORD_LENGTH } from '../../lib/password';
import ErrorModal from '../../components/shared/ErrorModal';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { useProxySessionContext } from '../../lib/useProxySessionContext';
import { usePersistedPageSize } from '../../lib/usePersistedPageSize';
import { useDeleteProgress } from '../../lib/useDeleteProgress';
import ModalHeader from '../../components/shared/ModalHeader';

type SortField = 'email' | 'firstName' | 'isAdmin' | 'active' | 'createdUtc';
type SortDir = 'asc' | 'desc';

export default function Users() {
  const { user, isAdmin, isTenantAdmin } = useAuth();
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const deletion = useDeleteProgress();
  const { pushToast } = useNotifications();
  const proxyContext = useProxySessionContext();
  const [items, setItems] = useState<UserMaster[]>([]);
  const [tenants, setTenants] = useState<TenantMetadata[]>([]);
  const [loading, setLoading] = useState(true);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<UserMaster | null>(null);
  const [form, setForm] = useState({
    email: '',
    firstName: '',
    lastName: '',
    password: '',
    confirmPassword: '',
    currentPassword: '',
    isAdmin: false,
    isTenantAdmin: false,
    tenantId: '',
    active: true,
  });
  const [selected, setSelected] = useState<string[]>([]);
  const [sortField, setSortField] = useState<SortField>('email');
  const [sortDir, setSortDir] = useState<SortDir>('asc');
  const [colFilters, setColFilters] = useState({ email: '', firstName: '', tenantId: '' });
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = usePersistedPageSize('admin-users', 25);
  const [jsonData, setJsonData] = useState<{ open: boolean; title: string; data: unknown }>({ open: false, title: '', data: null });
  const [confirm, setConfirm] = useState<{ open: boolean; title: string; message: string; resourceName?: string; onConfirm: () => void }>({ open: false, title: '', message: '', onConfirm: () => {} });
  const remoteProxyMode = Boolean(proxyContext?.selectedInstanceId);

  const tenantName = useCallback((id: string) => tenants.find(t => t.id === id)?.name ?? id, [tenants]);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const userPromise = listAll(listUsers);
      const tenantPromise = isAdmin
        ? listAll(listTenants)
        : Promise.resolve({
            objects: user?.tenant ? [user.tenant] : [],
          } as { objects: TenantMetadata[] });
      const [uResult, tResult] = await Promise.all([userPromise, tenantPromise]);
      setItems(uResult.objects);
      setTenants(tResult.objects);
      setError('');
    } catch { setError(t('Failed to load users.')); }
    finally { setLoading(false); setLoaded(true); }
  }, [isAdmin, t, user?.tenant]);

  useEffect(() => { load(); }, [load]);
  const { seconds: refreshSeconds, setSeconds: setRefreshSeconds } = useAutoRefresh('users', load);

  const filtered = useMemo(() =>
    items.filter(u =>
      (!colFilters.email || u.email.toLowerCase().includes(colFilters.email.toLowerCase())) &&
      (!colFilters.firstName || `${u.firstName ?? ''} ${u.lastName ?? ''}`.toLowerCase().includes(colFilters.firstName.toLowerCase())) &&
      (!colFilters.tenantId || u.tenantId === colFilters.tenantId)
    ),
    [items, colFilters, tenantName]
  );

  const sorted = useMemo(() => {
    const arr = [...filtered];
    arr.sort((a, b) => {
      let va: string | number = '', vb: string | number = '';
      if (sortField === 'isAdmin') { va = a.isAdmin ? 1 : 0; vb = b.isAdmin ? 1 : 0; }
      else if (sortField === 'active') { va = a.active ? 1 : 0; vb = b.active ? 1 : 0; }
      else if (sortField === 'createdUtc') { va = a.createdUtc; vb = b.createdUtc; }
      else if (sortField === 'firstName') { va = `${a.firstName ?? ''} ${a.lastName ?? ''}`.toLowerCase(); vb = `${b.firstName ?? ''} ${b.lastName ?? ''}`.toLowerCase(); }
      else { va = a.email.toLowerCase(); vb = b.email.toLowerCase(); }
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
    setForm({
      email: '',
      firstName: '',
      lastName: '',
      password: '',
      confirmPassword: '',
      currentPassword: '',
      isAdmin: false,
      isTenantAdmin: false,
      tenantId: tenants[0]?.id ?? user?.tenant?.id ?? '',
      active: true,
    });
    setEditing(null);
    setShowForm(true);
  }
  function openEdit(u: UserMaster) {
    if (remoteProxyMode) {
      setJsonData({ open: true, title: `${t('User')}: ${u.email}`, data: u });
      return;
    }
    setForm({
      email: u.email,
      firstName: u.firstName ?? '',
      lastName: u.lastName ?? '',
      password: '',
      confirmPassword: '',
      currentPassword: '',
      isAdmin: u.isAdmin,
      isTenantAdmin: u.isTenantAdmin,
      tenantId: u.tenantId,
      active: u.active,
    });
    setEditing(u);
    setShowForm(true);
  }

  // Editing the signed-in user's own record: the server requires the current password to change it (O-17).
  const editingSelf = !!editing && !!user?.user?.id && editing.id === user.user.id;
  const changingOwnPassword = editingSelf && !!form.password.trim();

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    const sendsCurrentPassword = changingOwnPassword;
    try {
      if (!editing && !form.password.trim()) {
        setError(t('Password is required when creating a user.'));
        return;
      }
      if (form.password && form.password.length < MIN_PASSWORD_LENGTH) {
        setError(t('Password must be at least 8 characters.'));
        return;
      }
      if (form.password !== form.confirmPassword) {
        setError(t('Passwords do not match.'));
        return;
      }
      if (sendsCurrentPassword && !form.currentPassword) {
        setError(t('Enter your current password to change your own password.'));
        return;
      }

      const payload: UserUpsertRequest = {
        email: form.email,
        firstName: form.firstName || null,
        lastName: form.lastName || null,
        tenantId: form.tenantId,
        isAdmin: form.isAdmin,
        isTenantAdmin: form.isTenantAdmin,
        active: form.active,
        ...(form.password.trim() ? { password: form.password } : {}),
        ...(sendsCurrentPassword ? { currentPassword: form.currentPassword } : {}),
      };

      if (editing) await updateUser(editing.id, payload);
      else await createUser(payload);
      setShowForm(false);
      setForm(f => ({ ...f, password: '', confirmPassword: '', currentPassword: '' }));
      setError('');
      pushToast('success', editing
        ? t('User "{{email}}" saved.', { email: form.email })
        : t('User "{{email}}" created.', { email: form.email }));
      load();
    } catch (err) {
      if (sendsCurrentPassword && isApiStatus(err, 403)) setError(t('Current password is incorrect.'));
      else setError(err instanceof Error ? err.message : t('Save failed.'));
    }
  }

  function handleDelete(id: string, email: string) {
    setConfirm({
      open: true, title: t('Delete User'),
      message: t('Delete user "{{email}}"? This cannot be undone.', { email }),
      resourceName: email,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        if (!(await deletion.run({ kind: 'user', action: () => deleteUser(id) }))) return;
        pushToast('warning', t('User "{{email}}" deleted.', { email }));
        load();
      },
    });
  }

  function handleBulkDelete() {
    setConfirm({
      open: true, title: t('Delete Selected Users'),
      message: t('Delete {{count}} user(s)?', { count: selected.length }),
      resourceName: `${selected.length} user(s)`,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        const ids = [...selected]; setSelected([]);
        let failed = 0;
        await deletion.run({
          kind: 'user',
          count: ids.length,
          action: async () => {
            failed = 0;
            for (const id of ids) { try { await deleteUser(id); } catch { failed++; } }
          },
        });
        const success = ids.length - failed;
        if (success > 0) {
          pushToast(failed > 0 ? 'warning' : 'success', failed > 0
            ? t('Deleted {{success}} users. {{failed}} failed.', { success, failed })
            : t('Deleted {{success}} users.', { success }));
        }
        if (failed > 0) setError(t('Deleted {{success}}, {{failed}} failed.', { success: ids.length - failed, failed }));
        load();
      },
    });
  }

  const columns: DataTableColumn<UserMaster>[] = [
    {
      key: 'email', label: t('Email'), headerTitle: t('Address the user signs in with.'), required: true, sortKey: 'email',
      filter: <input type="text" className="col-filter" aria-label={t('Filter by email')} value={colFilters.email} onChange={e => { setColFilters(f => ({ ...f, email: e.target.value })); setPageNumber(1); }} placeholder={t('Search...')} />,
      render: (u) => <strong>{u.email}</strong>,
    },
    {
      key: 'id', label: t('ID'), headerTitle: t('User ID (usr_ prefix), used by the API.'), required: true, cellClassName: 'mono text-dim table-id-cell',
      render: (u) => (
        <span className="id-display">
          <span className="id-value" title={u.id}>{u.id}</span>
          <CopyButton text={u.id} onClick={e => e.stopPropagation()} />
        </span>
      ),
    },
    {
      key: 'name', label: t('Name'), headerTitle: t('First and last name, if set.'), sortKey: 'firstName',
      clearFilter: () => setColFilters(f => ({ ...f, firstName: '' })),
      filter: <input type="text" className="col-filter" aria-label={t('Filter by name')} value={colFilters.firstName} onChange={e => { setColFilters(f => ({ ...f, firstName: e.target.value })); setPageNumber(1); }} placeholder={t('Search...')} />,
      render: (u) => [u.firstName, u.lastName].filter(Boolean).join(' ') || '-',
    },
    {
      key: 'tenant', label: t('Tenant'), headerTitle: t('Tenant the user belongs to.'), cellClassName: 'text-dim',
      clearFilter: () => setColFilters(f => ({ ...f, tenantId: '' })),
      filter: (
        <select aria-label={t('All tenants')}
          className="col-filter"
          value={colFilters.tenantId}
          onChange={e => { setColFilters(f => ({ ...f, tenantId: e.target.value })); setPageNumber(1); }}
        >
          <option value="">{t('All tenants')}</option>
          {tenants.map(tn => (
            <option key={tn.id} value={tn.id}>{tn.name}</option>
          ))}
        </select>
      ),
      render: (u) => tenantName(u.tenantId),
    },
    { key: 'isAdmin', label: t('Global Admin'), headerTitle: t('Yes means the user administers the whole server and every tenant.'), sortKey: 'isAdmin', render: (u) => (u.isAdmin ? t('Yes') : t('No')) },
    { key: 'isTenantAdmin', label: t('Tenant Admin'), headerTitle: t('Yes means the user can manage users and resources inside their tenant.'), render: (u) => (u.isTenantAdmin ? t('Yes') : t('No')) },
    { key: 'active', label: t('Active'), headerTitle: t('Whether the user can sign in and use the API.'), sortKey: 'active', render: (u) => (u.active ? t('Yes') : t('No')) },
    {
      key: 'createdUtc', label: t('Created'), headerTitle: t('When the user account was created.'), sortKey: 'createdUtc', cellClassName: 'text-dim cell-nowrap',
      cellTitle: (u) => formatDateTime(u.createdUtc), render: (u) => formatRelativeTime(u.createdUtc),
    },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (u) => (
        <ActionMenu id={u.id} items={[
          ...(remoteProxyMode ? [] : [{ label: 'Edit', onClick: () => openEdit(u) }]),
          { label: 'View JSON', onClick: () => setJsonData({ open: true, title: `${t('User')}: ${u.email}`, data: u }) },
          ...((isAdmin || isTenantAdmin) && !remoteProxyMode ? [{ label: 'Delete', danger: true as const, onClick: () => handleDelete(u.id, u.email) }] : []),
        ]} />
      ),
    },
  ];

  return (
    <div>
      <div className="view-header">
        <div>
          <h2>{t('Users')}</h2>
          <p className="text-dim view-subtitle">
            {isAdmin
              ? t('Manage user accounts across all tenants.')
              : isTenantAdmin
                ? t('Manage user accounts within your tenant.')
                : t('View and update your own user account.')}
          </p>
        </div>
        <div className="view-actions">
          {(isAdmin || isTenantAdmin) && !remoteProxyMode && selected.length > 0 && <button className="btn btn-sm btn-danger" onClick={handleBulkDelete} title={t('Permanently delete the selected users and their credentials. Cannot be undone. Asks first.')}>{t('Delete Selected')} ({selected.length})</button>}
          {(isAdmin || isTenantAdmin) && !remoteProxyMode && <button className="btn btn-primary btn-sm" onClick={openCreate} title={t('Add a user account that can sign in to this tenant.')}>+ {t('User')}</button>}
        </div>
      </div>

      <ErrorModal error={error} onClose={() => setError('')} />
      {remoteProxyMode && (
        <div className="alert alert-warning" style={{ marginBottom: '1rem' }}>
          {t(
            'This page is connected through Armada.Proxy for {{instanceId}}. User create, edit, and delete actions are blocked in remote mode.',
            { instanceId: proxyContext?.selectedInstanceId ?? t('the selected deployment') },
          )}
        </div>
      )}

      {showForm && (
        <div className="modal-overlay" onClick={() => setShowForm(false)}>
          <form className="modal" onClick={e => e.stopPropagation()} onSubmit={handleSubmit}>
            <ModalHeader onClose={() => setShowForm(false)}><h3>{editing ? t('Edit User') : t('Create User')}</h3></ModalHeader>
            <label title={t('Sign-in address for this user, for example alex@example.com. Must be unique within the tenant.')}>{t('Email')}<input type="email" value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} required title={t('Sign-in address for this user, for example alex@example.com. Must be unique within the tenant.')} /></label>
            <label title={t('Optional given name shown in lists and on work the user starts.')}>{t('First Name')}<input value={form.firstName} onChange={e => setForm({ ...form, firstName: e.target.value })} title={t('Optional given name shown in lists and on work the user starts.')} /></label>
            <label title={t('Optional family name shown in lists.')}>{t('Last Name')}<input value={form.lastName} onChange={e => setForm({ ...form, lastName: e.target.value })} title={t('Optional family name shown in lists.')} /></label>
            <label title={t('Password the user signs in with. When editing, leave blank to keep the current one; a new one takes effect at the next sign-in.')}>
              {editing ? t('New Password') : t('Password')}
              <input
                type="password"
                title={t('Password the user signs in with. When editing, leave blank to keep the current one; a new one takes effect at the next sign-in.')}
                value={form.password}
                onChange={e => setForm({ ...form, password: e.target.value })}
                required={!editing}
                placeholder={editing ? t('Leave blank to keep current password') : t('Enter password')}
              />
            </label>
            <label title={t('Type the same password again to catch typos. Required whenever a password is entered above.')}>
              {editing ? t('Confirm New Password') : t('Confirm Password')}
              <input
                type="password"
                title={t('Type the same password again to catch typos. Required whenever a password is entered above.')}
                value={form.confirmPassword}
                onChange={e => setForm({ ...form, confirmPassword: e.target.value })}
                required={!editing || !!form.password}
                placeholder={editing ? t('Repeat new password') : t('Repeat password')}
              />
            </label>
            {editingSelf && (
              <label title={t('Your current password. Needed only when you change your own password.')}>
                {t('Current Password')}
                <input
                  type="password"
                  title={t('Your current password. Needed only when you change your own password.')}
                  autoComplete="current-password"
                  value={form.currentPassword}
                  onChange={e => setForm({ ...form, currentPassword: e.target.value })}
                  required={changingOwnPassword}
                  placeholder={t('Required to change your own password')}
                />
              </label>
            )}
            <label title={t('Tenant the user belongs to; they see only its fleets, vessels, and work. Only global admins can choose or change it.')}>{t('Tenant')}
              <select
                title={t('Tenant the user belongs to; they see only its fleets, vessels, and work. Only global admins can choose or change it.')}
                value={form.tenantId}
                onChange={e => setForm({ ...form, tenantId: e.target.value })}
                required
                disabled={!isAdmin}
              >
                {isAdmin && <option value="">{t('Select tenant...')}</option>}
                {(isAdmin ? tenants : tenants.filter(t => t.id === form.tenantId || t.id === user?.tenant?.id)).map(t => (
                  <option key={t.id} value={t.id}>{t.name}</option>
                ))}
              </select>
            </label>
            {isAdmin && <label className="checkbox-label" title={t('Global admins manage every tenant, server settings, restarts, and factory reset. Give this only to people who run the server.')}><input type="checkbox" title={t('Global admins manage every tenant, server settings, restarts, and factory reset. Give this only to people who run the server.')} checked={form.isAdmin} onChange={e => setForm({ ...form, isAdmin: e.target.checked })} /> {t('Global Admin')}</label>}
            {isTenantAdmin && <label className="checkbox-label" title={t('Tenant admins can manage users, credentials, fleets, vessels, captains, and other settings inside this tenant only.')}><input type="checkbox" title={t('Tenant admins can manage users, credentials, fleets, vessels, captains, and other settings inside this tenant only.')} checked={form.isTenantAdmin} onChange={e => setForm({ ...form, isTenantAdmin: e.target.checked })} /> {t('Tenant Admin')}</label>}
            {editing && <label className="checkbox-label" title={t('Uncheck to block sign-in and API access for this user without deleting them. Their tokens stop working too.')}><input type="checkbox" title={t('Uncheck to block sign-in and API access for this user without deleting them. Their tokens stop working too.')} checked={form.active} onChange={e => setForm({ ...form, active: e.target.checked })} /> {t('Active')}</label>}
            <div className="modal-actions">
              <button type="submit" className="btn btn-primary" title={editing ? t('Save the changes to this user.') : t('Create the user. They can sign in right away with the email and password.')}>{t('Save')}</button>
              <button type="button" className="btn" onClick={() => setShowForm(false)}>{t('Cancel')}</button>
            </div>
          </form>
        </div>
      )}

      <JsonViewer open={jsonData.open} title={jsonData.title} data={jsonData.data} onClose={() => setJsonData({ open: false, title: '', data: null })} />
      {deletion.dialog}
      <ConfirmDialog open={confirm.open} title={confirm.title} message={confirm.message} resourceName={confirm.resourceName} danger requireDeleteConfirm onConfirm={confirm.onConfirm} onCancel={() => setConfirm(c => ({ ...c, open: false }))} />

      <DataTable
        tableKey="users"
        columns={columns}
        rows={paginated}
        rowKey={(u) => u.id}
        onRowClick={(u) => (remoteProxyMode
          ? setJsonData({ open: true, title: `${t('User')}: ${u.email}`, data: u })
          : openEdit(u))}
        sort={{ field: sortField, dir: sortDir, onSort: (f) => handleSort(f as SortField) }}
        pagination={{
          pageNumber: currentPage, pageSize, totalPages, totalRecords: sorted.length,
          onPageChange: (p) => setPageNumber(p),
          onPageSizeChange: (s) => { setPageSize(s); setPageNumber(1); },
        }}
        autoRefresh={{ seconds: refreshSeconds, onChange: setRefreshSeconds }}
        onRefresh={load}
        refreshTitle="Refresh users"
        selection={{
          isSelected: (u) => selected.includes(u.id),
          onToggle: (u) => toggleSelect(u.id),
          allSelected,
          onToggleAll: (checked) => (checked ? setSelected(filtered.map(u => u.id)) : setSelected([])),
          selectAllLabel: t('Select all users'),
          rowLabel: () => t('Select this user'),
        }}
        loading={loading}
        emptyMessage={t('No users match filters.')}
        placeholder={items.length > 0 ? undefined : !loaded
          ? <LoadingIndicator compact label={t('Loading...')} />
          : <p className="text-dim">{t('No users found.')}</p>}
      />
    </div>
  );
}
