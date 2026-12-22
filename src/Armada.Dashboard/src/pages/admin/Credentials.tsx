import { useEffect, useState, useMemo, useCallback } from 'react';
import {
  listCredentials, createCredential, createEnrollmentCode, createHarborCredential, createHarnessCredential, createProvisioningCredential,
  getCredentialApprovals, listReveals, updateCredential, deleteCredential, rotateCredential, rotateCredentialsIssuedBeforeUpgrade, listHarbors, listUsers, listTenants, apiErrorMessage, enumerateSecrets,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Credential, CredentialKind, Harbor, LentApproval, Reveal, UserMaster, TenantMetadata } from 'armada-ai-client/types/models';
import DataTable, { type DataTableColumn } from '../../components/shared/DataTable';
import ActionMenu from '../../components/shared/ActionMenu';
import ConfirmDialog from '../../components/shared/ConfirmDialog';
import JsonViewer from '../../components/shared/JsonViewer';
import CopyButton from '../../components/shared/CopyButton';
import { useAutoRefresh } from '../../lib/useAutoRefresh';
import { useAuth } from '../../context/AuthContext';
import ErrorModal from '../../components/shared/ErrorModal';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { useProxySessionContext } from '../../lib/useProxySessionContext';
import { usePersistedPageSize } from '../../lib/usePersistedPageSize';
import { useDeleteProgress } from '../../lib/useDeleteProgress';
import LentApprovalsDialog, { APPROVAL_LABELS } from '../../components/credentials/LentApprovalsDialog';
import RevealDialog from '../../components/credentials/RevealDialog';
import RevealScopeDialog from '../../components/vault/RevealScopeDialog';
import ChangePasswordDialog from '../../components/credentials/ChangePasswordDialog';
import RevealsDialog from '../../components/credentials/RevealsDialog';
import TokenValueDialog from '../../components/credentials/TokenValueDialog';
import ModalHeader from '../../components/shared/ModalHeader';

/** What the create form makes: a token of a kind, or a code that a computer trades for one. */
type CreateKind = Exclude<CredentialKind, 'Session'> | 'EnrollmentCode';

/** English words for each kind; the text is the translation key. */
const KIND_LABELS: Record<CreateKind | 'Session', string> = {
  Session: 'Session', Personal: 'Personal', Harness: 'Agent', Harbor: 'Harbor token', Provisioning: 'Provisioning', EnrollmentCode: 'Enrollment code',
};

const KIND_HELP: Record<CreateKind, string> = {
  Personal: 'For your own scripts and the CLI. It may do what you may do, except what needs a signed-in person.',
  Harness: 'For an agent such as Claude Code or Codex. It may do less than you: approvals stay with you unless you lend them.',
  Harbor: 'For one computer that runs Harbor. It can connect that Harbor and nothing else.',
  Provisioning: 'For the service that signs people up on a hosted Admiral. It may manage tenants, users and their tokens.',
  EnrollmentCode: 'A code that a computer trades once for its token, so no token is typed or sent around.',
};

const EMPTY_FORM = { kind: 'Personal' as CreateKind, harborId: '', expires: '', userId: '', tenantId: '', name: '', active: true };

/** A UTC time as the value of a datetime-local input. */
function localInput(utc: string | null): string {
  if (!utc) return '';
  const date = new Date(utc);
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

type SortField = 'name' | 'userId' | 'active' | 'createdUtc';
type SortDir = 'asc' | 'desc';

export default function Credentials() {
  const { user, isAdmin, isTenantAdmin } = useAuth();
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const deletion = useDeleteProgress();
  const { pushToast } = useNotifications();
  const proxyContext = useProxySessionContext();
  const [items, setItems] = useState<Credential[]>([]);
  const [users, setUsers] = useState<UserMaster[]>([]);
  const [tenants, setTenants] = useState<TenantMetadata[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [shown, setShown] = useState<{ title: string; message: string; value: string } | null>(null);
  const [revealing, setRevealing] = useState<Credential | null>(null);
  const [scoping, setScoping] = useState<Credential | null>(null);
  const [secretNames, setSecretNames] = useState<Record<string, string>>({});
  const [lending, setLending] = useState<Credential | null>(null);
  const [lent, setLent] = useState<Record<string, LentApproval[]>>({});
  const [lastReveals, setLastReveals] = useState<Map<string, Reveal> | null>(null);
  const [showReveals, setShowReveals] = useState(false);
  const [changingPassword, setChangingPassword] = useState(false);
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState<Credential | null>(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [selected, setSelected] = useState<string[]>([]);
  const [sortField, setSortField] = useState<SortField>('name');
  const [sortDir, setSortDir] = useState<SortDir>('asc');
  const [colFilters, setColFilters] = useState({ name: '', userId: '', tenantId: '', kind: '' });
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = usePersistedPageSize('admin-credentials', 25);
  const [jsonData, setJsonData] = useState<{ open: boolean; title: string; data: unknown }>({ open: false, title: '', data: null });
  const [confirm, setConfirm] = useState<{ open: boolean; title: string; message: string; resourceName?: string; replace?: boolean; onConfirm: () => void }>({ open: false, title: '', message: '', onConfirm: () => {} });
  const admin = isAdmin || isTenantAdmin;
  const remoteProxyMode = Boolean(proxyContext?.selectedInstanceId);

  const userName = useCallback((id: string) => {
    const u = users.find(u => u.id === id);
    return u?.email ?? id;
  }, [users]);

  const tenantName = useCallback((id: string) => tenants.find(t => t.id === id)?.name ?? id, [tenants]);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const tenantPromise = isAdmin
        ? listAll(listTenants)
        : Promise.resolve({
            objects: user?.tenant ? [user.tenant] : [],
          } as { objects: TenantMetadata[] });
      const [cResult, uResult, tResult] = await Promise.all([listAll(listCredentials), listAll(listUsers), tenantPromise]);
      setItems(cResult.objects);
      setUsers(uResult.objects);
      setTenants(tResult.objects);
      setError('');
    } catch { setError(t('Failed to load credentials.')); }
    finally { setLoading(false); }
  }, [isAdmin, t, user?.tenant]);

  useEffect(() => { load(); }, [load]);
  const { seconds: refreshSeconds, setSeconds: setRefreshSeconds } = useAutoRefresh('credentials', load);

  const filtered = useMemo(() =>
    items.filter(c =>
      (!colFilters.name || (c.name ?? '').toLowerCase().includes(colFilters.name.toLowerCase())) &&
      (!colFilters.kind || c.kind === colFilters.kind) &&
      (!colFilters.userId || c.userId === colFilters.userId) &&
      (!colFilters.tenantId || c.tenantId === colFilters.tenantId)
    ),
    [items, colFilters, userName]
  );

  const sorted = useMemo(() => {
    const arr = [...filtered];
    arr.sort((a, b) => {
      let va: string | number = '', vb: string | number = '';
      if (sortField === 'active') { va = a.active ? 1 : 0; vb = b.active ? 1 : 0; }
      else if (sortField === 'createdUtc') { va = a.createdUtc; vb = b.createdUtc; }
      else if (sortField === 'userId') { va = userName(a.userId).toLowerCase(); vb = userName(b.userId).toLowerCase(); }
      else { va = (a.name ?? '').toLowerCase(); vb = (b.name ?? '').toLowerCase(); }
      if (va < vb) return sortDir === 'asc' ? -1 : 1;
      if (va > vb) return sortDir === 'asc' ? 1 : -1;
      return 0;
    });
    return arr;
  }, [filtered, sortField, sortDir, userName]);

  const totalPages = Math.max(1, Math.ceil(sorted.length / pageSize));
  const currentPage = Math.min(pageNumber, totalPages);
  const paginated = useMemo(() => {
    const start = (currentPage - 1) * pageSize;
    return sorted.slice(start, start + pageSize);
  }, [sorted, currentPage, pageSize]);

  // What each agent token on this page was lent. The server keeps it with the token, so every row asks for its own.
  const harnessIds = paginated.filter((c) => c.kind === 'Harness').map((c) => c.id).join('|');
  useEffect(() => {
    for (const id of harnessIds.split('|').filter(Boolean)) {
      getCredentialApprovals(id).then((result) => setLent((current) => ({ ...current, [id]: result.approvals }))).catch(() => undefined);
    }
  }, [harnessIds, lending]);
  useEffect(() => {
    if (!admin || revealing) return;
    // Newest first, so the first one of a token is its last.
    listAll(listReveals).then((page) => setLastReveals(page.objects.reduce((map, reveal) => (map.has(reveal.subjectId) ? map : map.set(reveal.subjectId, reveal)), new Map<string, Reveal>()))).catch(() => undefined);
  }, [admin, revealing]);

  // The record lists secrets beside tokens, by id.
  useEffect(() => { if (showReveals) listAll(enumerateSecrets).then((page) => setSecretNames(Object.fromEntries(page.objects.map((secret) => [secret.id, secret.name])))).catch(() => undefined); }, [showReveals]);

  function handleSort(field: SortField) {
    if (sortField === field) setSortDir(d => d === 'asc' ? 'desc' : 'asc');
    else { setSortField(field); setSortDir('asc'); }
  }

  const allSelected = selected.length > 0 && selected.length === filtered.length;
  function toggleSelect(id: string) { setSelected(s => s.includes(id) ? s.filter(x => x !== id) : [...s, id]); }

  function openCreate() {
    if (remoteProxyMode) return;
    const owner = user?.user?.id ?? users[0]?.id ?? '';
    setForm({ ...EMPTY_FORM, userId: owner, tenantId: users.find(u => u.id === owner)?.tenantId ?? user?.tenant?.id ?? tenants[0]?.id ?? '' });
    listHarbors().then(setHarbors).catch(() => setHarbors([]));
    setEditing(null);
    setShowForm(true);
  }

  function openEdit(credential: Credential) {
    if (remoteProxyMode || credential.kind === 'Session') {
      setJsonData({ open: true, title: `${t('Credential')}: ${credential.name || credential.id}`, data: credential });
      return;
    }
    setForm({
      ...EMPTY_FORM,
      expires: localInput(credential.expiresUtc),
      userId: credential.userId,
      tenantId: credential.tenantId,
      name: credential.name ?? '',
      active: credential.active,
    });
    setEditing(credential);
    setShowForm(true);
  }

  const closeReveal = useCallback(() => setRevealing(null), []);
  const copyNow = t('Copy this value now and store it safely. Whoever has it can act as its owner.');

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    const expiresUtc = form.expires ? new Date(form.expires).toISOString() : null;
    try {
      if (editing) {
        await updateCredential(editing.id, {
          id: editing.id,
          userId: editing.userId,
          tenantId: editing.tenantId,
          name: form.name || null,
          active: form.active,
          // The exact time when the field was not touched: the input has no seconds, and a later time needs the password.
          expiresUtc: form.expires === localInput(editing.expiresUtc) ? editing.expiresUtc : expiresUtc,
        });
      } else {
        const request = { userId: form.userId, tenantId: form.tenantId, name: form.name || null, harborId: (form.kind === 'Harbor' || form.kind === 'EnrollmentCode') && form.harborId.trim() || null, expiresUtc: form.kind === 'EnrollmentCode' ? null : expiresUtc };
        if (form.kind === 'EnrollmentCode') {
          const made = await createEnrollmentCode(request);
          setShown({ title: t('Enrollment code'), message: t('Type this code on the other computer. It works once, until {{time}}.', { time: formatDateTime(made.expiresUtc) }), value: made.code ?? '' });
        } else {
          const create = { Personal: createCredential, Harness: createHarnessCredential, Harbor: createHarborCredential, Provisioning: createProvisioningCredential }[form.kind];
          const made = await create(request);
          setShown({ title: t('Credential created'), message: copyNow, value: made.bearerToken ?? '' });
        }
      }
      setShowForm(false);
      setEditing(null);
      pushToast('success', editing
        ? t('Credential "{{name}}" saved.', { name: form.name || editing.id })
        : t('Credential created.'));
      load();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, editing ? t('Update failed.') : t('Create failed.')));
    } finally {
      setBusy(false);
    }
  }

  function handleReplace(credential: Credential) {
    setConfirm({
      open: true, replace: true, title: t('Replace this token?'),
      message: t('"{{name}}" gets a new value. The old one stops working at once, so everything that uses it needs the new one.', { name: credential.name || credential.id }),
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        try {
          const made = await rotateCredential(credential.id);
          setShown({ title: t('Token replaced'), message: copyNow, value: made.bearerToken ?? '' });
          load();
        } catch (err: unknown) {
          setError(apiErrorMessage(err, t('The change could not be saved.')));
        }
      },
    });
  }

  function handleReplaceOld() {
    setConfirm({
      open: true, replace: true, title: t('Replace every token from before the upgrade?'),
      message: t('Their values stop working at once. Show each new value afterwards and put it where the old one was.'),
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        let replaced = 0;
        try {
          for (let remaining = 1; remaining > 0;) {
            const result = await rotateCredentialsIssuedBeforeUpgrade();
            replaced += result.rotated.length;
            remaining = result.rotated.length > 0 ? result.remaining : 0;
          }
          pushToast('success', t('Replaced {{count}} tokens.', { count: replaced }));
        } catch (err: unknown) {
          setError(apiErrorMessage(err, t('The change could not be saved.')));
        }
        load();
      },
    });
  }

  function handleDelete(id: string, name: string) {
    setConfirm({
      open: true, title: t('Delete Credential'),
      message: t('Delete credential "{{name}}"? This cannot be undone.', { name: name || id }),
      resourceName: name || id,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        if (!(await deletion.run({ kind: 'credential', action: () => deleteCredential(id) }))) return;
        pushToast('warning', t('Credential "{{name}}" deleted.', { name: name || id }));
        load();
      },
    });
  }

  function handleBulkDelete() {
    setConfirm({
      open: true, title: t('Delete Selected Credentials'),
      message: t('Delete {{count}} credential(s)?', { count: selected.length }),
      resourceName: `${selected.length} credential(s)`,
      onConfirm: async () => {
        setConfirm(c => ({ ...c, open: false }));
        const ids = [...selected]; setSelected([]);
        let failed = 0;
        await deletion.run({
          kind: 'credential',
          count: ids.length,
          action: async () => {
            failed = 0;
            for (const id of ids) { try { await deleteCredential(id); } catch { failed++; } }
          },
        });
        const success = ids.length - failed;
        if (success > 0) {
          pushToast(failed > 0 ? 'warning' : 'success', failed > 0
            ? t('Deleted {{success}} credentials. {{failed}} failed.', { success, failed })
            : t('Deleted {{success}} credentials.', { success }));
        }
        if (failed > 0) setError(t('Deleted {{success}}, {{failed}} failed.', { success: ids.length - failed, failed }));
        load();
      },
    });
  }

  const columns: DataTableColumn<Credential>[] = [
    {
      key: 'id', label: t('ID'), headerTitle: t('Credential ID (crd_ prefix), used to edit or delete it through the API. It is not the token.'), required: true, cellClassName: 'mono text-dim table-id-cell',
      render: (c) => (
        <span className="id-display">
          <span className="id-value" title={c.id}>{c.id}</span>
          <CopyButton text={c.id} onClick={e => e.stopPropagation()} />
        </span>
      ),
    },
    {
      key: 'name', label: t('Name'), headerTitle: t('Label given to the token when it was created.'), required: true, sortKey: 'name',
      filter: <input type="text" className="col-filter" aria-label={t('Filter by name')} value={colFilters.name} onChange={e => { setColFilters(f => ({ ...f, name: e.target.value })); setPageNumber(1); }} placeholder={t('Search...')} />,
      render: (c) => <strong>{c.name || '-'}</strong>,
    },
    {
      key: 'user', label: t('User'), headerTitle: t('User the token acts as.'), sortKey: 'userId', cellClassName: 'text-dim',
      clearFilter: () => setColFilters(f => ({ ...f, userId: '' })),
      filter: (
        <select aria-label={t('All users')}
          className="col-filter"
          value={colFilters.userId}
          onChange={e => { setColFilters(f => ({ ...f, userId: e.target.value })); setPageNumber(1); }}
        >
          <option value="">{t('All users')}</option>
          {users.map(u => (
            <option key={u.id} value={u.id}>{u.email}</option>
          ))}
        </select>
      ),
      render: (c) => userName(c.userId),
    },
    {
      key: 'tenant', label: t('Tenant'), headerTitle: t('Tenant the token works in.'), cellClassName: 'text-dim',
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
      render: (c) => tenantName(c.tenantId),
    },
    {
      key: 'kind', label: t('Kind'), headerTitle: t('What the token is for, which decides what it may do.'), cellClassName: 'cell-nowrap',
      clearFilter: () => setColFilters(f => ({ ...f, kind: '' })),
      filter: (
        <select aria-label={t('All kinds')} className="col-filter" value={colFilters.kind} onChange={e => { setColFilters(f => ({ ...f, kind: e.target.value })); setPageNumber(1); }}>
          <option value="">{t('All kinds')}</option>
          {(['Session', 'Personal', 'Harness', 'Harbor', 'Provisioning'] as const).map(kind => <option key={kind} value={kind}>{t(KIND_LABELS[kind])}</option>)}
        </select>
      ),
      render: (c) => (
        <span title={c.scope ?? c.client ?? undefined}>
          {t(KIND_LABELS[c.kind] ?? c.kind)}{c.scope ? ` (${c.scope})` : c.kind === 'Session' && c.client ? ` (${c.client})` : ''}
        </span>
      ),
    },
    {
      key: 'expiresUtc', label: t('Expires'), cellClassName: 'text-dim cell-nowrap',
      render: (c) => (c.expiresUtc ? formatDateTime(c.expiresUtc) : t('Never')),
    },
    {
      key: 'lastUsedUtc', label: t('Last used'), cellClassName: 'text-dim cell-nowrap',
      cellTitle: (c) => formatDateTime(c.lastUsedUtc), render: (c) => (c.lastUsedUtc ? formatRelativeTime(c.lastUsedUtc) : t('Never')),
    },
    {
      key: 'lent', label: t('Lent permissions'), headerTitle: t('What the agent that uses this token may approve in the owner\'s name.'),
      render: (c) => (c.kind !== 'Harness' ? '-' : lent[c.id]?.length ? lent[c.id].map((item) => t(APPROVAL_LABELS[item.kind] ?? item.kind)).join(', ') : lent[c.id] ? t('None') : '-'),
    },
    ...(admin ? [{
      key: 'revealed', label: t('Last shown to'), headerTitle: t('Who looked at the stored token last, and when.'), cellClassName: 'text-dim',
      cellTitle: (c: Credential) => lastReveals?.get(c.id)?.reason ?? '',
      render: (c: Credential) => { const reveal = lastReveals?.get(c.id); return reveal ? `${userName(reveal.revealedByUserId)}, ${formatRelativeTime(reveal.createdUtc)}` : lastReveals ? t('Nobody') : '-'; },
    }] : []),
    { key: 'active', label: t('Active'), headerTitle: t('Whether the token is accepted. Inactive tokens are rejected but kept.'), sortKey: 'active', render: (c) => (c.active ? t('Yes') : t('No')) },
    {
      key: 'createdUtc', label: t('Created'), headerTitle: t('When the credential was created.'), sortKey: 'createdUtc', cellClassName: 'text-dim cell-nowrap',
      cellTitle: (c) => formatDateTime(c.createdUtc), render: (c) => formatRelativeTime(c.createdUtc),
    },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (c) => (
        <ActionMenu id={c.id} items={[
          ...(remoteProxyMode || c.kind === 'Session' ? [] : [
            { label: 'Edit', onClick: () => openEdit(c) },
            ...(admin ? [{ label: 'Show token', onClick: () => setRevealing(c) }] : []),
            { label: 'Replace', onClick: () => handleReplace(c) },
            ...(admin && c.kind === 'Personal' ? [{ label: 'Secrets it can read', title: 'Choose which secrets of the vault a script with this token can read.', onClick: () => setScoping(c) }] : []),
            ...(c.kind === 'Harness' && c.userId === user?.user?.id ? [{ label: 'Lend approvals', onClick: () => setLending(c) }] : []),
          ]),
          { label: 'View JSON', onClick: () => setJsonData({ open: true, title: `${t('Credential')}: ${c.name || c.id}`, data: c }) },
          ...(remoteProxyMode ? [] : [{ label: 'Delete', danger: true, onClick: () => handleDelete(c.id, c.name ?? '') }]),
        ]} />
      ),
    },
  ];

  return (
    <div>
      <div className="view-header">
        <div>
          <h2>{t('Access')}</h2>
          <p className="text-dim view-subtitle">{isAdmin ? t('Manage tokens and sessions across all tenants.') : isTenantAdmin ? t('Manage tokens and sessions within your tenant.') : t('Manage your tokens and sessions.')}</p>
        </div>
        <div className="view-actions">
          {!remoteProxyMode && selected.length > 0 && <button className="btn btn-sm btn-danger" onClick={handleBulkDelete} title={t('Permanently delete the selected credentials. Anything using those tokens stops working at once. Asks first.')}>{t('Delete Selected')} ({selected.length})</button>}
          {!remoteProxyMode && <button className="btn btn-sm" onClick={() => setChangingPassword(true)}>{t('Change password')}</button>}
          {admin && <button className="btn btn-sm" onClick={() => setShowReveals(true)} title={t('See who looked at a stored token again, when and why.')}>{t('Reveals')}</button>}
          {!remoteProxyMode && <button className="btn btn-primary btn-sm" onClick={openCreate} title={t('Create a token for a script, an agent or a computer, or a code that a computer trades for one.')}>+ {t('Credential')}</button>}
        </div>
      </div>

      <ErrorModal error={error} onClose={() => setError('')} />
      {changingPassword && <ChangePasswordDialog onClose={() => { setChangingPassword(false); void load(); }} />}
      {remoteProxyMode && (
        <div className="alert alert-warning" style={{ marginBottom: '1rem' }}>
          {t(
            'This page is connected through Armada.Proxy for {{instanceId}}. Credential create, edit, and delete actions are blocked in remote mode.',
            { instanceId: proxyContext?.selectedInstanceId ?? t('the selected deployment') },
          )}
        </div>
      )}

      {!remoteProxyMode && admin && items.some(c => c.issuedBeforeUpgrade) && (
        <div className="alert alert-warning" style={{ marginBottom: '1rem' }}>
          {t('{{count}} tokens are from before the upgrade to 2.0. Old backups hold them in readable form, so replace them.', { count: items.filter(c => c.issuedBeforeUpgrade).length })}{' '}
          <button type="button" className="btn btn-sm" onClick={handleReplaceOld}>{t('Replace them')}</button>
        </div>
      )}

      {shown && <TokenValueDialog title={shown.title} message={shown.message} value={shown.value} onClose={() => setShown(null)} />}
      {revealing && <RevealDialog credential={revealing} onClose={closeReveal} />}
      {scoping && <RevealScopeDialog credential={scoping} onClose={() => setScoping(null)} onSaved={(scope) => { setScoping(null); pushToast('success', scope.secrets.length === 0 ? t('The token reads no secret now.') : t('{count, plural, one {The token can read # secret.} other {The token can read # secrets.}}', { count: scope.secrets.length })); }} />}
      {lending && <LentApprovalsDialog credential={lending} onClose={() => setLending(null)} />}
      {showReveals && <RevealsDialog userName={userName} tokenName={(id) => items.find(c => c.id === id)?.name || secretNames[id] || id} onClose={() => setShowReveals(false)} />}

      {showForm && (
        <div className="modal-overlay" onClick={() => setShowForm(false)}>
          <form className="modal" onClick={e => e.stopPropagation()} onSubmit={handleSubmit}>
            <ModalHeader onClose={() => setShowForm(false)}><h3>{editing ? t('Edit Credential') : t('Create Credential')}</h3></ModalHeader>
            {!editing && (
              <label title={t(KIND_HELP[form.kind])}>{t('Kind')}
                <select value={form.kind} onChange={e => setForm({ ...form, kind: e.target.value as CreateKind })} title={t(KIND_HELP[form.kind])}>
                  {(Object.keys(KIND_HELP) as CreateKind[]).filter(kind => kind !== 'Provisioning' || isAdmin).map(kind => <option key={kind} value={kind}>{t(KIND_LABELS[kind])}</option>)}
                </select>
                <span className="text-dim">{t(KIND_HELP[form.kind])}</span>
              </label>
            )}
            {!editing && (form.kind === 'Harbor' || form.kind === 'EnrollmentCode') && (
              <label title={t('The ID of the Harbor, which its settings window shows. It may be one that has not connected yet.')}>{form.kind === 'Harbor' ? t('Harbor') : t('Harbor (empty for a personal token)')}
                <input list="credential-harbors" value={form.harborId} onChange={e => setForm({ ...form, harborId: e.target.value })} placeholder="hbr_..." required={form.kind === 'Harbor'} title={t('The ID of the Harbor, which its settings window shows. It may be one that has not connected yet.')} />
                <datalist id="credential-harbors">{harbors.map(h => <option key={h.id} value={h.id}>{h.name}</option>)}</datalist>
              </label>
            )}
            <label title={t('The user this token signs in as. API calls with it get that user permissions. Cannot be changed after creation.')}>{t('User')}
              <select title={t('The user this token signs in as. API calls with it get that user permissions. Cannot be changed after creation.')} value={form.userId} onChange={e => setForm({ ...form, userId: e.target.value })} required disabled={!!editing || (!isAdmin && !isTenantAdmin)}>
                <option value="">{t('Select user...')}</option>
                {users.map(u => <option key={u.id} value={u.id}>{u.email}</option>)}
              </select>
            </label>
            {isAdmin ? (
              <label title={t('The tenant the token works in. Must be a tenant the chosen user belongs to. Cannot be changed after creation.')}>{t('Tenant')}
                <select title={t('The tenant the token works in. Must be a tenant the chosen user belongs to. Cannot be changed after creation.')} value={form.tenantId} onChange={e => setForm({ ...form, tenantId: e.target.value })} required disabled={!!editing}>
                  <option value="">{t('Select tenant...')}</option>
                  {tenants.map(t => <option key={t.id} value={t.id}>{t.name}</option>)}
                </select>
              </label>
            ) : (
              <label title={t('Tokens you create work in your own tenant.')}>{t('Tenant')}<input value={tenantName(form.tenantId)} disabled title={t('Tokens you create work in your own tenant.')} /></label>
            )}
            <label title={t('Label to help you recognize the token later, for example CI/CD Token or laptop CLI. Optional; does not affect access.')}>{t('Name (optional)')}<input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} placeholder={t('e.g., CI/CD Token')} title={t('Label to help you recognize the token later, for example CI/CD Token or laptop CLI. Optional; does not affect access.')} /></label>
            {(editing || form.kind !== 'EnrollmentCode') && (
              <label title={t('When the token stops working by itself. Empty: never.')}>{t('Expires (optional)')}
                <input type="datetime-local" value={form.expires} onChange={e => setForm({ ...form, expires: e.target.value })} title={t('When the token stops working by itself. Empty: never.')} />
              </label>
            )}
            {editing && (
              <label className="checkbox-label" title={t('Uncheck to disable the token without deleting it. Requests using an inactive token are rejected until it is turned back on.')}>
                <input type="checkbox" title={t('Uncheck to disable the token without deleting it. Requests using an inactive token are rejected until it is turned back on.')} checked={form.active} onChange={e => setForm({ ...form, active: e.target.checked })} />
                {t('Active')}
              </label>
            )}
            <div className="modal-actions">
              <button type="button" className="btn" onClick={() => setShowForm(false)}>{t('Cancel')}</button>
              <button type="submit" className="btn btn-primary" disabled={busy}>{editing ? t('Save') : t('Create')}</button>
            </div>
          </form>
        </div>
      )}

      <JsonViewer open={jsonData.open} title={jsonData.title} data={jsonData.data} onClose={() => setJsonData({ open: false, title: '', data: null })} />
      {deletion.dialog}
      <ConfirmDialog open={confirm.open} title={confirm.title} message={confirm.message} resourceName={confirm.resourceName} danger={!confirm.replace} requireDeleteConfirm={!confirm.replace} confirmLabel={confirm.replace ? t('Replace') : undefined} onConfirm={confirm.onConfirm} onCancel={() => setConfirm(c => ({ ...c, open: false }))} />

      <DataTable
        tableKey="credentials"
        columns={columns}
        rows={paginated}
        rowKey={(c) => c.id}
        onRowClick={(c) => (remoteProxyMode
          ? setJsonData({ open: true, title: `${t('Credential')}: ${c.name || c.id}`, data: c })
          : openEdit(c))}
        sort={{ field: sortField, dir: sortDir, onSort: (f) => handleSort(f as SortField) }}
        pagination={{
          pageNumber: currentPage, pageSize, totalPages, totalRecords: sorted.length,
          onPageChange: (p) => setPageNumber(p),
          onPageSizeChange: (s) => { setPageSize(s); setPageNumber(1); },
        }}
        autoRefresh={{ seconds: refreshSeconds, onChange: setRefreshSeconds }}
        onRefresh={load}
        refreshTitle="Refresh credentials"
        selection={{
          isSelected: (c) => selected.includes(c.id),
          onToggle: (c) => toggleSelect(c.id),
          allSelected,
          onToggleAll: (checked) => (checked ? setSelected(filtered.map(c => c.id)) : setSelected([])),
          selectAllLabel: t('Select all credentials'),
          rowLabel: () => t('Select this credential'),
        }}
        emptyMessage={t('No credentials match filters.')}
        loading={loading && items.length === 0}
        placeholder={items.length > 0 || loading ? undefined : <p className="text-dim">{t('No credentials found.')}</p>}
      />
    </div>
  );
}
