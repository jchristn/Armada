import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** Every screen of standing orders, wakes, triggers, notes, incoming items, reports and notifications (AG-5.24). */
const SOURCES = import.meta.glob<string>([
  '/src/components/orders/*', '/src/components/triggers/*.tsx', '/src/components/reports/*.tsx', '/src/components/notifications/*.tsx', '/src/components/employees/EmployeeIncoming.tsx',
  '/src/components/employees/EmployeeNotes.tsx', '/src/components/executives/ExecutiveDesk.tsx', '/src/components/activity/AgentActs.tsx', '/src/components/settings/RetentionSettings.tsx',
  '/src/pages/StandingOrderDetail.tsx', '/src/pages/WakeDetail.tsx', '/src/pages/TriggerDetail.tsx', '/src/pages/NotificationSettings.tsx', '/src/pages/Inbox.tsx', '/src/pages/Executives.tsx',
  '/src/pages/OrganizationHub.tsx', '/src/pages/ServerHub.tsx', '/src/pages/EmployeeDetail.tsx', '/src/lib/standingOrders.ts', '/src/lib/triggers.ts', '/src/lib/reports.ts', '/src/lib/deliveryPreferences.ts',
  '/src/lib/employeeNotes.ts', '/src/lib/navModel.ts', '!/src/**/*.test.ts', '!/src/**/*.test.tsx',
], { eager: true, query: '?raw', import: 'default' });

/** States and outcomes that arrive as values, and the action of the menu that is chosen at run time. */
const EXTRA = [
  'Draft', 'Active', 'Paused', 'Frozen', 'Disabled', 'Quiet', 'Acted', 'Attention', 'Escalated', 'Failed', 'Skipped', 'Unreported', 'Claimed', 'Running', 'Ended', 'Pending', 'Delivered', 'Suppressed',
  'Info', 'Warning', 'Critical', 'Turn off', 'Turn on', 'Standing Orders and Triggers',
];

const S = "'((?:[^'\\\\]|\\\\.)*)'";
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\bt\\([^()']*\\?\\s*${S}`, 'g'),
  new RegExp(`\\? t\\(${S}\\) : t\\(${S}\\)`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|name|detail|field):\\s*${S}`, 'g'),
  new RegExp(`\\breturn ${S};`, 'g'),
  new RegExp(`\\? null : ${S};`, 'g'),
  new RegExp(`_TEXT = ${S};`, 'g'),
];
const TABLE = new RegExp(`_TEXT[^=]*=\\s*\\{((?:[^{}]|\\{[^}]*\\})*)\\};`, 'g');

function keys(): string[] {
  const found = new Set<string>(EXTRA);
  const add = (raw: string | undefined) => { const key = (raw ?? '').replace(/\\'/g, "'"); if (/^[A-Z{]/.test(key) || key.includes(' ')) found.add(key); };
  for (const source of Object.values(SOURCES)) {
    for (const pattern of PATTERNS) for (const match of source.matchAll(pattern)) match.slice(1).forEach(add);
    for (const table of source.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  // A time zone id and a value in the sample payload are not text.
  found.delete('UTC');
  found.delete('Sample title');
  return [...found].sort();
}

const placeholders = (text: string) => (text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? []).sort().join(',');

describe('i18n catalog of standing orders, triggers, notes, reports and notifications', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of every screen', () => {
    expect(all).toContain('An order cannot wake an employee more often than every 5 minutes. Every wake runs an agent and uses your allowance. To react at once when something happens, use a trigger.');
    expect(all).toContain('What the employee reads');
    expect(all).toContain('Pinned notes');
    expect(all).toContain('Decisions that wait for you');
    expect(all).toContain('A captain stopped answering while it held work');
    expect(all).toContain('What it watches or does');
  });

  it('has a translation for every string in every non-English locale, with the same placeholders', () => {
    const problems: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === catalog.defaultLocale) continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const key of all) {
        const value = pack.phrases?.[key] ?? pack.terms?.[key] ?? pack.sections?.[key];
        if (!value) problems.push(`${meta.code}: missing ${key}`);
        else if (placeholders(value) !== placeholders(key)) problems.push(`${meta.code}: placeholders of ${key}`);
      }
    }
    expect(problems).toEqual([]);
  });
});
