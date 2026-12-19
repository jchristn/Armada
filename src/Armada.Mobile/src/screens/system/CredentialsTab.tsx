import { useMemo, useState } from 'react';
import { changePassword, deleteCredential, listCredentials, listTenants, listUsers, updateCredential, apiErrorMessage, isApiStatus } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Credential, CredentialKind, TenantMetadata } from 'armada-ai-client/types/models';
import { MIN_PASSWORD_LENGTH } from '@dashboard/lib/password';
import { useAuth } from '../../auth/AuthContext';
import { JsonSheet } from '../../components/resource/DetailParts';
import { FormSheet, bool, str, type FormField, type FormValues } from '../../components/resource/FormSheet';
import { ResourceList } from '../../components/resource/ResourceList';
import { useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useLoad } from '../../resource/useLoad';
import { LentApprovalsSheet } from './LentApprovalsSheet';
import { AdminRow, RemoteProxyBanner, typedDeleteMessage, useRemoteProxyMode } from './TenantAdminCommon';

/** English words for each kind; the text is the translation key. */
const KIND_LABELS: Record<CredentialKind, string> = {
  Session: 'Session', Personal: 'Personal', Harness: 'Agent', Harbor: 'Harbor', Provisioning: 'Provisioning',
};

/**
 * Settings > Credentials: tokens and sessions, with what each may do. A phone never shows a token, so one is created,
 * replaced and revealed in the dashboard. Edit changes the name and active flag only, and a session cannot be edited;
 * Change password asks what the dashboard asks, and keeps a password saved for Face ID sign-in current. View JSON; delete and bulk delete with the typed `delete` confirmation. Remote proxy mode is read-only.
 */
export function CredentialsTab() {
  const { t, formatRelativeTime } = useLocale();
  const { user, isAdmin, isTenantAdmin, updateSavedPassword } = useAuth();
  const { pushToast } = useNotifications();
  const { remote, instanceId } = useRemoteProxyMode();
  const { confirm, dialog } = useConfirm('credential-confirm');
  const ownTenant = user?.tenant ?? null;

  const { data, loading, refreshing, error, reload, refresh } = useLoad(async () => {
    const [credentials, users, tenants] = await Promise.all([
      listAll(listCredentials),
      listAll(listUsers),
      isAdmin ? listAll(listTenants) : Promise.resolve({ objects: ownTenant ? [ownTenant] : [] } as { objects: TenantMetadata[] }),
    ]);
    return { credentials: credentials.objects ?? [], users: users.objects ?? [], tenants: tenants.objects ?? [] };
  }, [isAdmin, ownTenant?.id], { fallbackError: t('Failed to load credentials.') });
  const items = useMemo(() => data?.credentials ?? [], [data]);
  const users = useMemo(() => data?.users ?? [], [data]);
  const tenants = useMemo(() => data?.tenants ?? [], [data]);
  const userName = (id: string) => users.find((u) => u.id === id)?.email ?? id;
  const tenantName = (id: string) => tenants.find((tn) => tn.id === id)?.name ?? id;

  const [search, setSearch] = useState('');
  const [userFilter, setUserFilter] = useState('all');
  const [tenantFilter, setTenantFilter] = useState('all');
  const [selected, setSelected] = useState<string[]>([]);
  const [editing, setEditing] = useState<Credential | null>(null);
  const [changingPassword, setChangingPassword] = useState(false);
  const [json, setJson] = useState<Credential | null>(null);
  const [permissions, setPermissions] = useState<Credential | null>(null);

  const filtered = useMemo(() => items
    .filter((c) => (!search || (c.name ?? '').toLowerCase().includes(search.toLowerCase()))
      && (userFilter === 'all' || c.userId === userFilter)
      && (tenantFilter === 'all' || c.tenantId === tenantFilter))
    .sort((a, b) => (a.name ?? '').toLowerCase().localeCompare((b.name ?? '').toLowerCase())), [items, search, userFilter, tenantFilter]);

  function remove(c: Credential) {
    const label = c.name || c.id;
    confirm({
      title: t('Delete Credential'),
      message: typedDeleteMessage(t, t('Delete credential "{{name}}"? This cannot be undone.', { name: label }), label),
      confirmLabel: t('Yes'),
      danger: true,
      typed: 'delete',
      onConfirm: async () => {
        try {
          await deleteCredential(c.id);
          pushToast('warning', t('Credential "{{name}}" deleted.', { name: label }));
        } catch {
          pushToast('error', t('Delete failed.'));
        }
        await reload();
      },
    });
  }

  function removeSelected() {
    const ids = [...selected];
    confirm({
      title: t('Delete Selected Credentials'),
      message: typedDeleteMessage(t, t('Delete {{count}} credential(s)?', { count: ids.length }), `${ids.length} credential(s)`),
      confirmLabel: t('Yes'),
      danger: true,
      typed: 'delete',
      onConfirm: async () => {
        setSelected([]);
        let failed = 0;
        for (const id of ids) { try { await deleteCredential(id); } catch { failed++; } }
        const success = ids.length - failed;
        if (success > 0) {
          pushToast(failed > 0 ? 'warning' : 'success', failed > 0
            ? t('Deleted {{success}} credentials. {{failed}} failed.', { success, failed })
            : t('Deleted {{success}} credentials.', { success }));
        }
        if (failed > 0) pushToast('error', t('Deleted {{success}}, {{failed}} failed.', { success, failed }));
        await reload();
      },
    });
  }

  function fields(v: FormValues): FormField[] {
    return [
      { kind: 'note', key: 'userId', label: `${t('User')}: ${userName(str(v, 'userId'))}` },
      { kind: 'note', key: 'tenantId', label: `${t('Tenant')}: ${tenantName(str(v, 'tenantId'))}` },
      { kind: 'text', key: 'name', label: t('Name (optional)'), placeholder: t('e.g., CI/CD Token') },
      { kind: 'switch', key: 'active', label: t('Active') },
    ];
  }

  const initial: FormValues = { userId: editing?.userId ?? '', tenantId: editing?.tenantId ?? '', name: editing?.name ?? '', active: editing?.active ?? true };

  const subtitle = isAdmin
    ? t('Manage tokens and sessions across all tenants.')
    : isTenantAdmin ? t('Manage tokens and sessions within your tenant.') : t('Manage your tokens and sessions.');

  return (
    <>
      <ResourceList
        testID="credentials"
        items={filtered}
        keyOf={(c) => c.id}
        loading={loading}
        error={error}
        onRetry={() => void reload()}
        refreshing={refreshing}
        onRefresh={() => void refresh()}
        search={{ value: search, onChange: setSearch, placeholder: t('Filter by name') }}
        filters={[
          { key: 'user', label: t('User'), value: userFilter, onChange: setUserFilter, options: [{ value: 'all', label: t('All users') }, ...users.map((u) => ({ value: u.id, label: u.email }))] },
          { key: 'tenant', label: t('Tenant'), value: tenantFilter, onChange: setTenantFilter, options: [{ value: 'all', label: t('All tenants') }, ...tenants.map((tn) => ({ value: tn.id, label: tn.name }))] },
        ]}
        header={(
          <>
            <AppText muted style={resourceStyles.pad}>{subtitle}</AppText>
            {remote ? <RemoteProxyBanner entity="Credential" instanceId={instanceId} /> : null}
            {!remote ? <Button label={t('Change password')} variant="secondary" onPress={() => setChangingPassword(true)} style={resourceStyles.create} testID="credentials-change-password" /> : null}
            {!remote ? <AppText variant="caption" muted style={resourceStyles.pad}>{t('A phone never shows the token itself. Create, replace or reveal a token in the dashboard on a computer.')}</AppText> : null}
            {!remote && selected.length > 0 ? (
              <Button label={`${t('Delete Selected')} (${selected.length})`} variant="danger" onPress={removeSelected} style={resourceStyles.create} testID="credentials-delete-selected" />
            ) : null}
          </>
        )}
        emptyTitle={items.length > 0 ? t('No credentials match filters.') : t('No credentials found.')}
        renderItem={(c) => (
          <AdminRow
            testID={`credential-row-${c.id}`}
            title={c.name || '-'}
            // What the token is for. A 1.x Admiral has no kinds and returns the masked token instead.
            subtitle={[userName(c.userId), tenantName(c.tenantId), c.kind ? t(KIND_LABELS[c.kind] ?? c.kind) : c.bearerToken].filter(Boolean).join(' \u2022 ')}
            badge={{ label: c.active ? t('Active') : t('Inactive'), tone: c.active ? 'success' : 'cancelled' }}
            meta={formatRelativeTime(c.createdUtc)}
            selected={selected.includes(c.id)}
            onPress={() => (c.kind ? setPermissions(c) : setJson(c))}
            onToggleSelect={!remote ? () => setSelected((s) => (s.includes(c.id) ? s.filter((x) => x !== c.id) : [...s, c.id])) : undefined}
            actions={[
              ...(c.kind ? [{ key: 'permissions', label: t('What it may do'), icon: 'shield-checkmark-outline' as const, onPress: () => setPermissions(c) }] : []),
              ...(remote || c.kind === 'Session' ? [] : [{ key: 'edit', label: t('Edit'), icon: 'create-outline' as const, onPress: () => setEditing(c) }]),
              { key: 'json', label: t('View JSON'), icon: 'code-slash-outline' as const, onPress: () => setJson(c) },
              ...(remote ? [] : [{ key: 'delete', label: t('Delete'), icon: 'trash-outline' as const, tone: 'danger' as const, onPress: () => remove(c) }]),
            ]}
          />
        )}
      />
      <FormSheet
        testID="credential-form"
        open={editing !== null}
        title={t('Edit Credential')}
        initial={initial}
        fields={fields}
        submitLabel={t('Save')}
        onClose={() => setEditing(null)}
        onSubmit={async (v) => {
          if (!editing) return;
          try {
            await updateCredential(editing.id, {
              id: editing.id, userId: editing.userId, tenantId: editing.tenantId,
              name: str(v, 'name') || null, active: bool(v, 'active'), expiresUtc: editing.expiresUtc,
            });
          } catch (err: unknown) {
            throw new Error(apiErrorMessage(err, t('Update failed.')));
          }
          pushToast('success', t('Credential "{{name}}" saved.', { name: str(v, 'name') || editing.id }));
          setEditing(null);
          await reload();
        }}
      />
      <FormSheet
        testID="change-password"
        open={changingPassword}
        title={t('Change password')}
        initial={{ note: '', current: '', next: '', again: '' }}
        fields={() => [
          { kind: 'note', key: 'note', label: t('Your other sessions end and have to sign in again. This one and your tokens keep working.') },
          { kind: 'secret', key: 'current', label: t('Current password'), required: true },
          { kind: 'secret', key: 'next', label: t('New password'), required: true },
          { kind: 'secret', key: 'again', label: t('Confirm new password'), required: true },
        ]}
        submitLabel={t('Change password')}
        onClose={() => setChangingPassword(false)}
        validate={(v) => (str(v, 'next').length < MIN_PASSWORD_LENGTH ? t('The new password must be at least 8 characters.')
          : str(v, 'next') !== str(v, 'again') ? t('The new passwords do not match.') : null)}
        onSubmit={async (v) => {
          const next = str(v, 'next');
          try {
            await changePassword({ CurrentPassword: str(v, 'current'), NewPassword: next });
          } catch (err: unknown) {
            throw new Error(isApiStatus(err, 403) ? t('Current password is incorrect.') : apiErrorMessage(err, t('The password could not be saved.')));
          }
          await updateSavedPassword(next);
          pushToast('success', t('Your password is changed, and your other sessions are ended.'));
          setChangingPassword(false);
          await reload();
        }}
      />
      {permissions ? <LentApprovalsSheet credential={permissions} readOnly={remote || permissions.userId !== user?.user?.id} onClose={() => setPermissions(null)} /> : null}
      <JsonSheet open={json !== null} title={json ? `${t('Credential')}: ${json.name || json.id}` : ''} data={json} onClose={() => setJson(null)} />
      {dialog}
    </>
  );
}
