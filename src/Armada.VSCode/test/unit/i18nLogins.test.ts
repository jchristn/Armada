import * as assert from 'assert';
import * as fs from 'fs';
import * as path from 'path';
import { describe, it } from 'node:test';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import { tf, useCatalog } from '../../src/i18n';
import { describePreview, RUNTIME_LOGIN_TEXT, usageText } from '../../src/surfaces/ops/captainTargets';
import '../../src/surfaces/ops/loginCommands';
import '../../src/surfaces/ops/opsTrees';
import '../../src/surfaces/ops/detailPages';
import '../../src/surfaces/resources/resourceCatalog';

// out/test/unit -> the extension root, and the Admiral's shared catalog beside it.
const ROOT = path.resolve(__dirname, '..', '..', '..');
const CATALOG = path.resolve(ROOT, '..', 'Armada.Server', 'wwwroot', 'i18n', 'armada.json');
/** Files whose literal t('...') arguments are runtime login strings. */
const SOURCES = ['src/surfaces/ops/captainTargets.ts', 'src/surfaces/ops/loginCommands.ts'];

function loadCatalog(): I18nCatalog {
  return JSON.parse(fs.readFileSync(CATALOG, 'utf8')) as I18nCatalog;
}

function runtimeLoginKeys(): string[] {
  const keys = new Set<string>(RUNTIME_LOGIN_TEXT);
  for (const file of SOURCES) {
    const source = fs.readFileSync(path.join(ROOT, file), 'utf8');
    for (const m of source.matchAll(/\bt\(\s*'((?:[^'\\]|\\.)*)'/g)) keys.add(m[1].replace(/\\'/g, "'"));
  }
  return [...keys].filter((k) => k && !k.startsWith('usageSelection.'));
}

function placeholders(text: string): string[] {
  return [...text.matchAll(/\{\{(\w+)\}\}/g)].map((m) => m[1]).concat(/\{\s*count\s*,\s*plural/.test(text) ? ['count:plural'] : []).sort();
}

describe('runtime login translations', () => {
  it('has every VS Code runtime login string in every locale of the shared catalog', () => {
    const catalog = loadCatalog();
    const keys = runtimeLoginKeys();
    assert.ok(keys.length > 80, `found ${keys.length} runtime login strings`);
    const missing: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === 'en') continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const key of keys) if (!pack.phrases?.[key] && !pack.terms?.[key]) missing.push(`${meta.code}: ${key}`);
    }
    assert.deepStrictEqual(missing, [], `${missing.length} runtime login strings have no translation`);
  });

  it('keeps every placeholder and plural, and no em-dash, in each translation', () => {
    const catalog = loadCatalog();
    const problems: string[] = [];
    for (const key of runtimeLoginKeys()) {
      if (/\u2014/.test(key)) problems.push(`en: em-dash in ${key}`);
      for (const [code, pack] of Object.entries(catalog.locales)) {
        const value = pack.phrases?.[key] ?? pack.terms?.[key];
        if (!value) continue;
        if (/\u2014/.test(value)) problems.push(`${code}: em-dash in ${key}`);
        if (placeholders(value).join(',') !== placeholders(key).join(',')) problems.push(`${code}: placeholders differ for ${key}`);
      }
    }
    assert.deepStrictEqual(problems, []);
  });

  it('renders translated templates with names left as given and plurals per locale', () => {
    useCatalog(loadCatalog(), 'de');
    try {
      const preview = { actualCaptainId: 'cpt_1', hypotheticalCaptainId: null, runnerUpCaptainId: null, reasonCode: 'Selected', selectedLoginId: 'rlg_1', selectedAvailablePercent: 69, candidateCount: 3, eligibleCount: 1 } as never;
      const text = describePreview(preview, () => 'claude-personal', () => 'personal@example.com');
      assert.ok(text.includes('claude-personal') && text.includes('personal@example.com'), text);
      assert.ok(!text.includes('Will run on') && !text.includes('{{'), text);
      assert.ok(!usageText({ remainingPercent: 38, fiveHourUsedPercent: 12, weeklyUsedPercent: 62 }).includes('weekly limit left'));
    } finally {
      useCatalog(null, 'en');
    }
    assert.strictEqual(tf('{{name}} is draining: no new missions start on it, and {count, plural, one {# running mission finishes} other {# running missions finish}} first. Reactivate it to use it again.', { name: 'Work', count: 1 }),
      'Work is draining: no new missions start on it, and 1 running mission finishes first. Reactivate it to use it again.');
  });
});
