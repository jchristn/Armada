import { readFileSync } from 'node:fs';
import { MOVED_SETTINGS_TABS, movedSettingsSearch, SETTINGS_GROUPS, settingsHref } from './settingsLayout';

describe('Settings layout', () => {
  it('has five tabs, and every section is in exactly one of them', () => {
    expect(SETTINGS_GROUPS.map((group) => group.id)).toEqual(['server', 'access', 'security', 'integrations', 'diagnostics']);
    const parts = SETTINGS_GROUPS.flatMap((group) => group.parts.map((part) => part.id));
    expect(new Set(parts).size).toBe(parts.length);
    expect(parts.sort()).toEqual(['a2a', 'access', 'auto-approve', 'chat', 'cli-permissions', 'diagnostics', 'guards', 'notifications', 'server', 'storage', 'tenants', 'users', 'vault']);
  });

  it('sends every old tab to a tab and section that exist', () => {
    for (const [old, move] of Object.entries(MOVED_SETTINGS_TABS)) {
      const group = SETTINGS_GROUPS.find((candidate) => candidate.id === move.tab);
      expect(group, old).toBeDefined();
      if (move.part) expect(group!.parts.map((part) => part.id), old).toContain(move.part);
    }
  });

  it('rewrites an old address and keeps its other values; a current one is left alone', () => {
    expect(movedSettingsSearch('?tab=vault&secret=sec_1')).toBe('?tab=security&secret=sec_1&part=vault');
    expect(movedSettingsSearch('?tab=guards&view=limits')).toBe('?tab=security&view=limits&part=guards');
    expect(movedSettingsSearch('?tab=budgets')).toBe('?tab=security&part=guards&view=budgets');
    expect(movedSettingsSearch('?tab=credentials')).toBe('?tab=access');
    expect(movedSettingsSearch('?tab=security&part=vault')).toBeNull();
    expect(movedSettingsSearch('?tab=what-changed')).toBeNull();
    expect(movedSettingsSearch('')).toBeNull();
  });

  it('builds links to a section by its old tab key', () => {
    expect(settingsHref('storage')).toBe('/server?tab=diagnostics&part=storage');
    expect(settingsHref('cli-permissions', { section: 'rules', request: null })).toBe('/server?tab=security&part=cli-permissions&section=rules');
    expect(settingsHref('budgets')).toBe('/server?tab=security&part=guards&view=budgets');
    expect(settingsHref('server')).toBe('/server?tab=server');
  });

  it('draws What Changed full width, its cards one under the other', () => {
    const appCss = readFileSync('./src/App.css', 'utf8');
    const rule = appCss.match(/\.what-changed \{([^}]*)\}/)?.[1] ?? '';
    expect(rule).not.toContain('max-width');
    expect(rule).toContain('flex-direction: column');
    expect(appCss).toMatch(/\.what-changed > \.card \{[^}]*width: 100%/);
  });
});
