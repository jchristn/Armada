import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** Every screen and dialog of the organization (AG-3.24): Org Chart, Directory, Templates, the employee's groups, requests. */
const SOURCES = import.meta.glob<string>([
  '/src/components/organization/*.tsx', '/src/components/organization/*.ts', '/src/pages/OrgChart.tsx', '/src/pages/OrganizationHub.tsx', '/src/pages/Directory.tsx',
  '/src/pages/EmployeeTemplates.tsx', '/src/pages/EmployeeTemplateDetail.tsx', '/src/pages/EmployeeDetail.tsx', '/src/components/employees/*.tsx',
  '/src/components/employees/revisionText.ts', '/src/components/shared/TextDiff.tsx', '/src/components/executives/EmployeeAuthorityTab.tsx', '/src/components/approvals/OrganizationRequestDetails.tsx',
  '/src/components/vessels/VesselConversations.tsx', '/src/lib/organization.ts', '/src/lib/orgChartLayout.ts', '/src/lib/trackRecord.ts', '/src/components/reliability/*.tsx', '/src/components/settings/VerificationSettings.tsx', '/src/lib/agentCard.ts', '/src/lib/employeeTemplates.ts',
  '!/src/**/*.test.tsx', '!/src/**/*.test.ts',
], { eager: true, query: '?raw', import: 'default' });

/** Text passed to a component that translates it itself, or returned by a function for t(). */
const EXTRA = ['Remove template', 'From an approval card', 'Never used', 'Name', 'Title', 'Manager', 'Duties', 'Template', 'Prompt Template Name', 'Description', 'Permissions asked for', 'Reason', 'Instructions'];

const S = "'((?:[^'\\\\]|\\\\.)*)'";
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|text|action|name|detail):\\s*${S}`, 'g'),
];
const TABLE = new RegExp(`_TEXT[^=]*=\\s*\\{([^}]*)\\}`, 'g');

function keys(): string[] {
  const found = new Set<string>(EXTRA);
  const add = (raw: string) => { const key = raw.replace(/\\'/g, "'"); if (/[A-Z{]/.test(key[0] ?? '') || key.includes(' ')) found.add(key); };
  for (const source of Object.values(SOURCES)) {
    for (const pattern of PATTERNS) for (const match of source.matchAll(pattern)) add(match[1]);
    for (const table of source.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  return [...found].sort();
}

const placeholders = (text: string) => (text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? []).sort().join(',');

describe('Organization i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of every screen', () => {
    expect(all).toContain('Move to...');
    expect(all).toContain('Add from library');
    expect(all).toContain('The card as JSON');
    expect(all).toContain('What it could pass down');
    expect(all).toContain('Hired by {{hirer}} on {{date}}, directed by {{person}}');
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
