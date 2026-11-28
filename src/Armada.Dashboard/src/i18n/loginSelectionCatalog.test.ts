import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Server/wwwroot/i18n/armada.json?raw';
import type { I18nCatalog } from './runtime';
import { LOGIN_SELECTION_KEYS } from '../lib/usageSelection';
import { LOGIN_BLOCKER_KEYS } from '../lib/assignmentAdvice';

/**
 * The 1.6.0 selection explanation, blocker, usage-by-login, Home attention, login notification and voyage assignment
 * strings have a translation in every locale with placeholders intact and no em-dashes.
 */
const sources = {
  ...import.meta.glob('../components/missions/{SelectionExplanation,CaptainSelectionCard,AssignmentBlockerCard,SelectionRecoveryDialog,VoyageAssignmentsCard}.tsx', { query: '?raw', import: 'default', eager: true }),
  ...import.meta.glob('../components/usage/{AccountLimitsTable,CaptainUsageCard,CaptainUsageCell}.tsx', { query: '?raw', import: 'default', eager: true }),
  ...import.meta.glob('../lib/{dashboardStatus,notificationEvents}.ts', { query: '?raw', import: 'default', eager: true }),
} as Record<string, string>;

const CALL = /\bt\(\s*'((?:[^'\\]|\\.)*)'/g;

function keys(): string[] {
  const found = new Set<string>([...LOGIN_SELECTION_KEYS, ...LOGIN_BLOCKER_KEYS]);
  for (const text of Object.values(sources)) {
    for (const m of text.matchAll(CALL)) {
      const key = m[1].replace(/\\'/g, "'");
      if (key.trim() && !key.startsWith('usageSelection.')) found.add(key);
    }
  }
  return [...found].sort();
}

const placeholders = (text: string) => (text.match(/\{\{[\w.]+\}\}/g) ?? []).sort().join(',');

describe('login selection and attention i18n catalog', () => {
  it('translates every string in every locale', () => {
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    const all = keys();
    expect(all).toContain('Runtime logins signed out or expired: {{count}}.');
    expect(all).toContain('Another login has more allowance left.');
    const problems: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === catalog.defaultLocale) continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const key of all) {
        const value = pack.phrases?.[key] ?? pack.terms?.[key];
        if (!value) problems.push(`${meta.code}: missing ${key}`);
        else if (placeholders(value) !== placeholders(key)) problems.push(`${meta.code}: placeholder ${key}`);
        else if (value.includes('\u2014')) problems.push(`${meta.code}: em-dash ${key}`);
      }
    }
    expect(problems).toEqual([]);
  });
});
