import { lazy, Suspense, useEffect, useState, type ReactNode } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { getUpgradeReport } from 'armada-ai-client';
import SettingsSections, { type SettingsSection } from '../components/settings/SettingsSections';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useAuth } from '../context/AuthContext';
import { movedSettingsSearch, SETTINGS_GROUPS } from '../lib/settingsLayout';

const Server = lazy(() => import('./Server'));
const Storage = lazy(() => import('./Storage'));
const CliPermissions = lazy(() => import('./CliPermissions'));
const Doctor = lazy(() => import('./Doctor'));
const Tenants = lazy(() => import('./admin/Tenants'));
const Users = lazy(() => import('./admin/Users'));
const Credentials = lazy(() => import('./admin/Credentials'));
const Vault = lazy(() => import('./Vault'));
const A2ASettings = lazy(() => import('./A2ASettings'));
const ChatSettings = lazy(() => import('./ChatSettings'));
const Guards = lazy(() => import('./Guards'));
const StandingApprovals = lazy(() => import('./StandingApprovals'));
const NotificationSettings = lazy(() => import('./NotificationSettings'));
const WhatChanged = lazy(() => import('./WhatChanged'));

function panel(node: ReactNode): ReactNode {
  return <Suspense fallback={<p className="text-dim settings-loading" style={{ padding: '1rem' }}>Loading...</p>}>{node}</Suspense>;
}

/**
 * Settings hub: five tabs, each holding sections one under the other (lib/settingsLayout.ts says which). Server
 * (server settings), Access (sign-ins and tokens, users, tenants), Security (vault, CLI Tool Permissions, auto-approve,
 * guards), Integrations (chat, notifications, outside agents) and Diagnostics (checks, storage). What Changed is a tab
 * of its own, there only on a server that was upgraded. Admin sections are role-gated (client-side UI only; the backend
 * still enforces authorization). The addresses of the tabs Settings had before 2.0 (`?tab=vault` and so on) open their
 * section in the new tab; the address bar then shows the new address, so back and refresh stay there.
 */
export default function ServerHub() {
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const [params] = useSearchParams();
  const location = useLocation();
  const navigate = useNavigate();
  const [upgraded, setUpgraded] = useState(false);

  useEffect(() => {
    let mounted = true;
    getUpgradeReport().then((page) => { if (mounted) setUpgraded(page.report !== null); }).catch(() => undefined);
    return () => { mounted = false; };
  }, []);

  // A tab of Settings before 2.0 (or the Credentials tab of 1.x) is now a section of another tab.
  const moved = movedSettingsSearch(location.search);
  useEffect(() => {
    if (moved) navigate({ pathname: location.pathname, search: moved, hash: location.hash }, { replace: true });
  }, [moved, location.pathname, location.hash, navigate]);

  const parts: Record<string, Omit<SettingsSection, 'id' | 'title'>> = {
    server: { render: () => panel(<Server />) },
    access: { render: () => panel(<Credentials />) },
    users: { hidden: !admin, render: () => panel(<Users />) },
    tenants: { hidden: !isAdmin, render: () => panel(<Tenants />) },
    vault: { render: () => panel(<Vault />) },
    'cli-permissions': { render: () => panel(<CliPermissions />) },
    'auto-approve': { hidden: !admin, render: () => panel(<StandingApprovals />) },
    guards: { render: () => panel(<Guards />) },
    chat: { render: () => panel(<ChatSettings />) },
    notifications: { render: () => panel(<NotificationSettings />) },
    a2a: { hidden: !admin, render: () => panel(<A2ASettings />) },
    diagnostics: { render: () => panel(<Doctor />) },
    storage: { hidden: !isAdmin, render: () => panel(<Storage />) },
  };
  const group = (id: string) => {
    const def = SETTINGS_GROUPS.find((g) => g.id === id);
    const sections: SettingsSection[] = (def?.parts ?? []).map((part) => ({ ...part, ...parts[part.id] }));
    // Keyed, so each tab starts its own section index and draws its sections from the top.
    return sections.length === 1 ? sections[0].render() : <SettingsSections key={id} sections={sections} />;
  };

  const tabs: TabDef[] = [
    { key: 'server', label: 'Server', tooltip: 'Server settings, version, health, backups, and stopping the Admiral.', render: () => group('server') },
    { key: 'access', label: 'Access', tooltip: 'Sign-ins and tokens, the people who can sign in, and the tenants they belong to.', render: () => group('access') },
    { key: 'security', label: 'Security', tooltip: 'The vault, CLI tool permissions, auto-approve, and the guards that stop runaway work.', render: () => group('security') },
    { key: 'integrations', label: 'Integrations', tooltip: 'Slack and Microsoft Teams, notifications, and agents outside Armada.', render: () => group('integrations') },
    { key: 'diagnostics', label: 'Diagnostics', tooltip: 'Checks that find configuration and connectivity problems, and the storage the server uses.', render: () => group('diagnostics') },
    { key: 'what-changed', label: 'What Changed', tooltip: 'What the last update changed, and what you may want to do about it.', hidden: !upgraded && params.get('tab') !== 'what-changed', render: () => panel(<WhatChanged />) },
  ];

  // Nothing is drawn for the one render before the old address is replaced, so no other tab flashes by.
  if (moved) return null;
  return <Tabs tabs={tabs} defaultTabKey="server" ariaLabel="Settings sections" />;
}
