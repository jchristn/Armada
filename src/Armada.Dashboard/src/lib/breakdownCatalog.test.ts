import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** Every screen and dialog for plan review, assignments, artifacts, tool servers, scratch directories and the composer (AG-6.25). */
const SOURCES = import.meta.glob<string>([
  '/src/components/{plans,artifacts,toolServers,dispatch}/*.tsx', '/src/components/missions/{MissionAssignmentCard,MissionAnswerCard}.tsx', '/src/components/workspace/{ScratchList,MissionScratchLink,WorkspaceVesselPicker,WorkspaceTree}.tsx',
  '/src/components/employees/{EmployeeEnvelopes,EnvelopeFormDialog}.tsx', '/src/pages/{ArtifactDetail,PipelineCompose,ScratchWorkspace,ToolServers,ToolServerDetail}.tsx',
  '/src/lib/{artifacts,artifactContent,envelopes,pipelineComposer,planReview,sliceFitWords,toolServers,workspaceKinds}.ts',
  '!/src/**/*.test.tsx', '!/src/**/*.test.ts',
], { eager: true, query: '?raw', import: 'default' });

/** What these screens added to pages that others own. */
const ELSEWHERE = [
  'No repository', 'Works on', 'Describe the work. It needs no vessel, and nothing has to land.', 'The one you just put together', 'Scratch directory', 'Compose', 'Tool Servers',
  'Put a pipeline together for one piece of work, with objections shown as you build it.', 'Programs that give employees more tools than Armada\'s own',
  'Programs that give employees more tools than Armada\'s own, over MCP. You give one to an employee on its page.',
  'Workflow Profiles, Project Profiles, Skills, Pipelines, Prompts, Playbooks, Endpoints, Harbors, Memory, and Tool Servers as tabs',
];

const S = "'((?:[^'\\\\\\n]|\\\\.)*)'";
/** A literal passed to t(), a text field of a table, and any other literal that reads as a sentence (it reaches t() through a variable). */
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|text|header|action|detail):\\s*${S}`, 'g'),
  new RegExp(`(?<![\\w])'([A-Z][^'\\\\\\n]* (?:[^'\\\\\\n]|\\\\.)*)'`, 'g'),
];
const TABLE = new RegExp(`_(?:TEXT|LABEL)S?\\b[^=]*=\\s*\\{([^}]*)\\}`, 'g');

function keys(): string[] {
  const found = new Set<string>(ELSEWHERE);
  const add = (raw: string) => { const key = raw.replace(/\\'/g, "'"); if (/[A-Z{]/.test(key[0] ?? '') || key.includes(' ')) found.add(key); };
  for (const source of Object.values(SOURCES)) {
    const code = source.replace(/^\s*(?:\/\/|\*|\/\*).*$/gm, '');
    for (const pattern of PATTERNS) for (const match of code.matchAll(pattern)) add(match[1]);
    for (const table of code.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  return [...found].sort();
}

const placeholders = (text: string) => [...new Set(text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? [])].sort().join(',');

describe('Plan review, artifacts and tool servers i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of every screen', () => {
    expect(all).toContain('Save and check the fit');
    expect(all).toContain('I understand, give it');
    expect(all).toContain('Files, no repository');
    expect(all).toContain('Nothing speaks against this pipeline.');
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
