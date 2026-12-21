/**
 * How Settings is laid out since 2.0: a few tabs, each holding sections. Pure data (no React), so the dashboard, the
 * phone app and the VS Code extension read the same layout, and so do the redirects of the addresses of the tabs that
 * Settings had before (docs/DASHBOARD_NAVIGATION.md, "Settings moved").
 */

/** Query parameter of the section inside a Settings tab (the hub owns `?tab=`; CLI Tool Permissions owns `?section=`). */
export const SETTINGS_PART_PARAM = 'part';

/** One section of a Settings tab. */
export interface SettingsPartDef {
  /** Key in `?part=`; the key of the tab that held it before. */
  id: string;
  /** English heading (translated through `t`). */
  title: string;
}

/** One Settings tab and its sections, in order. */
export interface SettingsGroupDef {
  id: string;
  title: string;
  tooltip: string;
  parts: SettingsPartDef[];
}

/** The tabs of Settings and the sections in each, in the order they are shown. */
export const SETTINGS_GROUPS: SettingsGroupDef[] = [
  {
    id: 'server', title: 'Server', tooltip: 'Server settings, version, health, backups, and stopping the Admiral.',
    parts: [{ id: 'server', title: 'Server' }],
  },
  {
    id: 'access', title: 'Access', tooltip: 'Sign-ins and tokens, the people who can sign in, and the tenants they belong to.',
    parts: [{ id: 'access', title: 'Access' }, { id: 'users', title: 'Users' }, { id: 'tenants', title: 'Tenants' }],
  },
  {
    id: 'security', title: 'Security', tooltip: 'The vault, CLI tool permissions, auto-approve, and the guards that stop runaway work.',
    parts: [{ id: 'vault', title: 'Vault' }, { id: 'cli-permissions', title: 'CLI Tool Permissions' }, { id: 'auto-approve', title: 'Auto-approve' }, { id: 'guards', title: 'Guards' }],
  },
  {
    id: 'integrations', title: 'Integrations', tooltip: 'Slack and Microsoft Teams, notifications, and agents outside Armada.',
    parts: [{ id: 'chat', title: 'Chat' }, { id: 'notifications', title: 'Notifications' }, { id: 'a2a', title: 'Outside Agents' }],
  },
  {
    id: 'diagnostics', title: 'Diagnostics', tooltip: 'Checks that find configuration and connectivity problems, and the storage the server uses.',
    parts: [{ id: 'diagnostics', title: 'Diagnostics' }, { id: 'storage', title: 'Storage' }],
  },
];

/** Where a tab of Settings before 2.0 went: its new tab, and the section in it (none when it is the tab's first). */
export interface SettingsMove {
  tab: string;
  part?: string;
  /** Extra query values the old address stood for. */
  extra?: Record<string, string>;
}

/** The tabs Settings had before that are now sections of another tab, by their old `?tab=` key. */
export const MOVED_SETTINGS_TABS: Record<string, SettingsMove> = {
  credentials: { tab: 'access' },
  users: { tab: 'access', part: 'users' },
  tenants: { tab: 'access', part: 'tenants' },
  vault: { tab: 'security', part: 'vault' },
  'cli-permissions': { tab: 'security', part: 'cli-permissions' },
  'auto-approve': { tab: 'security', part: 'auto-approve' },
  guards: { tab: 'security', part: 'guards' },
  budgets: { tab: 'security', part: 'guards', extra: { view: 'budgets' } },
  chat: { tab: 'integrations', part: 'chat' },
  notifications: { tab: 'integrations', part: 'notifications' },
  a2a: { tab: 'integrations', part: 'a2a' },
  storage: { tab: 'diagnostics', part: 'storage' },
};

/**
 * The address of the Settings tab a query string stands for, when its `?tab=` names a tab that moved; null when it
 * does not. Every other query value is kept, so a deep link (a request, a secret, a view) still opens where it pointed.
 */
export function movedSettingsSearch(search: string): string | null {
  const params = new URLSearchParams(search);
  const move = MOVED_SETTINGS_TABS[params.get('tab') ?? ''];
  if (!move) return null;
  params.set('tab', move.tab);
  if (move.part) params.set(SETTINGS_PART_PARAM, move.part);
  for (const [key, value] of Object.entries(move.extra ?? {})) if (!params.has(key)) params.set(key, value);
  return `?${params.toString()}`;
}

/** Link to one section of Settings, by the key of the tab it was before 2.0 or its tab, with extra query values. */
export function settingsHref(part: string, extra: Record<string, string | null | undefined> = {}): string {
  const move = MOVED_SETTINGS_TABS[part];
  const params = new URLSearchParams({ tab: move ? move.tab : part });
  if (move?.part) params.set(SETTINGS_PART_PARAM, move.part);
  for (const [key, value] of Object.entries({ ...(move?.extra ?? {}), ...extra })) if (value) params.set(key, value);
  return `/server?${params.toString()}`;
}
