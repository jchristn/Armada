import * as assert from 'assert';
import { spawnSync } from 'child_process';
import * as fs from 'fs';
import * as path from 'path';
import { afterEach, describe, it } from 'node:test';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import { describeStatus } from '../../src/connection/statusBar';
import { loadCatalog, t, useCatalog, useOfflineWords } from '../../src/i18n';
import { rawStrings, sourceFiles } from './surfaceStrings';
import { displayStrings } from './webviewStrings';

// out/test/unit -> the extension root, and the Admiral's shared catalog beside it.
const ROOT = path.resolve(__dirname, '..', '..', '..');
const CATALOG = path.resolve(ROOT, '..', 'Armada.Core', 'Resources', 'i18n', 'armada.json');
const catalog = JSON.parse(fs.readFileSync(CATALOG, 'utf8')) as I18nCatalog;

/** Not for a person, or the same in every language: a file that is all of it, or a file and the start of the string. */
const TECHNICAL: Array<[file: string, start: string]> = [
  ['src/shims/react.ts', ''], // an error for developers
  ['src/transport/eventBus.ts', ''], // connection reasons, written to the log only
  ['src/transport/errors.ts', 'NotConnectedError'],
  ['src/connection/endpoints.ts', 'IMAGENAME'], // a tasklist filter
  ['src/connection/connectionManager.ts', 'https://armada.example.com'], // example addresses
  ['src/connection/connectionManager.ts', 'you@company.com'],
  ['src/surfaces/dashboard/dashboardPages.ts', ''], // the content security policy
  ['src/surfaces/blackbox/blackBoxCommands.ts', 'FIX THIS'], // the brief's name, and text for an agent
  ['src/surfaces/blackbox/blackBoxCommands.ts', 'Draft this Armada fix mission'],
  ['src/surfaces/blackbox/entryHtml.ts', 'Acceptance test: ${change.acceptanceTest}'], // the mission brief, for an agent
  // Copy Diagnostics: an English report for the issue tracker.
  ...['Armada for VS Code $', 'VS Code $', ' to ${state.target', 'Admiral: Armada ${state.serverVersion}, contract', 'not reported', 'Last failure: ', 'Harbor: '].map((start): [string, string] => ['src/surfaces/ops/localCommands.ts', start]),
  ['src/surfaces/ops/localCommands.ts', '"${cli}" mcp install'], // a command and a file name
  ['src/surfaces/ops/localCommands.ts', 'Armada Harbor.app'],
  ['src/surfaces/ops/opsCommands.ts', 'Stop All in VS Code'], // stored as the freeze's reason
  ['src/surfaces/workspace/vesselFileSystem.ts', 'git log'], // an example command
];

/** Product names and templates of values alone, which read the same in every language. */
const SAME = new Set(['Armada', 'Markdown', 'JSON', 'CSV', 'FIX THIS', 'Weathertop URL', '{{model}} / {{effort}}']);

const translated = (key: string): boolean => Object.values(catalog.locales).every((pack) => Boolean(pack.phrases?.[key] ?? pack.terms?.[key] ?? pack.sections?.[key]));

describe('the words of notifications, prompts, quick picks, status bar and package.json', () => {
  afterEach(() => useCatalog(null, 'en'));

  it('has package.json and the offline words localized and up to date (words.mjs --check)', () => {
    const run = spawnSync(process.execPath, [path.join(ROOT, 'words.mjs'), '--check'], { encoding: 'utf8' });
    assert.strictEqual(run.status, 0, run.stderr);
  });

  it('passes every text VS Code shows through t() or tf(), and knows every label a page translates', () => {
    const strings = sourceFiles(ROOT, 'src').flatMap((file) => rawStrings(ROOT, file));
    assert.ok(strings.length > 300, `${strings.length}`);
    const raw = strings
      .filter((s) => s.shown || !translated(s.text))
      .filter((s) => !SAME.has(s.text) && !TECHNICAL.some(([file, start]) => s.file === file && s.text.startsWith(start)))
      .map((s) => `${s.file}:${s.line}: ${s.text.replace(/\n/g, '\\n').slice(0, 160)}`);
    if (process.env.ARMADA_LIST_RAW) fs.writeFileSync(process.env.ARMADA_LIST_RAW, raw.join('\n'));
    assert.deepStrictEqual(raw, [], `${raw.length} strings skip the catalog`);
  });

  it('has every string given to t() and tf() in every locale', () => {
    const missing = [...new Set(sourceFiles(ROOT, 'src').flatMap((file) => displayStrings(path.join(ROOT, file), false)))].filter((key) => /[A-Za-z]/.test(key) && !SAME.has(key) && !translated(key));
    if (process.env.ARMADA_LIST_KEYS) fs.writeFileSync(process.env.ARMADA_LIST_KEYS, JSON.stringify(missing));
    assert.deepStrictEqual(missing, [], `${missing.length} strings have no translation`);
  });

  it('says a failed connection in the display language before any catalog is read', async () => {
    useOfflineWords('de-DE');
    const view = describeStatus({ phase: 'failed', failure: { kind: 'unreachable', summary: t('unreachable'), message: t('No Admiral is connected.') } } as never, 'off' as never);
    assert.ok(!/unreachable|connection actions|No Admiral/.test(`${view.text} ${view.tooltip}`), `${view.text} ${view.tooltip}`);
    assert.strictEqual(await loadCatalog('http://127.0.0.1:1', 'de-DE'), true, 'an Admiral that does not answer keeps the words');
    assert.notStrictEqual(t('No Admiral is connected.'), 'No Admiral is connected.');
    useOfflineWords('en-US');
    assert.strictEqual(t('No Admiral is connected.'), 'No Admiral is connected.');
  });
});
