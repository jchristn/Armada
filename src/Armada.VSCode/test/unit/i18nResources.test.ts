import * as assert from 'assert';
import * as fs from 'fs';
import * as path from 'path';
import { describe, it } from 'node:test';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import { useCatalog } from '../../src/i18n';
import { renderDetailContent } from '../../src/surfaces/ops/detailHtml';
import { resourceCatalog } from '../../src/surfaces/resources/resourceCatalog';
import { editFields, ResourceRecord, ResourceSpec } from '../../src/surfaces/resources/resourceSpec';
import { createFormTitle, editFormTitle, resourcePage } from '../../src/surfaces/resources/resourceViews';

// out/test/unit -> the extension root, and the Admiral's shared catalog beside it.
const ROOT = path.resolve(__dirname, '..', '..', '..');
const CATALOG = path.resolve(ROOT, '..', 'Armada.Server', 'wwwroot', 'i18n', 'armada.json');

/** Generic labels every native resource page and form uses. */
const GENERIC = ['Open in Browser', 'Edit', 'Delete', 'Create', 'Save', 'Cancel', 'Copy', 'Yes', 'No', 'New {{kind}}', 'Edit {{kind}}: {{name}}'];

/** A runtime login with every field its page shows. */
const LOGIN: ResourceRecord = {
  id: 'rlg_1', name: 'foundation', accountEmail: 'foundation@example.org', accountOrganization: 'Example Foundation', accountPlan: 'team',
  runtime: 'ClaudeCode', mode: 'ConfigDirectory', hostName: 'Admiral host', hostPlatform: 'MacOs', configDirectory: '~/.armada/logins/foundation',
  hasApiKey: true, apiKeyPreview: 'x7Qd', status: 'SignedIn', usage: { fiveHourUsedPercent: 12, weeklyUsedPercent: 62, stale: false }, active: true,
  maxConcurrentMissions: 2, loginExpiresUtc: '2026-11-28T10:40:42Z', lastVerifiedUtc: '2026-11-28T04:15:42Z', lastRenewedUtc: '2026-11-28T02:40:42Z',
  lastRenewalOutcome: 'Renewed', renewalFailureStreak: 1, createdUtc: '2026-11-16T04:40:42Z', notes: 'Demo login.',
};

function loadCatalog(): I18nCatalog {
  return JSON.parse(fs.readFileSync(CATALOG, 'utf8')) as I18nCatalog;
}

function loginSpec(): ResourceSpec {
  return resourceCatalog({} as never).find((s) => s.key === 'runtimeLogin') as ResourceSpec;
}

/** The English labels of the native login page, its create and edit forms, and the generic page and form labels. */
function resourceLabels(): string[] {
  const spec = loginSpec();
  const page = resourcePage(spec, LOGIN, true);
  const labels = new Set<string>(GENERIC);
  labels.add(spec.label);
  for (const action of page.actions) labels.add(action.label);
  for (const section of page.sections) {
    if (section.kind === 'fields') for (const row of section.rows) labels.add(row.label);
    else if ('title' in section && section.title) labels.add(section.title);
  }
  for (const field of spec.createFields ?? []) labels.add(field.label);
  for (const field of editFields(spec, LOGIN)) labels.add(field.label);
  return [...labels].filter((l) => l && !/^\w+_/.test(l));
}

describe('native resource page translations', () => {
  it('has every generic label, field label and form title of the native login page in every locale', () => {
    const catalog = loadCatalog();
    const labels = resourceLabels();
    const missing: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === 'en') continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const label of labels) if (!pack.phrases?.[label] && !pack.terms?.[label]) missing.push(`${meta.code}: ${label}`);
    }
    assert.deepStrictEqual(missing, [], `${missing.length} labels have no translation`);
  });

  it('renders the login page and form titles in German with no generic English left', () => {
    useCatalog(loadCatalog(), 'de');
    try {
      const spec = loginSpec();
      const html = renderDetailContent(resourcePage(spec, LOGIN, true));
      for (const english of ['Open in Browser', 'Account Organization', 'Host Platform', 'Account Plan', 'Last Verified', '>Yes<']) assert.ok(!html.includes(english), `${english} is translated`);
      const create = createFormTitle(spec);
      assert.ok(!create.startsWith('New ') && !create.includes('{{'), create);
      const edit = editFormTitle(spec, LOGIN);
      assert.ok(!edit.startsWith('Edit ') && edit.includes('foundation') && !edit.includes('{{'), edit);
    } finally {
      useCatalog(null, 'en');
    }
    assert.strictEqual(createFormTitle(loginSpec()), 'New Runtime Login');
    assert.strictEqual(editFormTitle(loginSpec(), LOGIN), 'Edit Runtime Login: foundation');
  });
});
