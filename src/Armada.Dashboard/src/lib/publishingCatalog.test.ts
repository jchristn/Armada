import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** Every screen and dialog for the vault, grants, registries, releases, outward posts and dependencies (AG-8.30), and the pages they were added to. */
const SOURCES = import.meta.glob<string>([
  '/src/components/{vault,registries,releases}/*.tsx', '/src/components/approvals/{ReleaseApprovalCard,SnoozeButton}.tsx', '/src/components/activity/{AgentActs,OutwardPosts}.tsx',
  '/src/components/executives/{EmployeeAuthorityTab,GrantAuthorityDialog}.tsx', '/src/components/toolServers/ToolServerFormDialog.tsx', '/src/components/vessels/{FleetDependencies,ReadyToPublish,ReleaseSettingsCard}.tsx',
  '/src/pages/{Vault,Registries,RegistryDetail,Releases}.tsx', '/src/lib/{secrets,secretGrants,registries,releases,publishing,approvals,executives,inboxKinds,deliveryPreferences,toolServers}.ts',
  '!/src/**/*.test.tsx', '!/src/**/*.test.ts',
], { eager: true, query: '?raw', import: 'default' });

/** What these screens added to pages that others own. */
const ELSEWHERE = [
  'Registries', 'Dependencies', 'Where packages are published, and the key that opens each place', 'Where packages are published, the key that opens each place, and when it expires.',
  'Deployments, Environments, Releases, Registries, Incidents, Checks, and Runbooks as tabs',
];

const S = "'((?:[^'\\\\\\n]|\\\\.)*)'";
/** A literal passed to t(), a text field of a table, and any other literal that reads as a sentence (it reaches t() through a variable). */
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|text|name|header|action|detail):\\s*${S}`, 'g'),
  new RegExp(`(?<![\\w])'((?:[A-Z]|\\{\\{)[^'\\\\\\n]* (?:[^'\\\\\\n]|\\\\.)*)'`, 'g'),
];
const TABLE = new RegExp(`_(?:TEXT|LABEL)S?\\b[^=]*=\\s*\\{([^}]*)\\}`, 'g');

function keys(): string[] {
  const found = new Set<string>(ELSEWHERE);
  const always = (raw: string) => found.add(raw.replace(/\\'/g, "'"));
  const add = (raw: string) => { const key = raw.replace(/\\'/g, "'"); if (/[A-Z{]/.test(key[0] ?? '') || key.includes(' ')) found.add(key); };
  for (const source of Object.values(SOURCES)) {
    const code = source.replace(/^\s*(?:\/\/|\*|\/\*).*$/gm, '');
    for (const pattern of PATTERNS) for (const match of code.matchAll(pattern)) (pattern === PATTERNS[0] ? always : add)(match[1]);
    for (const table of code.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  return [...found].sort();
}

const placeholders = (text: string) => [...new Set(text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? [])].sort().join(',');

describe('Publishing i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of every screen', () => {
    expect(all).toContain('Approve {{version}} and publish');
    expect(all).toContain('What cannot be undone');
    expect(all).toContain('Armada uses it for the run');
    expect(all).toContain('Posts outside');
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
