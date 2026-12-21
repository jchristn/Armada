import { Redirect, useLocalSearchParams, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { getUpgradeReport } from 'armada-ai-client';
import { movedSettingsSearch } from '@dashboard/lib/settingsLayout';
import { useAuth } from '../../auth/AuthContext';
import { HubScreen, type HubTab } from '../../components/resource/Hub';
import { useLocale } from '../../i18n/LocaleContext';
import { ChatTab } from './ChatTab';
import { CliPermissionsTab } from './CliPermissionsHub';
import { CredentialsTab } from './CredentialsTab';
import { FreezesTab } from './FreezesTab';
import { DiagnosticsTab } from './DiagnosticsTab';
import { ServerSettingsTab } from './ServerSettingsTab';
import { SettingsSections } from './SettingsSections';
import { TenantsTab } from './TenantsTab';
import { StandingApprovalsTab } from './StandingApprovalsTab';
import { StorageTab } from './StorageTab';
import { UsersTab } from './UsersTab';
import { VaultTab } from './VaultTab';
import { WhatChangedTab } from './WhatChangedTab';

/**
 * The Settings hub (/server), as on the dashboard (lib/settingsLayout): Server, Access (sign-ins and tokens; Users for
 * admins and tenant admins, Tenants for admins), Security (Vault, CLI Tool Permissions, Auto-approve for admins and
 * tenant admins, Guards), Integrations (Chat) and Diagnostics (the checks; Storage for admins). The sections of a tab
 * are in ?part=. What Changed is there only on a server that was upgraded. The addresses of the tabs Settings had
 * before 2.0 (?tab=vault and so on) open their section; hidden tabs and sections cannot be opened by URL either, and
 * the server still enforces authorization.
 */
export function ServerHub() {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const params = useLocalSearchParams<Record<string, string>>();
  const tab = params.tab;
  const [upgraded, setUpgraded] = useState(false);
  useEffect(() => {
    let mounted = true;
    getUpgradeReport().then((page) => { if (mounted) setUpgraded(Boolean(page?.report)); }).catch(() => undefined);
    return () => { mounted = false; };
  }, []);
  const tabs: HubTab[] = [
    { key: 'server', label: 'Server', render: () => <ServerSettingsTab /> },
    {
      key: 'access', label: 'Access', render: () => <SettingsSections label={t('Access')} testID="server-access" sections={[
        { key: 'access', label: 'Access', render: () => <CredentialsTab /> },
        { key: 'users', label: 'Users', hidden: !admin, render: () => <UsersTab /> },
        { key: 'tenants', label: 'Tenants', hidden: !isAdmin, render: () => <TenantsTab /> },
      ]} />,
    },
    {
      key: 'security', label: 'Security', render: () => <SettingsSections label={t('Security')} testID="server-security" sections={[
        { key: 'vault', label: 'Vault', render: () => <VaultTab /> },
        { key: 'cli-permissions', label: 'CLI Tool Permissions', render: () => <CliPermissionsTab /> },
        { key: 'auto-approve', label: 'Auto-approve', hidden: !admin, render: () => <StandingApprovalsTab /> },
        { key: 'guards', label: 'Guards', render: () => <FreezesTab /> },
      ]} />,
    },
    {
      key: 'integrations', label: 'Integrations', render: () => <SettingsSections label={t('Integrations')} testID="server-integrations" sections={[
        { key: 'chat', label: 'Chat', render: () => <ChatTab /> },
      ]} />,
    },
    {
      key: 'diagnostics', label: 'Diagnostics', render: () => <SettingsSections label={t('Diagnostics')} testID="server-diagnostics" sections={[
        { key: 'diagnostics', label: 'Diagnostics', render: () => <DiagnosticsTab /> },
        { key: 'storage', label: 'Storage', hidden: !isAdmin, render: () => <StorageTab /> },
      ]} />,
    },
    { key: 'what-changed', label: 'What Changed', hidden: !upgraded && tab !== 'what-changed', render: () => <WhatChangedTab /> },
  ];
  // What is sent to a person stands with the switches of this phone, in its own preferences.
  if (tab === 'notifications') return <Redirect href={'/preferences' as Href} />;
  // A tab of Settings before 2.0 (or the Credentials tab of 1.x) is now a section of another tab.
  const moved = movedSettingsSearch(searchOf(params));
  if (moved) return <Redirect href={`/server${moved}` as Href} />;
  return <HubScreen title={t('Settings')} tabs={tabs} defaultKey="server" label={t('Settings sections')} testID="server" />;
}

function searchOf(params: Record<string, string | string[] | undefined>): string {
  const query = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    const one = Array.isArray(value) ? value[0] : value;
    if (one !== undefined) query.set(key, one);
  }
  return `?${query.toString()}`;
}
