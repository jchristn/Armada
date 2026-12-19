import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** Every screen and dialog for outside agents, tasks and the vault (AG-4.28). */
const SOURCES = import.meta.glob<string>([
  '/src/components/a2a/*.tsx', '/src/components/a2a/*.ts', '/src/components/vault/*.tsx', '/src/components/activity/AgentTaskList.tsx', '/src/components/credentials/RevealsDialog.tsx',
  '/src/pages/{Peers,PeerDetail,AgentTaskDetail,Vault,A2ASettings,Directory,Activity,ServerHub,OrganizationHub}.tsx', '/src/lib/{exposure,agentTasks,remoteAgents,secrets,peers,navModel,dashboardNavigation}.ts', '/src/pages/admin/Credentials.tsx',
  '!/src/**/*.test.tsx', '!/src/**/*.test.ts',
], { eager: true, query: '?raw', import: 'default' });

const S = "'((?:[^'\\\\\\n]|\\\\.)*)'";
/** A literal passed to t(), a text field of a table, and any other literal that reads as a sentence (it reaches t() through a variable). */
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|text|header|action|detail):\\s*${S}`, 'g'),
  new RegExp(`(?<![\\w])'([A-Z][^'\\\\\\n]* (?:[^'\\\\\\n]|\\\\.)*)'`, 'g'),
];
const TABLE = new RegExp(`_(?:TEXT|LABEL)S?\\b[^=]*=\\s*\\{([^}]*)\\}`, 'g');

function keys(): string[] {
  const found = new Set<string>();
  const add = (raw: string) => { const key = raw.replace(/\\'/g, "'"); if (/[A-Z{]/.test(key[0] ?? '') || key.includes(' ')) found.add(key); };
  for (const source of Object.values(SOURCES)) {
    const code = source.replace(/^\s*(?:\/\/|\*|\/\*).*$/gm, '');
    for (const pattern of PATTERNS) for (const match of code.matchAll(pattern)) add(match[1]);
    for (const table of code.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  return [...found].sort();
}

const placeholders = (text: string) => [...new Set(text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? [])].sort().join(',');

describe('Outside agents, tasks and vault i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of every screen', () => {
    expect(all).toContain('Make its card public');
    expect(all).toContain('Accept the new card');
    expect(all).toContain('Private networks Armada may reach');
    expect(all).toContain('Secrets it can read');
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
