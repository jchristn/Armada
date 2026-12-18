import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** Every screen of the executives, the approval cards, freezes, lineages, agent acts and access (AG-2.39). */
const SOURCES = import.meta.glob<string>([
  '/src/components/approvals/*.tsx', '/src/components/freezes/*.tsx', '/src/components/activity/AgentActs.tsx', '/src/components/activity/LineageList.tsx',
  '/src/components/executives/*.tsx', '/src/pages/Executives.tsx', '/src/pages/LineageDetail.tsx', '/src/pages/Guards.tsx', '/src/pages/WhatChanged.tsx',
  '/src/components/settings/ExecutiveSettings.tsx', '/src/lib/approvals.ts', '/src/lib/freezes.ts', '/src/lib/lineages.ts', '/src/lib/whatChanged.ts',
  '!/src/**/*.test.tsx',
], { eager: true, query: '?raw', import: 'default' });

const S = "'((?:[^'\\\\]|\\\\.)*)'";
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|text|action|name|detail):\\s*${S}`, 'g'),
];
/** The text tables in lib: each value is a catalog key. */
const TABLE = new RegExp(`_TEXT[^=]*=\\s*\\{([^}]*)\\}`, 'g');

function keys(): string[] {
  const found = new Set<string>();
  const add = (raw: string) => { const key = raw.replace(/\\'/g, "'"); if (/[A-Z]/.test(key[0] ?? '') || key.includes(' ')) found.add(key); };
  for (const source of Object.values(SOURCES)) {
    for (const pattern of PATTERNS) for (const match of source.matchAll(pattern)) add(match[1]);
    for (const table of source.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  return [...found].sort();
}

const placeholders = (text: string) => (text.match(/\{\{\w+\}\}/g) ?? []).sort().join(',');

describe('Executives i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of every screen', () => {
    expect(all).toContain('Approve and allow from now on');
    expect(all).toContain('Work is frozen.');
    expect(all).toContain('Agent Acts');
    expect(all).toContain('Limit: too many runs in one day');
    expect(all).toContain('Let {{name}} send out work without asking');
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
