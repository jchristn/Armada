import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** Every screen, card and dialog of AG-7.25: findings, disputes, escalations, consults, messages, guards and budgets. */
const SOURCES = import.meta.glob<string>([
  '/src/components/feedback/*.tsx', '/src/components/guards/*.tsx', '/src/components/lineages/*.tsx', '/src/components/inbox/*.tsx', '/src/components/approvals/SnoozeButton.tsx',
  '/src/components/employees/ContactEmployee.tsx', '/src/components/employees/LeaveMessageDialog.tsx', '/src/components/freezes/*.tsx',
  '/src/pages/Feedback.tsx', '/src/pages/FindingDetail.tsx', '/src/pages/EscalationDetail.tsx', '/src/pages/ConsultDetail.tsx', '/src/pages/MessageThreadDetail.tsx', '/src/pages/Guards.tsx', '/src/pages/LineageDetail.tsx', '/src/pages/Inbox.tsx',
  '/src/pages/MissionsHub.tsx', '/src/pages/ServerHub.tsx', '/src/lib/feedback.ts', '/src/lib/guards.ts', '/src/lib/budgets.ts', '/src/lib/freezes.ts', '/src/lib/hands.ts', '/src/lib/agentTasks.ts', '/src/lib/navModel.ts', '/src/lib/inboxKinds.ts',
  '!/src/**/*.test.tsx', '!/src/**/*.test.ts',
], { eager: true, query: '?raw', import: 'default' });

const S = "'((?:[^'\\\\\n]|\\\\.)*)'";
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  // A choice between two texts inside t().
  new RegExp(`\\bt\\([^()']*\\?\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|help|ariaLabel):\\s*${S}`, 'g'),
  new RegExp(`\\bariaLabel="([^"]+)"()`, 'g'),
  // What a helper returns for t().
  new RegExp(`(?:return|[?:])\\s+${S}`, 'g'),
];
const TABLE = /_TEXT[^=]*=\s*\{([\s\S]*?)\n?\}(?: as const)?;/g;

/** Code that the patterns also find: values of the API and class names. */
const isText = (key: string) => !/^(?:M?-?\d|\s)|usage-bar|text-dim/.test(key) && key.includes(' ') || /^[A-Z][a-z]+$/.test(key);
const CODE = new Set(['Unsettled', 'Enter', 'Revert', 'Uphold', 'Overrule', 'Escalate', 'Subtree', 'Duplicate', 'Open', 'Unknown', 'Refuse', 'Tenant', 'Server', 'Employee', 'Lineage']);

function keys(): string[] {
  const found = new Set<string>();
  const add = (raw: string) => { const key = raw.replace(/\\'/g, "'"); if (isText(key) && !CODE.has(key)) found.add(key); };
  for (const source of Object.values(SOURCES)) {
    for (const pattern of PATTERNS) for (const match of source.matchAll(pattern)) add(match[1]);
    for (const table of source.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  return [...found].sort();
}

const placeholders = (text: string) => [...new Set(text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? [])].sort().join(',');

describe('Feedback and guards i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of every screen, table and card', () => {
    expect(all).toContain('Hop {{used}} of {{limit}}');
    expect(all).toContain('One request has caused {{used}} missions and answers. The limit is {{limit}}.');
    expect(all).toContain('A note. It reads it at its next run, and nobody waits.');
    expect(all).toContain('No budget is set');
    expect(all).toContain('Your decision counts for both, and it is final');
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
