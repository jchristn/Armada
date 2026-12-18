import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, deleteSecret, enumerateSecrets, getSecret, listCredentials } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Credential, PageParams, Secret, SecretRevealScope } from 'armada-ai-client/types/models';
import SecretFormDialog, { type SecretFormMode } from '../components/vault/SecretFormDialog';
import SecretRevealDialog from '../components/vault/SecretRevealDialog';
import ActionMenu from '../components/shared/ActionMenu';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { SECRET_KIND_TEXT } from '../lib/secrets';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useServerTable } from '../lib/useServerTable';
import { useUserNames } from '../lib/useUserNames';

/** Settings > Vault: the secrets of the tenant by name and kind, who wrote each, what can read each, and Show. */
export default function Vault() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const read = useCallback((page: PageParams) => enumerateSecrets(page), []);
  const table = useServerTable(read, 'vault', t('The secrets could not be read.'));
  useLiveRefresh(['secret.'], () => void table.reload());
  const [scopes, setScopes] = useState<Record<string, SecretRevealScope[]>>({});
  const [tokens, setTokens] = useState<Credential[]>([]);
  const [form, setForm] = useState<{ mode: SecretFormMode; secret?: Secret } | null>(null);
  const [showing, setShowing] = useState<Secret | null>(null);
  const [deleting, setDeleting] = useState<Secret | null>(null);
  const [error, setError] = useState('');

  // Which tokens read a secret comes with the secret itself, and only to an administrator.
  useEffect(() => {
    if (!admin) return undefined;
    let active = true;
    for (const { id } of table.rows) getSecret(id).then((secret) => { if (active) setScopes((current) => ({ ...current, [id]: secret.revealScopes ?? [] })); }).catch(() => undefined);
    return () => { active = false; };
  }, [admin, table.rows]);
  useEffect(() => { if (admin) listAll(listCredentials).then((page) => setTokens(page.objects)).catch(() => undefined); }, [admin]);

  const person = (id: string | null) => userName(id) ?? id ?? '-';
  const tokenName = (id: string) => tokens.find((token) => token.id === id)?.name || id;
  const closeShow = useCallback(() => { setShowing(null); void table.reload(); }, [table.reload]);

  async function remove(secret: Secret) {
    setDeleting(null);
    try {
      await deleteSecret(secret.id);
      pushToast('warning', t('{{name}} is deleted.', { name: secret.name }));
      void table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The secret could not be deleted.')));
    }
  }

  const columns: DataTableColumn<Secret>[] = [
    { key: 'name', label: t('Name'), required: true, render: (row) => <><strong>{row.name}</strong>{row.description && <div className="text-dim">{row.description}</div>}</> },
    { key: 'kind', label: t('Kind'), render: (row) => t(SECRET_KIND_TEXT[row.kind] ?? row.kind) },
    { key: 'preview', label: t('Ends with'), headerTitle: t('The last four characters of a long value, to tell one from another.'), cellClassName: 'mono text-dim', render: (row) => (!row.hasValue ? t('No value') : row.valuePreview ?? '-') },
    { key: 'by', label: t('Value written by'), cellTitle: (row) => formatDateTime(row.valueSetUtc), render: (row) => <>{person(row.valueSetByUserId ?? row.createdByUserId)}{row.valueSetUtc && <span className="text-dim"> {formatRelativeTime(row.valueSetUtc)}</span>}</> },
    ...(admin ? [{
      key: 'tokens', label: t('Tokens that can read it'), headerTitle: t('Personal tokens that read the value without a person. You choose them in Access, on the token.'),
      render: (row: Secret) => {
        const list = scopes[row.id];
        if (!list) return <span className="text-dim">-</span>;
        if (list.length === 0) return <span className="text-dim">{t('None')}</span>;
        return <span className="duty-badges">{list.map((scope) => <span key={scope.credentialId} className={`tag${scope.suspended ? ' warn' : ''}`} title={scope.suspended ? t('Reads nothing now: the person who gave this is no longer an administrator.') : t('Given by {{name}}', { name: person(scope.scopedByUserId) })}>{tokenName(scope.credentialId)}</span>)}</span>;
      },
    }] : []),
    { key: 'revealed', label: t('Last shown'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastRevealedUtc), render: (row) => (row.lastRevealedUtc ? formatRelativeTime(row.lastRevealedUtc) : t('Never')) },
    ...(admin ? [{
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row: Secret) => (
        <span className="row-actions">
          <button type="button" className="btn btn-sm" disabled={!row.hasValue} onClick={() => setShowing(row)} aria-label={t('Show {{name}}', { name: row.name })}>{t('Show')}</button>
          <ActionMenu id={row.id} items={[
            { label: 'Replace value', title: 'Give the secret a new value. The old one cannot be read again.', onClick: () => setForm({ mode: 'replace', secret: row }) },
            { label: 'Edit', title: 'Change the name and the description.', onClick: () => setForm({ mode: 'edit', secret: row }) },
            { label: 'Delete', danger: true, title: 'Remove the secret. You confirm first.', onClick: () => setDeleting(row) },
          ]} />
        </span>
      ),
    }] : []),
  ];

  return (
    <div>
      <PageHeader title={t('Vault')} subtitle={t('Passwords, tokens and keys that Armada keeps encrypted. Everybody sees the names; only an administrator can show a value.')}
        actions={admin && <button type="button" className="btn btn-primary btn-sm" onClick={() => setForm({ mode: 'create' })}>+ {t('Secret')}</button>} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="vault" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Vault')}
        emptyMessage={admin ? t('The vault is empty. Add the first secret with the button above.') : t('The vault is empty.')} />
      {admin && <p className="text-dim">{t('To let a script read a secret, open Access and choose "Secrets it can read" on its token.')} <Link to="/server?tab=access">{t('Open Access')}</Link></p>}
      {form && <SecretFormDialog mode={form.mode} secret={form.secret} onClose={() => setForm(null)} onSaved={(saved) => { setForm(null); pushToast('success', t('{{name}} is saved.', { name: saved.name })); void table.reload(); }} />}
      {showing && <SecretRevealDialog secret={showing} userName={person} tokenName={tokenName} onClose={closeShow} />}
      <ConfirmDialog open={deleting !== null} title={t('Delete {{name}}?', { name: deleting?.name ?? '' })} message={t('Whatever uses this secret stops working, and tokens can no longer read it. The record of who read it stays.')} requireDeleteConfirm resourceName={deleting?.name} danger confirmLabel={t('Delete')}
        onCancel={() => setDeleting(null)} onConfirm={() => { if (deleting) void remove(deleting); }} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
