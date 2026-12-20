import { lazy, Suspense, useEffect, useState, type ReactNode } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getUpgradeReport } from 'armada-ai-client';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useAuth } from '../context/AuthContext';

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
  return <Suspense fallback={<p className="text-dim" style={{ padding: '1rem' }}>Loading...</p>}>{node}</Suspense>;
}

/**
 * Settings hub. System-level administration belongs together: server settings,
 * Storage, CLI Tool Permissions, one-screen Diagnostics (formerly Doctor), and
 * the tenant and user admin surfaces, Access (sign-ins and tokens), Vault (secrets), Outside Agents (A2A), Chat (Slack and Teams), Guards (freezes, limits, what they stopped, budgets) and Auto-approve (standing approvals of commands on hosts) as tabs. The admin tabs are
 * role-gated (client-side UI only; the backend still enforces authorization).
 * What Changed is there only on a server that was upgraded.
 * /storage and /cli-permissions redirect to their tabs.
 */
export default function ServerHub() {
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const [params, setParams] = useSearchParams();
  const [upgraded, setUpgraded] = useState(false);

  useEffect(() => {
    let mounted = true;
    getUpgradeReport().then((page) => { if (mounted) setUpgraded(page.report !== null); }).catch(() => undefined);
    return () => { mounted = false; };
  }, []);

  // The Credentials tab of 1.x became Access; a bookmark to it keeps working.
  const oldAccess = params.get('tab') === 'credentials';
  useEffect(() => {
    if (!oldAccess) return;
    const next = new URLSearchParams(params);
    next.set('tab', 'access');
    setParams(next, { replace: true });
  }, [oldAccess, params, setParams]);

  const tabs: TabDef[] = [
    { key: 'server', label: 'Server', tooltip: 'Server settings, version, health, backups, and stopping the Admiral.', render: () => panel(<Server />) },
    { key: 'storage', label: 'Storage', tooltip: 'Inspect storage utilization, database sizes and record counts.', hidden: !isAdmin, render: () => panel(<Storage />) },
    { key: 'cli-permissions', label: 'CLI Tool Permissions', tooltip: 'Approve or deny CLI tool requests from captains, and manage the allow and deny rules that answer them.', render: () => panel(<CliPermissions />) },
    { key: 'diagnostics', label: 'Diagnostics', tooltip: 'Checks that find configuration and connectivity problems, with how to fix each one.', render: () => panel(<Doctor />) },
    { key: 'tenants', label: 'Tenants', tooltip: 'Organizations on this server. Each tenant\'s data is kept separate from the others.', hidden: !isAdmin, render: () => panel(<Tenants />) },
    { key: 'users', label: 'Users', tooltip: 'People who can sign in, their tenant, and whether they are an admin.', hidden: !admin, render: () => panel(<Users />) },
    { key: 'access', label: 'Access', tooltip: 'Sign-ins and the tokens that people, agents and computers use to call the REST API and MCP server.', render: () => panel(<Credentials />) },
    { key: 'vault', label: 'Vault', tooltip: 'Passwords, tokens and keys that Armada keeps encrypted, and who can read them.', render: () => panel(<Vault />) },
    { key: 'a2a', label: 'Outside Agents', tooltip: 'How agents outside Armada reach your employees, the keys that sign their cards, and private networks.', hidden: !admin, render: () => panel(<A2ASettings />) },
    { key: 'chat', label: 'Chat', tooltip: 'Slack and Microsoft Teams: talk to executives there, follow work, and link your own account.', render: () => panel(<ChatSettings />) },
    { key: 'guards', label: 'Guards', tooltip: 'What is frozen, the limits that stop work, what they stopped, and budgets.', render: () => panel(<Guards />) },
    { key: 'auto-approve', label: 'Auto-approve', tooltip: 'Whether the employees\' requests to run or store commands on your hosts are approved at once. Off unless an admin turns it on.', hidden: !admin, render: () => panel(<StandingApprovals />) },
    { key: 'notifications', label: 'Notifications', tooltip: 'What is pushed to your phone and when, and the addresses that Armada tells what happens.', render: () => panel(<NotificationSettings />) },
    { key: 'what-changed', label: 'What Changed', tooltip: 'What the last update changed, and what you may want to do about it.', hidden: !upgraded && params.get('tab') !== 'what-changed', render: () => panel(<WhatChanged />) },
  ];

  return <Tabs tabs={tabs} defaultTabKey="server" ariaLabel="Settings sections" />;
}
