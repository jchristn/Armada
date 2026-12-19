/**
 * Single source of truth for the navigation model, shared by the dashboard and the mobile app. The dashboard's
 * `navConfig` attaches its SVG icons to these entries for `Layout` (the sidebar) and `CommandPalette` (the Cmd-K
 * launcher); the mobile app maps `icon` keys to its own glyphs. The nav-inventory tests assert against it, so the
 * navigation model lives in exactly one place. Pure data: no React, no DOM.
 *
 * Ordering rule: the nav reads Dashboard, then Executives (the primary workflow
 * interface, a standalone top-level item), then the grouped sections. The
 * consolidation phases edit `navSections` in place as each hub is built; this
 * file always reflects the currently shipped nav.
 */

export interface NavModelItem {
  key?: string;
  to: string;
  label: string;
  /** Icon key; each client maps it to its own glyph (the dashboard's navIcons). */
  icon: string;
  hidden?: boolean;
  tooltip?: string;
}

export interface NavModelSection {
  key: string;
  label: string;
  matchers: string[];
  items: NavModelItem[];
}

export const dashboardModelItem: NavModelItem = {
  to: '/',
  label: 'Dashboard',
  tooltip: 'Overview of captains, missions, and voyages',
  icon: 'dashboard',
};

/**
 * Executives, the agents people talk to, is a standalone top-level item, rendered directly under Dashboard
 * and above every grouped section. It is expected to be the primary way people
 * drive Armada, so it is never nested inside a section, a tab, or a menu.
 */
export const askArmadaModelItem: NavModelItem = {
  to: '/executives',
  label: 'Executives',
  tooltip: 'Talk to the agents that answer, plan and send out work for you',
  icon: 'ask',
};

export const navModelSections: NavModelSection[] = [
  {
    key: 'operations',
    label: 'OPERATIONS',
    matchers: [
      '/inbox', '/dispatch', '/fleet-actions', '/planning', '/backlog', '/objectives', '/voyages', '/missions', '/merge-queue',
      '/activity', '/history', '/requests', '/events', '/jobs', '/blackbox', '/lineages', '/agent-tasks', '/artifacts',
      '/findings', '/escalations', '/consults', '/message-threads', '/insights',
    ],
    items: [
      { to: '/inbox', label: 'Needs You', tooltip: 'Reviews, failures, and stalls awaiting your attention', icon: 'needsYou' },
      { to: '/dispatch', label: 'Dispatch', tooltip: 'Send work to vessels, and capture and order backlog on the Backlog tab', icon: 'dispatch' },
      { to: '/fleet-actions', label: 'Fleet Actions', tooltip: 'Run a command or mission across many vessels and watch each run', icon: 'fleetActions' },
      { to: '/missions', label: 'Missions', tooltip: 'Work units, plus Voyages, the full Merge Queue, Feedback, and the Black Box of failures as tabs', icon: 'missions' },
      { to: '/activity', label: 'Activity', tooltip: 'One log across requests, events, history, usage, what employees did on their own, their tasks, and lineages.', icon: 'activity' },
      { to: '/insights', label: 'Insights', tooltip: 'How your organization does, and what it takes from you.', icon: 'insights' },
    ],
  },
  {
    key: 'fleet',
    label: 'BUILD',
    matchers: ['/organization', '/employees', '/employee-templates', '/peers', '/standing-orders', '/wakes', '/triggers', '/personas', '/fleets', '/vessels', '/workspace', '/captains', '/evaluations', '/docks', '/delivery', '/checks', '/environments', '/deployments', '/releases', '/registries', '/incidents', '/runbooks'],
    items: [
      { to: '/organization', label: 'Organization', tooltip: 'Who reports to whom, and the employees that do the work, as tabs', icon: 'organization' },
      { to: '/vessels', label: 'Vessels', tooltip: 'Repositories grouped by fleet, plus the vessel workspace, on one surface', icon: 'vessels' },
      { to: '/captains', label: 'Captains', tooltip: 'AI coding agents that execute missions', icon: 'captains' },
      { to: '/delivery', label: 'Delivery', tooltip: 'Deployments, Environments, Releases, Registries, Incidents, Checks, and Runbooks as tabs', icon: 'delivery' },
    ],
  },
  {
    key: 'configuration',
    label: 'CONFIGURATION',
    matchers: ['/configuration', '/workflow-profiles', '/project-profiles', '/skills', '/pipelines', '/prompt-templates', '/playbooks', '/tool-servers'],
    items: [
      { to: '/configuration', label: 'Configuration', tooltip: 'Workflow Profiles, Project Profiles, Skills, Pipelines, Prompts, Playbooks, and Tool Servers as tabs', icon: 'configuration' },
    ],
  },
  {
    key: 'system',
    label: 'SYSTEM',
    matchers: ['/storage', '/server', '/doctor', '/settings', '/admin', '/api-explorer', '/cli-permissions', '/chat'],
    items: [
      { to: '/api-explorer', label: 'API Explorer', tooltip: 'Browse the live OpenAPI document, execute requests, and inspect responses', icon: 'apiExplorer' },
      { to: '/server', label: 'Settings', tooltip: 'Server settings, Storage, CLI Tool Permissions, Diagnostics, tenants, users, access tokens, the vault, outside agents, chat and guards as tabs', icon: 'server' },
    ],
  },
];

/** Section keys whose collapse-state defaults to open on first paint (daily drivers). */
export const DEFAULT_EXPANDED_SECTIONS: Record<string, boolean> = {
  operations: true,
  fleet: true,
  configuration: true,
  system: true,
};

/**
 * Destinations that used to be their own nav item and now live as a tab inside a hub. They are not sidebar items,
 * but the command palette still lists them under their old names so muscle memory ("Storage", "Black Box") keeps
 * working; each points at the tab's URL.
 */
export const navShortcuts: Array<NavModelItem & { section: string }> = [
  { to: '/missions?tab=blackbox', label: 'Black Box', section: 'OPERATIONS', tooltip: 'Failure records for missions and voyages: where, how and why each failed, and how to recover', icon: 'blackbox' },
  { to: '/server?tab=storage', label: 'Storage', section: 'SYSTEM', tooltip: 'Inspect managed files, database allocation, host capacity and record counts', icon: 'server' },
  { to: '/activity?source=agent-acts', label: 'Agent Acts', section: 'OPERATIONS', tooltip: 'What employees did on their own, with the permission that allowed it', icon: 'activity' },
  { to: '/server?tab=access', label: 'Access', section: 'SYSTEM', tooltip: 'Tokens that people, agents and computers use to call Armada', icon: 'server' },
  { to: '/server?tab=vault', label: 'Vault', section: 'SYSTEM', tooltip: 'Passwords, tokens and keys that Armada keeps encrypted', icon: 'server' },
  { to: '/delivery?tab=registries', label: 'Registries', section: 'BUILD', tooltip: 'Where packages are published, and the key that opens each place', icon: 'delivery' },
  { to: '/server?tab=a2a', label: 'Outside Agents', section: 'SYSTEM', tooltip: 'How agents outside Armada reach your employees, and private networks', icon: 'server' },
  { to: '/server?tab=chat', label: 'Chat', section: 'SYSTEM', tooltip: 'Slack and Microsoft Teams: talk to executives there, follow work, and link your own account.', icon: 'server' },
  { to: '/organization?tab=peers', label: 'Peers', section: 'BUILD', tooltip: 'Agents outside Armada that send tasks here or take work from here', icon: 'organization' },
  { to: '/organization?tab=orders', label: 'Standing Orders', section: 'BUILD', tooltip: 'Duties that employees keep without being asked.', icon: 'organization' },
  { to: '/organization?tab=orders&view=triggers', label: 'Triggers', section: 'BUILD', tooltip: 'What starts work when something happens, so that nobody has to look for it.', icon: 'organization' },
  { to: '/server?tab=notifications', label: 'Notifications', section: 'SYSTEM', tooltip: 'What is pushed to your phone and when, and the addresses that Armada tells what happens.', icon: 'server' },
  { to: '/activity?source=tasks', label: 'Tasks', section: 'OPERATIONS', tooltip: 'What people, employees and outside agents asked your employees for', icon: 'activity' },
  { to: '/missions?tab=feedback', label: 'Feedback', section: 'OPERATIONS', tooltip: 'What reviewers found, what employees argued over, and the questions that went up', icon: 'missions' },
  { to: '/server?tab=guards&view=limits', label: 'Guards', section: 'SYSTEM', tooltip: 'The limits that stop work, the number in force for anybody, and the way to change it', icon: 'server' },
  { to: '/server?tab=guards', label: 'Freezes', section: 'SYSTEM', tooltip: 'What is frozen, who froze it and why, and the way to release it', icon: 'server' },
  { to: '/server?tab=cli-permissions', label: 'CLI Tool Permissions', section: 'SYSTEM', tooltip: 'Approve CLI tool requests from captains and manage allow and deny rules', icon: 'cliPermissions' },
  { to: '/organization?tab=employees', label: 'Employees', section: 'BUILD', tooltip: 'Everyone who can be given work, with duties, manager and status', icon: 'employees' },
  { to: '/configuration?tab=tool-servers', label: 'Tool Servers', section: 'CONFIGURATION', tooltip: 'Programs that give employees more tools than Armada\'s own', icon: 'configuration' },
  { to: '/evaluations', label: 'Evaluations', section: 'BUILD', tooltip: 'Past Quick and Full evaluations of captains and model endpoints, with their results', icon: 'captains' },
];

/**
 * Flatten every reachable destination (Dashboard, Executives, each section item, then the hub-tab shortcuts) into a
 * simple list the command palette can search. Icons are dropped.
 */
export function flattenNavCommands(): Array<{ to: string; label: string; section: string }> {
  const commands: Array<{ to: string; label: string; section: string }> = [
    { to: dashboardModelItem.to, label: dashboardModelItem.label, section: '' },
    { to: askArmadaModelItem.to, label: askArmadaModelItem.label, section: '' },
  ];
  for (const section of navModelSections) {
    for (const item of section.items) {
      if (item.hidden) continue;
      commands.push({ to: item.to, label: item.label, section: section.label });
    }
  }
  for (const shortcut of navShortcuts) {
    commands.push({ to: shortcut.to, label: shortcut.label, section: shortcut.section });
  }
  return commands;
}
