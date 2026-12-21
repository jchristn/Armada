import { describe, it, expect } from 'vitest';
import { dashboardItem, askArmadaItem, needsYouItem, navSections, flattenNavCommands, DEFAULT_EXPANDED_SECTIONS } from './navConfig';

/**
 * Locks the consolidated navigation model so regressions cannot silently
 * re-add or re-nest the pages the consolidation folded away.
 */
describe('navConfig', () => {
  const commands = flattenNavCommands();
  const allTargets = commands.map((c) => c.to);

  it('leads with Dashboard, then a standalone Executives and Needs You', () => {
    expect(dashboardItem.to).toBe('/');
    expect(askArmadaItem.to).toBe('/executives');
    expect(needsYouItem.to).toBe('/inbox');
    expect(commands.slice(0, 3).map((c) => c.to)).toEqual(['/', '/executives', '/inbox']);
    // Executives and Needs You are standalone (section === ''), not nested in a group.
    expect(commands[1].section).toBe('');
    expect(commands[2].section).toBe('');
    expect(navSections.some((s) => s.items.some((i) => i.to === '/inbox' || i.to === '/executives'))).toBe(false);
  });

  it('exposes exactly the consolidated destinations', () => {
    const present = [
      '/', '/executives', '/inbox', '/dispatch', '/missions',
      '/delivery', '/fleet-actions', '/organization', '/vessels', '/captains', '/configuration', '/activity', '/insights',
      '/api-explorer', '/server',
    ];
    const sidebarTargets = [dashboardItem, askArmadaItem, needsYouItem, ...navSections.flatMap((s) => s.items)].map((i) => i.to);
    expect(sidebarTargets).toEqual(expect.arrayContaining(present));
    // Planning, Jobs, Storage, CLI Tool Permissions and Black Box are hub tabs since v1.2.0.
    // 15 sidebar destinations, each once; Battery packs are a Captains hub tab (/captains?tab=battery).
    expect(sidebarTargets).toHaveLength(15);
    expect(new Set(sidebarTargets).size).toBe(sidebarTargets.length);
    expect(sidebarTargets).not.toContain('/battery');
  });

  it('lays out the 2.0 sections: the agents first, then work, insights and setup', () => {
    expect(navSections.map((s) => s.label)).toEqual(['AGENTS', 'WORK', 'INSIGHTS', 'SETUP']);
    const byKey = Object.fromEntries(navSections.map((s) => [s.key, s.items.map((i) => i.to)]));
    expect(byKey.agents).toEqual(['/organization', '/captains']);
    expect(byKey.work).toEqual(['/dispatch', '/missions', '/fleet-actions', '/delivery', '/vessels']);
    expect(byKey.insights).toEqual(['/insights', '/activity']);
    expect(byKey.setup).toEqual(['/configuration', '/server', '/api-explorer']);
    // Detail routes highlight the section of the hub that hosts them.
    const matcherOf = (key: string) => navSections.find((s) => s.key === key)!.matchers;
    for (const route of ['/activity', '/jobs', '/events', '/requests', '/history', '/lineages']) expect(matcherOf('insights')).toContain(route);
    for (const route of ['/planning', '/blackbox', '/voyages', '/delivery', '/deployments', '/checks', '/fleets', '/workspace']) expect(matcherOf('work')).toContain(route);
    for (const route of ['/employees', '/standing-orders', '/triggers', '/peers', '/docks']) expect(matcherOf('agents')).toContain(route);
    for (const route of ['/pipelines', '/tool-servers', '/admin', '/chat']) expect(matcherOf('setup')).toContain(route);
    // No route is claimed by two sections.
    const all = navSections.flatMap((s) => s.matchers);
    expect(new Set(all).size).toBe(all.length);
    expect(Object.keys(DEFAULT_EXPANDED_SECTIONS).sort()).toEqual(navSections.map((s) => s.key).sort());
  });

  it('mentions the new tabs in the Activity, Dispatch, Missions, and Settings tooltips', () => {
    const items = navSections.flatMap((s) => s.items);
    expect(items.find((i) => i.to === '/activity')!.tooltip).toContain('events');
    expect(items.find((i) => i.to === '/dispatch')!.tooltip).toContain('Backlog tab');
    expect(items.find((i) => i.to === '/missions')!.tooltip).toContain('Black Box');
    const settings = items.find((i) => i.to === '/server')!.tooltip!;
    expect(settings).toContain('Storage');
    expect(settings).toContain('CLI Tool Permissions');
  });

  it('keeps the folded pages searchable in the command palette, pointing at their new tabs', () => {
    expect(commands.slice(-24)).toEqual([
      { to: '/missions?tab=blackbox', label: 'Black Box', section: 'WORK' },
      { to: '/server?tab=diagnostics&part=storage', label: 'Storage', section: 'SETUP' },
      { to: '/activity?source=agent-acts', label: 'Agent Acts', section: 'INSIGHTS' },
      { to: '/server?tab=access', label: 'Access', section: 'SETUP' },
      { to: '/server?tab=security&part=vault', label: 'Vault', section: 'SETUP' },
      { to: '/delivery?tab=registries', label: 'Registries', section: 'WORK' },
      { to: '/server?tab=integrations&part=a2a', label: 'Outside Agents', section: 'SETUP' },
      { to: '/server?tab=integrations&part=chat', label: 'Chat', section: 'SETUP' },
      { to: '/organization?tab=peers', label: 'Peers', section: 'AGENTS' },
      { to: '/organization?tab=orders', label: 'Standing Orders', section: 'AGENTS' },
      { to: '/organization?tab=orders&view=triggers', label: 'Triggers', section: 'AGENTS' },
      { to: '/server?tab=integrations&part=notifications', label: 'Notifications', section: 'SETUP' },
      { to: '/activity?source=tasks', label: 'Tasks', section: 'INSIGHTS' },
      { to: '/missions?tab=feedback', label: 'Feedback', section: 'WORK' },
      { to: '/server?tab=security&part=guards&view=limits', label: 'Guards', section: 'SETUP' },
      { to: '/server?tab=security&part=guards', label: 'Freezes', section: 'SETUP' },
      { to: '/server?tab=security&part=cli-permissions', label: 'CLI Tool Permissions', section: 'SETUP' },
      { to: '/organization?tab=employees', label: 'Employees', section: 'AGENTS' },
      { to: '/configuration?tab=tool-servers', label: 'Tool Servers', section: 'SETUP' },
      { to: '/activity?source=lineages', label: 'Lineages', section: 'INSIGHTS' },
      { to: '/server?tab=security&part=auto-approve', label: 'Auto-approve', section: 'SETUP' },
      { to: '/configuration?tab=pipelines', label: 'Pipelines', section: 'SETUP' },
      { to: '/vessels?tab=fleets', label: 'Fleets', section: 'WORK' },
      { to: '/evaluations', label: 'Evaluations', section: 'AGENTS' },
    ]);
    // Each shortcut names the section of the sidebar item that opens its hub.
    const sectionOf = (to: string) => navSections.find((s) => s.items.some((i) => i.to === to.split('?')[0]))?.label;
    for (const c of commands.slice(-24)) if (c.to !== '/evaluations') expect(c.section).toBe(sectionOf(c.to));
    for (const old of ['/planning', '/jobs', '/storage', '/cli-permissions', '/blackbox']) {
      expect(allTargets).not.toContain(old);
    }
  });

  it('no longer surfaces the folded-away pages as nav items', () => {
    const removed = [
      '/notifications', '/docks', '/doctor', '/fleets', '/workspace',
      '/history', '/requests', '/events',
      '/workflow-profiles', '/project-profiles', '/skills', '/employees',
      '/pipelines', '/prompt-templates', '/playbooks',
      '/voyages', '/merge-queue', '/backlog',
      '/checks', '/environments', '/deployments', '/releases', '/incidents', '/runbooks',
      '/admin/tenants', '/admin/users', '/admin/credentials',
    ];
    for (const target of removed) {
      expect(allTargets).not.toContain(target);
    }
  });

  it('places Fleet Actions in the WORK section right after Missions, with a matcher for run detail routes', () => {
    const operations = navSections.find((s) => s.key === 'work');
    expect(operations).toBeDefined();
    const targets = operations!.items.map((i) => i.to);
    expect(targets.indexOf('/fleet-actions')).toBe(targets.indexOf('/missions') + 1);
    expect(operations!.matchers).toContain('/fleet-actions');
    const item = operations!.items.find((i) => i.to === '/fleet-actions');
    expect(item!.icon).toBeTruthy();
    // Run detail pages (/fleet-actions/runs/:id) must highlight the same section.
    expect(operations!.matchers.some((m) => '/fleet-actions/runs/far_123'.startsWith(m))).toBe(true);
    // And no other section claims it.
    const others = navSections.filter((s) => s.key !== 'work');
    expect(others.some((s) => s.items.some((i) => i.to === '/fleet-actions') || s.matchers.includes('/fleet-actions'))).toBe(false);
  });

  it('keeps section keys aligned with the collapse-default map', () => {
    const keys = navSections.map((s) => s.key);
    expect(new Set(keys).size).toBe(keys.length);
  });
});
