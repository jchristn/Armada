import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { apiErrorMessage, deleteSecret, enumerateSecrets, enumerateSecretUses, getSecret, listCredentials } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Credential, PageParams, Secret, SecretRevealScope } from 'armada-ai-client/types/models';
import SecretDetailCard from '../components/vault/SecretDetailCard';
import SecretFormDialog, { type SecretFormMode } from '../components/vault/SecretFormDialog';
import SecretRevealDialog from '../components/vault/SecretRevealDialog';
import SecretGrants from '../components/vault/SecretGrants';
import ActionMenu from '../components/shared/ActionMenu';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import WordBadge from '../components/shared/WordBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import type { SecretGrantDraft } from '../lib/secretGrants';
import { cannotShowReason, SECRET_EXPIRY_BADGE, SECRET_KIND_TEXT, secretHref, secretPlaceText } from '../lib/secrets';
import { useHarbors } from '../lib/useHarbors';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useServerTable } from '../lib/useServerTable';
import { useUserNames } from '../lib/useUserNames';

/** Settings > Vault: the secrets of the tenant, where each value is, when it expires, what reads it, and who receives it in a run. */
export default function Vault() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const read = useCallback((page: PageParams) => enumerateSecrets(page), []);
  const table = useServerTable(read, 'vault', t('The secrets could not be read.'));
  useLiveRefresh(['secret.'], () => void table.reload());
  const { harborName } = useHarbors();
  const [params, setParams] = useSearchParams();
  const openId = params.get('give') ? null : params.get('secret');
  const [lastUses, setLastUses] = useState<Record<string, string | null>>({});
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
    for (const { id } of table.rows) enumerateSecretUses({ secretId: id, maxResults: 1 }).then((page) => { if (active) setLastUses((current) => ({ ...current, [id]: page.objects[0]?.createdUtc ?? null })); }).catch(() => undefined);
    return () => { active = false; };
  }, [admin, table.rows]);
  useEffect(() => { if (admin) listAll(listCredentials).then((page) => setTokens(page.objects)).catch(() => undefined); }, [admin]);

  const person = (id: string | null) => userName(id) ?? id ?? '-';
  const tokenName = (id: string) => tokens.find((token) => token.id === id)?.name || id;
  const closeShow = useCallback(() => { setShowing(null); void table.reload(); }, [table.reload]);

  // A link to this screen can open one secret, or the form that gives one away with what it already knows.
  const without = useCallback((...names: string[]) => setParams((current) => { const next = new URLSearchParams(current); names.forEach((name) => next.delete(name)); return next; }, { replace: true }), [setParams]);
  const asked = params.get('give') ? params.toString() : '';
  const giveStart = useMemo<Partial<SecretGrantDraft> | null>(() => {
    if (!asked) return null;
    const known = new URLSearchParams(asked);
    const list = (name: string) => (known.get(name) ? [known.get(name) as string] : []);
    return { secretId: known.get('secret') ?? '', employeeId: known.get('employee') ?? '', registryIds: list('registry'), vesselIds: list('vessel') };
  }, [asked]);
  const clearGive = useCallback(() => without('give', 'secret', 'employee', 'registry', 'vessel'), [without]);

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
    { key: 'name', label: t('Name'), required: true, interactive: true, render: (row) => <><Link to={secretHref(row.id)}><strong>{row.name}</strong></Link>{row.description && <div className="text-dim">{row.description}</div>}</> },
    { key: 'kind', label: t('Kind'), render: (row) => t(SECRET_KIND_TEXT[row.kind] ?? row.kind) },
    { key: 'place', label: t('Where the value is'), render: (row) => secretPlaceText(t, row, harborName) },
    { key: 'preview', label: t('Ends with'), defaultHidden: true, headerTitle: t('The last four characters of a long value, to tell one from another.'), cellClassName: 'mono text-dim', render: (row) => (!row.hasValue ? t('No value') : row.valuePreview ?? '-') },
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
    { key: 'expires', label: t('Expires'), cellClassName: 'cell-nowrap', cellTitle: (row) => formatDateTime(row.expiresUtc), render: (row) => (!row.expiresUtc ? <span className="text-dim">{t('No date entered')}</span> : row.expiryStage !== 'None' ? <><WordBadge badge={SECRET_EXPIRY_BADGE[row.expiryStage]} /> <span className="text-dim">{formatRelativeTime(row.expiresUtc)}</span></> : formatRelativeTime(row.expiresUtc)) },
    ...(admin ? [{ key: 'used', label: t('Last used'), headerTitle: t('When a run last received it.'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row: Secret) => formatDateTime(lastUses[row.id]), render: (row: Secret) => { const at = lastUses[row.id]; return at === undefined ? '-' : at ? formatRelativeTime(at) : t('Never'); } }] : []),
    { key: 'revealed', label: t('Last shown'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastRevealedUtc), render: (row) => (row.lastRevealedUtc ? formatRelativeTime(row.lastRevealedUtc) : t('Never')) },
    ...(admin ? [{
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row: Secret) => (
        <span className="row-actions">
          <button type="button" className="btn btn-sm" disabled={cannotShowReason(row) !== null} title={cannotShowReason(row) ? t(cannotShowReason(row) ?? '') : undefined} onClick={() => setShowing(row)} aria-label={t('Show {{name}}', { name: row.name })}>{t('Show')}</button>
          <ActionMenu id={row.id} items={[
            ...(row.location === 'Admiral' ? [{ label: 'Replace value', title: 'Give the secret a new value. The old one cannot be read again.', onClick: () => setForm({ mode: 'replace', secret: row }) }] : []),
            { label: 'Edit', title: 'Change the name, the description and the expiry.', onClick: () => setForm({ mode: 'edit', secret: row }) },
            { label: 'Delete', danger: true, title: 'Remove the secret. You confirm first.', onClick: () => setDeleting(row) },
          ]} />
        </span>
      ),
    }] : []),
  ];

  return (
    <div>
      <PageHeader title={t('Vault')} subtitle={t('Passwords, tokens and keys. Everybody sees the names; only an administrator can show a value. An employee has one only when you give it.')}
        actions={admin && <button type="button" className="btn btn-primary btn-sm" onClick={() => setForm({ mode: 'create' })}>+ {t('Secret')}</button>} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {openId && <SecretDetailCard id={openId} harborName={harborName} userName={person} onClose={() => without('secret')} onReplace={admin ? (secret) => setForm({ mode: 'replace', secret }) : undefined} />}
      <DataTable tableKey="vault" columns={columns} rows={table.rows} rowKey={(row) => row.id} rowClassName={(row) => (row.id === openId ? 'is-wanted-row' : undefined)} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Vault')}
        emptyMessage={admin ? t('The vault is empty. Add the first secret with the button above.') : t('The vault is empty.')} />
      {admin && <p className="text-dim">{t('To let a script read a secret, open Access and choose "Secrets it can read" on its token.')} <Link to="/server?tab=access">{t('Open Access')}</Link></p>}
      {!openId && <SecretGrants start={giveStart} onStartHandled={clearGive} />}
      {form && <SecretFormDialog mode={form.mode} secret={form.secret} onClose={() => setForm(null)} onSaved={(saved) => { setForm(null); pushToast('success', t('{{name}} is saved.', { name: saved.name })); void table.reload(); }} />}
      {showing && <SecretRevealDialog secret={showing} userName={person} tokenName={tokenName} onClose={closeShow} />}
      <ConfirmDialog open={deleting !== null} title={t('Delete {{name}}?', { name: deleting?.name ?? '' })} message={t('Whatever uses this secret stops working, nobody receives it any more, and tokens can no longer read it. The record of who read it stays.')} requireDeleteConfirm resourceName={deleting?.name} danger confirmLabel={t('Delete')}
        onCancel={() => setDeleting(null)} onConfirm={() => { if (deleting) void remove(deleting); }} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
