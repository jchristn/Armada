import * as assert from 'assert';
import * as fs from 'fs';
import * as path from 'path';
import { afterEach, describe, it } from 'node:test';
import { initialConversation } from '@dashboard/lib/askConversation';
import { EXECUTIVE_RECORD_KEYS } from '@dashboard/lib/executiveRecords';
import { useCatalog } from '../../src/i18n';
import { chatHtml } from '../../src/surfaces/ask/askView';
import { buildChatView } from '../../src/surfaces/ask/askViewModel';
import { chatWords } from '../../src/surfaces/ask/chatWords';
import { renderDetailHtml } from '../../src/surfaces/ops/detailHtml';
import { displayStrings } from './webviewStrings';
import { sharedCatalog } from './sharedCatalog';

// out/test/unit -> the extension root, and the Admiral's shared catalog beside it.
const ROOT = path.resolve(__dirname, '..', '..', '..');
const RESOURCES = path.resolve(ROOT, '..', 'Armada.Core', 'Resources');

/** The chat and the webviews. `true`: the page translates the labels it is given. */
const SOURCES: Array<[file: string, drawn: boolean]> = [
  ['src/surfaces/ask/askView.ts', false], ['src/surfaces/ask/askViewModel.ts', false], ['src/surfaces/ask/chatWords.ts', false],
  ['src/surfaces/ask/conversationsTree.ts', false], ['src/surfaces/ask/conversationNodes.ts', false], ['src/surfaces/ask/conversationMoves.ts', false],
  ['src/surfaces/ask/conversationsStore.ts', false], ['src/surfaces/ask/folderCommands.ts', false], ['src/surfaces/ask/folderDelete.ts', false],
  ['src/surfaces/ask/executivePicker.ts', false], ['src/surfaces/ask/proposalAnswers.ts', false], ['src/surfaces/ask/questionAnswers.ts', false],
  ['src/surfaces/blackbox/entryHtml.ts', true], ['src/surfaces/blackbox/entryView.ts', false],
  ['src/surfaces/ops/detailHtml.ts', false], ['src/surfaces/ops/detailPages.ts', true], ['src/surfaces/ops/detailPanels.ts', false],
  ['src/surfaces/ops/extraCommands.ts', true], ['src/surfaces/ops/formPanel.ts', false], ['src/surfaces/ops/usageCost.ts', true],
  ['src/surfaces/tabs/treeTab.ts', true], ['src/surfaces/resources/resourceViews.ts', false], ['src/surfaces/resources/cliPolicyPicker.ts', false],
  ['src/surfaces/dashboard/dashboardPages.ts', false], ['src/connection/passwordPrompt.ts', false],
  ['src/surfaces/organization/organizationTree.ts', false],
  ['src/surfaces/executive/executivePages.ts', true], ['src/surfaces/executive/recordTree.ts', false], ['src/surfaces/executive/reportsTree.ts', true],
  ['src/surfaces/executive/standingOrdersTree.ts', true],
  ['webview/dashboard/EmbeddedShell.tsx', false], ['webview/dashboard/main.tsx', false],
];

/** Words the pages take from data: a proposal's answer, a CLI request's state, a black box resolution, a severity. */
const FROM_DATA = ['Pending', 'Approved', 'Denied', 'Executed', 'Failed', 'Expired', 'Snoozed', 'Cancelled', 'Open', 'Resolved', 'Low', 'Medium', 'High', 'Critical', 'Unknown', 'Offline', 'Disconnected', 'just now'];

/** Product and file names that read the same in every language. */
const SAME = new Set(['Weathertop URL', 'Markdown', 'JSON', '{{model}} / {{effort}}']);

const catalog = sharedCatalog(RESOURCES);
const keys = [...new Set([...SOURCES.flatMap(([file, drawn]) => displayStrings(path.join(ROOT, file), drawn)), ...EXECUTIVE_RECORD_KEYS, ...FROM_DATA])].filter((key) => /[A-Za-z]/.test(key) && !SAME.has(key));
const placeholders = (text: string): string => [...text.matchAll(/\{\{(\w+)\}\}/g)].map((m) => m[1]).concat(/\{\s*count\s*,\s*plural/.test(text) ? ['count:plural'] : []).sort().join(',');

describe('chat and webview translations', () => {
  afterEach(() => useCatalog(null, 'en'));

  it('has every string of the chat and the webviews in every locale of the shared catalog', () => {
    assert.ok(keys.length > 400, `found ${keys.length} strings`);
    const missing: string[] = [];
    for (const meta of catalog.supportedLocales) {
      const pack = catalog.locales[meta.code];
      if (meta.code !== 'en') for (const key of keys) if (!pack?.phrases?.[key] && !pack?.terms?.[key]) missing.push(`${meta.code}: ${key}`);
    }
    if (process.env.ARMADA_LIST_MISSING) fs.writeFileSync(process.env.ARMADA_LIST_MISSING, JSON.stringify(missing));
    assert.deepStrictEqual(missing, [], `${missing.length} strings have no translation`);
  });

  it('keeps every placeholder and plural, and no em-dash, in each translation', () => {
    const problems: string[] = [];
    for (const key of keys) {
      if (key.includes('\u2014')) problems.push(`en: em-dash in ${key}`);
      for (const [code, pack] of Object.entries(catalog.locales)) {
        const value = pack.phrases?.[key] ?? pack.terms?.[key];
        if (value && (value.includes('\u2014') || placeholders(value) !== placeholders(key))) problems.push(`${code}: ${key}`);
      }
    }
    assert.deepStrictEqual(problems, []);
  });

  it('gives the chat page a word for every place that asks for one, and a script that parses', () => {
    const html = chatHtml('n', false);
    const words = chatWords('Ada');
    const asked = [...html.matchAll(/data-w(?:-\w+)?="(\w+)"/g), ...html.matchAll(/(?<![\w.])(?:w|fill)\('(\w+)'/g)].map((m) => m[1]);
    assert.ok(asked.length > 40, `${asked.length}`);
    assert.deepStrictEqual(asked.filter((word) => !words[word]), []);
    const script = /<script nonce="n">([\s\S]*)<\/script>/.exec(html)?.[1] ?? '';
    assert.doesNotThrow(() => new Function(script));
  });

  it('shows the chat and a detail page in the display language', () => {
    useCatalog(catalog, 'de');
    const html = chatHtml('n', true);
    assert.ok(html.includes('<html lang="de" dir="ltr">'));
    assert.ok(!html.includes('"Approve"') && !html.includes('Ask about your fleet'));
    const view = buildChatView(initialConversation(), true, null, { speaker: 'Ada', userId: null, employeeName: () => null });
    assert.ok(view.working.includes('Ada') && !view.working.includes('is working'), view.working);
    const page = renderDetailHtml({ title: 'M', actions: [], sections: [{ kind: 'progress', done: 1, failed: 0, running: 2, total: 4 }] }, 'n');
    assert.ok(page.includes('<html lang="de" dir="ltr">') && !page.includes('running'), page.slice(-400));
  });
});
