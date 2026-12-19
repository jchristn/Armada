import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, getSettings, listA2ASigningKeys, rotateA2ASigningKey } from 'armada-ai-client';
import type { A2ASettings as Settings, A2ASigningKey } from 'armada-ai-client/types/models';
import AllowedNetworks from '../components/vault/AllowedNetworks';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import CopyButton from '../components/shared/CopyButton';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState, LoadingState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { useUserNames } from '../lib/useUserNames';

const KEY_STATE_TEXT: Record<A2ASigningKey['state'], string> = {
  Active: 'Signs every card.',
  Previous: 'Signs nothing new. Cards it signed are still valid until it ends.',
  Retired: 'Proves nothing any more.',
};

/** Settings > Outside Agents: how this server serves employees to agents outside it, the keys that sign their cards, and private networks. */
export default function A2ASettings() {
  const { t, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const [settings, setSettings] = useState<Settings | null>(null);
  const [settingsError, setSettingsError] = useState('');
  const [keys, setKeys] = useState<A2ASigningKey[] | null>(null);
  const [keyError, setKeyError] = useState('');
  const [rotating, setRotating] = useState(false);
  const [busy, setBusy] = useState(false);

  const loadSettings = useCallback(async () => {
    try {
      setSettings((await getSettings()).a2A ?? null);
      setSettingsError('');
    } catch (err: unknown) {
      setSettingsError(apiErrorMessage(err, t('The settings could not be read.')));
    }
  }, [t]);
  const loadKeys = useCallback(async () => {
    try {
      setKeys(await listA2ASigningKeys());
      setKeyError('');
    } catch (err: unknown) {
      setKeyError(apiErrorMessage(err, t('The signing keys could not be read.')));
    }
  }, [t]);
  useEffect(() => { if (isAdmin) void loadSettings(); }, [isAdmin, loadSettings]);
  useEffect(() => { if (isAdmin || isTenantAdmin) void loadKeys(); }, [isAdmin, isTenantAdmin, loadKeys]);

  async function rotate() {
    setRotating(false);
    try {
      setBusy(true);
      setKeys(await rotateA2ASigningKey());
      setKeyError('');
      pushToast('success', t('A new key signs the cards now.'));
    } catch (err: unknown) {
      setKeyError(apiErrorMessage(err, t('The key could not be replaced.')));
    } finally {
      setBusy(false);
    }
  }

  const keySet = `${(settings?.publicBaseUrl ?? window.location.origin).replace(/\/+$/, '')}/a2a/${encodeURIComponent(user?.user?.tenantId ?? 'default')}/.well-known/jwks.json`;
  const columns: DataTableColumn<A2ASigningKey>[] = [
    { key: 'id', label: t('Key'), required: true, cellClassName: 'mono', render: (row) => row.id },
    { key: 'state', label: t('Status'), render: (row) => <StatusBadge status={row.state} title={t(KEY_STATE_TEXT[row.state] ?? '')} /> },
    { key: 'created', label: t('Created'), cellClassName: 'text-dim cell-nowrap', render: (row) => formatDateTime(row.createdUtc) },
    { key: 'by', label: t('Created by'), render: (row) => userName(row.createdByUserId) ?? row.createdByUserId ?? 'Armada' },
    { key: 'until', label: t('Valid until'), cellClassName: 'text-dim cell-nowrap', render: (row) => (row.state === 'Active' ? t('Until you replace it') : formatDateTime(row.validUntilUtc)) },
  ];

  return (
    <div className="agent-card-tab">
      <PageHeader title={t('Outside Agents')} subtitle={t('How agents outside Armada reach your employees, and which private addresses Armada may reach. You choose who is exposed on each employee.')} />
      {isAdmin && (
        <section className="card" aria-labelledby="a2a-server">
          <h3 id="a2a-server">{t('The A2A server')}</h3>
          {settingsError ? <ErrorState message={settingsError} onRetry={() => void loadSettings()} /> : !settings ? <LoadingState /> : (
            <>
              {!settings.enabled && <p className="alert alert-warning" role="note">{t('It is turned off. Nobody outside Armada can reach any employee, whatever its exposure.')}</p>}
              <dl className="approval-facts">
                <div><dt>{t('Status')}</dt><dd>{settings.enabled ? t('On') : t('Off')}</dd></div>
                <div><dt>{t('Address on the cards')}</dt><dd>{settings.publicBaseUrl ? <code>{settings.publicBaseUrl}</code> : t('The address each card is read from')}</dd></div>
                <div><dt>{t('Protocols')}</dt><dd>{settings.bindings.join(', ')}</dd></div>
                <div><dt>{t('Largest message')}</dt><dd>{t('{{count}} KB', { count: Math.round(settings.maxMessageBytes / 1024) })}</dd></div>
                <div><dt>{t('A replaced key stays valid for')}</dt><dd>{t('{count, plural, one {# day} other {# days}}', { count: settings.previousKeyDays })}</dd></div>
              </dl>
              <p className="text-dim">{t('These come from the a2a section of settings.json. Change them there, then restart the server.')}</p>
            </>
          )}
        </section>
      )}
      <section className="card" aria-labelledby="a2a-keys">
        <div className="authority-sections-head">
          <h3 id="a2a-keys">{t('Keys that sign the cards')}</h3>
          <button type="button" className="btn btn-sm" onClick={() => setRotating(true)} disabled={busy || !keys}>{t('Replace the key')}</button>
        </div>
        <p className="text-dim">{t('A signature lets others check that a card came from you. They read your public keys here:')} <code>{keySet}</code> <CopyButton text={keySet} title={t('Copy the address of the keys.')} /></p>
        {keyError && <ErrorState message={keyError} onRetry={() => void loadKeys()} />}
        {keys === null ? !keyError && <LoadingState /> : <DataTable tableKey="a2a-keys" columns={columns} rows={keys} rowKey={(row) => row.id} ariaLabel={t('Keys that sign the cards')} emptyMessage={t('No key yet. Armada makes one when the first card is read.')} />}
      </section>
      <AllowedNetworks />
      <p className="text-dim"><Link to="/organization?tab=peers">{t('See peers')}</Link></p>
      <ConfirmDialog open={rotating} title={t('Replace the signing key?')} message={t('A new key signs every card from now on. Cards signed with the old one stay valid for a few days, so nobody has to do anything.')} confirmLabel={t('Replace the key')} onCancel={() => setRotating(false)} onConfirm={() => void rotate()} />
    </div>
  );
}
