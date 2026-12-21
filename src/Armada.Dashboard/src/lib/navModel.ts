/**
 * Single source of truth for the navigation model, shared by the dashboard and the mobile app. The dashboard's
 * `navConfig` attaches its SVG icons to these entries for `Layout` (the sidebar) and `CommandPalette` (the Cmd-K
 * launcher); the mobile app maps `icon` keys to its own glyphs. The nav-inventory tests assert against it, so the
 * navigation model lives in exactly one place. Pure data: no React, no DOM.
 *
 * Ordering rule: the nav reads Dashboard, then the two places a person deals with the agents directly, Executives
 * (the people's conversations with them) and Needs You (what they wait on a person for), as standalone top-level
 * items, then the grouped sections: AGENTS (who works: the organization and the captains it runs on), WORK (what is
 * done and where: dispatch, missions, fleet actions, delivery, the vessels), INSIGHTS (how it went and what happened)
 * and SETUP (configuration, settings and the API). Every page of the dashboard is reached from exactly one of these,
 * directly or as a tab of its hub; the hub tabs are listed in `navShortcuts` for the command palette.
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

/**
 * Needs You, the one queue of everything that waits for a person (proposals, escalations, reviews, failures), is the
 * other standalone top-level item, directly under Executives. It carries the attention badge.
 */
export const needsYouModelItem: NavModelItem = {
  to: '/inbox',
  label: 'Needs You',
  tooltip: 'Reviews, failures, and stalls awaiting your attention',
  icon: 'needsYou',
};

export const navModelSections: NavModelSection[] = [
  {
    key: 'agents',
    label: 'AGENTS',
    matchers: [
      '/organization', '/employees', '/employee-templates', '/peers', '/standing-orders', '/wakes', '/triggers', '/personas', '/reports',
      '/captains', '/evaluations', '/docks', '/logins', '/model-profiles', '/battery',
    ],
    items: [
      { to: '/organization', label: 'Organization', tooltip: 'Who reports to whom, and the employees that do the work, as tabs', icon: 'organization' },
      { to: '/captains', label: 'Captains', tooltip: 'AI coding agents that execute missions', icon: 'captains' },
    ],
  },
  {
    key: 'work',
    label: 'WORK',
    matchers: [
      '/dispatch', '/planning', '/backlog', '/objectives', '/fleet-actions', '/missions', '/voyages', '/merge-queue', '/blackbox', '/artifacts',
      '/findings', '/escalations', '/consults', '/message-threads', '/delivery', '/checks', '/environments', '/deployments', '/releases',
      '/registries', '/incidents', '/runbooks', '/vessels', '/fleets', '/workspace',
    ],
    items: [
      { to: '/dispatch', label: 'Dispatch', tooltip: 'Send work to vessels, and capture and order backlog on the Backlog tab', icon: 'dispatch' },
      { to: '/missions', label: 'Missions', tooltip: 'Work units, plus Voyages, the full Merge Queue, Feedback, and the Black Box of failures as tabs', icon: 'missions' },
      { to: '/fleet-actions', label: 'Fleet Actions', tooltip: 'Run a command or mission across many vessels and watch each run', icon: 'fleetActions' },
      { to: '/delivery', label: 'Delivery', tooltip: 'Deployments, Environments, Releases, Registries, Incidents, Checks, and Runbooks as tabs', icon: 'delivery' },
      { to: '/vessels', label: 'Vessels', tooltip: 'Repositories grouped by fleet, plus the vessel workspace, on one surface', icon: 'vessels' },
    ],
  },
  {
    key: 'insights',
    label: 'INSIGHTS',
    matchers: ['/insights', '/activity', '/history', '/requests', '/events', '/jobs', '/lineages', '/agent-tasks'],
    items: [
      { to: '/insights', label: 'Insights', tooltip: 'How your organization does, and what it takes from you.', icon: 'insights' },
      { to: '/activity', label: 'Activity', tooltip: 'One log across requests, events, history, usage, what employees did on their own, their tasks, and lineages.', icon: 'activity' },
    ],
  },
  {
    key: 'setup',
    label: 'SETUP',
    matchers: [
      '/configuration', '/workflow-profiles', '/project-profiles', '/skills', '/pipelines', '/prompt-templates', '/playbooks', '/tool-servers',
      '/storage', '/server', '/doctor', '/settings', '/admin', '/api-explorer', '/cli-permissions', '/chat',
    ],
    items: [
      { to: '/configuration', label: 'Configuration', tooltip: 'Workflow Profiles, Project Profiles, Skills, Pipelines, Prompts, Playbooks, Endpoints, Harbors, Memory, and Tool Servers as tabs', icon: 'configuration' },
      { to: '/server', label: 'Settings', tooltip: 'Server, Access (tokens, Users, Tenants), Security (Vault, CLI Tool Permissions, Auto-approve, Guards), Integrations (Chat, Notifications, Outside Agents) and Diagnostics (checks, Storage) as tabs', icon: 'server' },
      { to: '/api-explorer', label: 'API Explorer', tooltip: 'Browse the live OpenAPI document, execute requests, and inspect responses', icon: 'apiExplorer' },
    ],
  },
];

/** Section keys whose collapse-state defaults to open on first paint (daily drivers). */
export const DEFAULT_EXPANDED_SECTIONS: Record<string, boolean> = {
  agents: true,
  work: true,
  insights: true,
  setup: true,
};

/**
 * Destinations that used to be their own nav item and now live as a tab inside a hub. They are not sidebar items,
 * but the command palette still lists them under their old names so muscle memory ("Storage", "Black Box") keeps
 * working; each points at the tab's URL.
 */
export const navShortcuts: Array<NavModelItem & { section: string }> = [
  { to: '/missions?tab=blackbox', label: 'Black Box', section: 'WORK', tooltip: 'Failure records for missions and voyages: where, how and why each failed, and how to recover', icon: 'blackbox' },
  { to: '/server?tab=diagnostics&part=storage', label: 'Storage', section: 'SETUP', tooltip: 'Inspect managed files, database allocation, host capacity and record counts', icon: 'server' },
  { to: '/activity?source=agent-acts', label: 'Agent Acts', section: 'INSIGHTS', tooltip: 'What employees did on their own, with the permission that allowed it', icon: 'activity' },
  { to: '/server?tab=access', label: 'Access', section: 'SETUP', tooltip: 'Tokens that people, agents and computers use to call Armada', icon: 'server' },
  { to: '/server?tab=security&part=vault', label: 'Vault', section: 'SETUP', tooltip: 'Passwords, tokens and keys that Armada keeps encrypted', icon: 'server' },
  { to: '/delivery?tab=registries', label: 'Registries', section: 'WORK', tooltip: 'Where packages are published, and the key that opens each place', icon: 'delivery' },
  { to: '/server?tab=integrations&part=a2a', label: 'Outside Agents', section: 'SETUP', tooltip: 'How agents outside Armada reach your employees, and private networks', icon: 'server' },
  { to: '/server?tab=integrations&part=chat', label: 'Chat', section: 'SETUP', tooltip: 'Slack and Microsoft Teams: talk to executives there, follow work, and link your own account.', icon: 'server' },
  { to: '/organization?tab=peers', label: 'Peers', section: 'AGENTS', tooltip: 'Agents outside Armada that send tasks here or take work from here', icon: 'organization' },
  { to: '/organization?tab=orders', label: 'Standing Orders', section: 'AGENTS', tooltip: 'Duties that employees keep without being asked.', icon: 'organization' },
  { to: '/organization?tab=orders&view=triggers', label: 'Triggers', section: 'AGENTS', tooltip: 'What starts work when something happens, so that nobody has to look for it.', icon: 'organization' },
  { to: '/server?tab=integrations&part=notifications', label: 'Notifications', section: 'SETUP', tooltip: 'What is pushed to your phone and when, and the addresses that Armada tells what happens.', icon: 'server' },
  { to: '/activity?source=tasks', label: 'Tasks', section: 'INSIGHTS', tooltip: 'What people, employees and outside agents asked your employees for', icon: 'activity' },
  { to: '/missions?tab=feedback', label: 'Feedback', section: 'WORK', tooltip: 'What reviewers found, what employees argued over, and the questions that went up', icon: 'missions' },
  { to: '/server?tab=security&part=guards&view=limits', label: 'Guards', section: 'SETUP', tooltip: 'The limits that stop work, the number in force for anybody, and the way to change it', icon: 'server' },
  { to: '/server?tab=security&part=guards', label: 'Freezes', section: 'SETUP', tooltip: 'What is frozen, who froze it and why, and the way to release it', icon: 'server' },
  { to: '/server?tab=security&part=cli-permissions', label: 'CLI Tool Permissions', section: 'SETUP', tooltip: 'Approve CLI tool requests from captains and manage allow and deny rules', icon: 'cliPermissions' },
  { to: '/organization?tab=employees', label: 'Employees', section: 'AGENTS', tooltip: 'Everyone who can be given work, with duties, manager and status', icon: 'employees' },
  { to: '/configuration?tab=tool-servers', label: 'Tool Servers', section: 'SETUP', tooltip: 'Programs that give employees more tools than Armada\'s own', icon: 'configuration' },
  { to: '/activity?source=lineages', label: 'Lineages', section: 'INSIGHTS', tooltip: 'Each piece of work with everything it caused, from the first request to the last mission.', icon: 'activity' },
  { to: '/server?tab=security&part=auto-approve', label: 'Auto-approve', section: 'SETUP', tooltip: 'Whether the employees\' requests to run or store commands on your hosts are approved at once. Off unless an admin turns it on.', icon: 'server' },
  { to: '/configuration?tab=pipelines', label: 'Pipelines', section: 'SETUP', tooltip: 'Ordered stages of employees a mission passes through, such as implement then review.', icon: 'configuration' },
  { to: '/vessels?tab=fleets', label: 'Fleets', section: 'WORK', tooltip: 'Create, rename and delete fleets, the groups vessels belong to.', icon: 'vessels' },
  { to: '/evaluations', label: 'Evaluations', section: 'AGENTS', tooltip: 'Past Quick and Full evaluations of captains and model endpoints, with their results', icon: 'captains' },
];

/**
 * Flatten every reachable destination (Dashboard, Executives, Needs You, each section item, then the hub-tab shortcuts) into a
 * simple list the command palette can search. Icons are dropped.
 */
export function flattenNavCommands(): Array<{ to: string; label: string; section: string }> {
  const commands: Array<{ to: string; label: string; section: string }> = [
    { to: dashboardModelItem.to, label: dashboardModelItem.label, section: '' },
    { to: askArmadaModelItem.to, label: askArmadaModelItem.label, section: '' },
    { to: needsYouModelItem.to, label: needsYouModelItem.label, section: '' },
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
