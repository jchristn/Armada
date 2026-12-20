import { Redirect, useLocalSearchParams, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { getUpgradeReport } from 'armada-ai-client';
import { useAuth } from '../../auth/AuthContext';
import { HubScreen, type HubTab } from '../../components/resource/Hub';
import { useLocale } from '../../i18n/LocaleContext';
import { ChatTab } from './ChatTab';
import { CliPermissionsTab } from './CliPermissionsHub';
import { CredentialsTab } from './CredentialsTab';
import { FreezesTab } from './FreezesTab';
import { DiagnosticsTab } from './DiagnosticsTab';
import { ServerSettingsTab } from './ServerSettingsTab';
import { TenantsTab } from './TenantsTab';
import { StandingApprovalsTab } from './StandingApprovalsTab';
import { StorageTab } from './StorageTab';
import { UsersTab } from './UsersTab';
import { VaultTab } from './VaultTab';
import { WhatChangedTab } from './WhatChangedTab';

/**
 * The Settings hub (/server): Server, Storage (admins), CLI Tool Permissions, Diagnostics, Tenants (admins), Users
 * (admins and tenant admins), Access (the person's sign-ins and tokens, ?tab=credentials before 2.0.0), Vault (the
 * secrets by name), Chat (Slack and Teams), Guards (the freezes) and Auto-approve (admins and tenant admins: standing approvals, listed and revoked), as on the dashboard. What Changed is there only on a server that was
 * upgraded. Hidden tabs cannot be opened by ?tab= either; the server still enforces authorization.
 */
export function ServerHub() {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const { tab } = useLocalSearchParams<{ tab?: string }>();
  const [upgraded, setUpgraded] = useState(false);
  useEffect(() => {
    let mounted = true;
    getUpgradeReport().then((page) => { if (mounted) setUpgraded(Boolean(page?.report)); }).catch(() => undefined);
    return () => { mounted = false; };
  }, []);
  const tabs: HubTab[] = [
    { key: 'server', label: 'Server', render: () => <ServerSettingsTab /> },
    { key: 'storage', label: 'Storage', hidden: !isAdmin, render: () => <StorageTab /> },
    { key: 'cli-permissions', label: 'CLI Tool Permissions', render: () => <CliPermissionsTab /> },
    { key: 'diagnostics', label: 'Diagnostics', render: () => <DiagnosticsTab /> },
    { key: 'tenants', label: 'Tenants', hidden: !isAdmin, render: () => <TenantsTab /> },
    { key: 'users', label: 'Users', hidden: !admin, render: () => <UsersTab /> },
    { key: 'access', label: 'Access', render: () => <CredentialsTab /> },
    { key: 'vault', label: 'Vault', render: () => <VaultTab /> },
    { key: 'chat', label: 'Chat', render: () => <ChatTab /> },
    { key: 'guards', label: 'Guards', render: () => <FreezesTab /> },
    { key: 'auto-approve', label: 'Auto-approve', hidden: !admin, render: () => <StandingApprovalsTab /> },
    { key: 'what-changed', label: 'What Changed', hidden: !upgraded && tab !== 'what-changed', render: () => <WhatChangedTab /> },
  ];
  // What is sent to a person stands with the switches of this phone, in its own preferences.
  if (tab === 'notifications') return <Redirect href={'/preferences' as Href} />;
  // The Credentials tab of 1.x became Access; a bookmark to it keeps working.
  if (tab === 'credentials') return <Redirect href={'/server?tab=access' as Href} />;
  return <HubScreen title={t('Settings')} tabs={tabs} defaultKey="server" label={t('Settings sections')} testID="server" />;
}
