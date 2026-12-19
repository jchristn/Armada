import { describe, it, expect } from 'vitest';
import { dashboardItem, askArmadaItem, navSections, flattenNavCommands, DEFAULT_EXPANDED_SECTIONS } from './navConfig';

/**
 * Locks the consolidated navigation model so regressions cannot silently
 * re-add or re-nest the pages the consolidation folded away.
 */
describe('navConfig', () => {
  const commands = flattenNavCommands();
  const allTargets = commands.map((c) => c.to);

  it('leads with Dashboard then a standalone Executives', () => {
    expect(dashboardItem.to).toBe('/');
    expect(askArmadaItem.to).toBe('/executives');
    expect(commands[0].to).toBe('/');
    expect(commands[1].to).toBe('/executives');
    // Executives must be standalone (section === ''), not nested in a group.
    expect(commands[1].section).toBe('');
  });

  it('exposes exactly the consolidated destinations', () => {
    const present = [
      '/', '/executives', '/inbox', '/dispatch', '/missions',
      '/delivery', '/fleet-actions', '/organization', '/vessels', '/captains', '/configuration', '/activity', '/insights',
      '/api-explorer', '/server',
    ];
    const sidebarTargets = [dashboardItem, askArmadaItem, ...navSections.flatMap((s) => s.items)].map((i) => i.to);
    expect(sidebarTargets).toEqual(expect.arrayContaining(present));
    // Planning, Jobs, Storage, CLI Tool Permissions and Black Box are hub tabs since v1.2.0.
    // 15 sidebar destinations: Insights joined OPERATIONS in 2.0.0; Organization joined BUILD in 2.0.0; Battery packs moved into the Captains hub as a tab (/captains?tab=battery).
    expect(sidebarTargets).toHaveLength(15);
    expect(sidebarTargets).not.toContain('/battery');
  });

  it('lays out the v1.2.0 sections: Activity under Missions, Delivery in BUILD, no ACTIVITY or DELIVERY section', () => {
    expect(navSections.map((s) => s.label)).toEqual(['OPERATIONS', 'BUILD', 'CONFIGURATION', 'SYSTEM']);
    const byKey = Object.fromEntries(navSections.map((s) => [s.key, s.items.map((i) => i.to)]));
    expect(byKey.operations).toEqual(['/inbox', '/dispatch', '/fleet-actions', '/missions', '/activity', '/insights']);
    expect(byKey.fleet).toEqual(['/organization', '/vessels', '/captains', '/delivery']);
    expect(byKey.system).toEqual(['/api-explorer', '/server']);
    const operations = navSections.find((s) => s.key === 'operations')!;
    // Old Activity and Delivery child routes still highlight the section that now hosts them.
    for (const route of ['/activity', '/jobs', '/events', '/requests', '/history', '/planning', '/blackbox']) {
      expect(operations.matchers).toContain(route);
    }
    expect(navSections.find((s) => s.key === 'fleet')!.matchers).toEqual(expect.arrayContaining(['/delivery', '/deployments', '/checks']));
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
    expect(commands.slice(-20)).toEqual([
      { to: '/missions?tab=blackbox', label: 'Black Box', section: 'OPERATIONS' },
      { to: '/server?tab=storage', label: 'Storage', section: 'SYSTEM' },
      { to: '/activity?source=agent-acts', label: 'Agent Acts', section: 'OPERATIONS' },
      { to: '/server?tab=access', label: 'Access', section: 'SYSTEM' },
      { to: '/server?tab=vault', label: 'Vault', section: 'SYSTEM' },
      { to: '/delivery?tab=registries', label: 'Registries', section: 'BUILD' },
      { to: '/server?tab=a2a', label: 'Outside Agents', section: 'SYSTEM' },
      { to: '/server?tab=chat', label: 'Chat', section: 'SYSTEM' },
      { to: '/organization?tab=peers', label: 'Peers', section: 'BUILD' },
      { to: '/organization?tab=orders', label: 'Standing Orders', section: 'BUILD' },
      { to: '/organization?tab=orders&view=triggers', label: 'Triggers', section: 'BUILD' },
      { to: '/server?tab=notifications', label: 'Notifications', section: 'SYSTEM' },
      { to: '/activity?source=tasks', label: 'Tasks', section: 'OPERATIONS' },
      { to: '/missions?tab=feedback', label: 'Feedback', section: 'OPERATIONS' },
      { to: '/server?tab=guards&view=limits', label: 'Guards', section: 'SYSTEM' },
      { to: '/server?tab=guards', label: 'Freezes', section: 'SYSTEM' },
      { to: '/server?tab=cli-permissions', label: 'CLI Tool Permissions', section: 'SYSTEM' },
      { to: '/organization?tab=employees', label: 'Employees', section: 'BUILD' },
      { to: '/configuration?tab=tool-servers', label: 'Tool Servers', section: 'CONFIGURATION' },
      { to: '/evaluations', label: 'Evaluations', section: 'BUILD' },
    ]);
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

  it('places Fleet Actions in the OPERATIONS section right after Dispatch, with a matcher for run detail routes', () => {
    const operations = navSections.find((s) => s.key === 'operations');
    expect(operations).toBeDefined();
    const targets = operations!.items.map((i) => i.to);
    expect(targets.indexOf('/fleet-actions')).toBe(targets.indexOf('/dispatch') + 1);
    expect(operations!.matchers).toContain('/fleet-actions');
    const item = operations!.items.find((i) => i.to === '/fleet-actions');
    expect(item!.icon).toBeTruthy();
    // Run detail pages (/fleet-actions/runs/:id) must highlight the same section.
    expect(operations!.matchers.some((m) => '/fleet-actions/runs/far_123'.startsWith(m))).toBe(true);
    // And no other section claims it.
    const others = navSections.filter((s) => s.key !== 'operations');
    expect(others.some((s) => s.items.some((i) => i.to === '/fleet-actions') || s.matchers.includes('/fleet-actions'))).toBe(false);
  });

  it('keeps section keys aligned with the collapse-default map', () => {
    const keys = navSections.map((s) => s.key);
    expect(new Set(keys).size).toBe(keys.length);
  });
});
