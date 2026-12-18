import * as assert from 'assert';
import * as fs from 'fs';
import * as path from 'path';
import { describe, it } from 'node:test';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import type { TokenUsageSummaryResult, UsageCost, UsagePricingStatus } from 'armada-ai-client/types/models';
import { useCatalog } from '../../src/i18n';
import { renderDetailContent } from '../../src/surfaces/ops/detailHtml';
import { costText, costTotalField, pricingStatusRecord, testConnectionMessage, usageCostSections, weathertopFormFields, weathertopFromForm } from '../../src/surfaces/ops/usageCost';
import { resourceCatalog } from '../../src/surfaces/resources/resourceCatalog';
import { extendCatalog } from '../../src/surfaces/resources/resourceCatalogExtras';

const ROOT = path.resolve(__dirname, '..', '..', '..');
const CATALOG = path.resolve(ROOT, '..', 'Armada.Core', 'Resources', 'i18n', 'armada.json');

function cost(amount: number | null, partial = false, extra: Partial<UsageCost> = {}): UsageCost {
  return {
    amount, reportedAmount: null, currency: 'USD', basis: amount === null ? null : 'Estimated', recordCount: 4, pricedRecordCount: partial ? 3 : 4,
    unpricedRecordCount: partial ? 1 : 0, reportedRecordCount: 0, pricedTokens: 900, unpricedTokens: partial ? 100 : 0, coverage: partial ? 0.9 : 1, partial, unpricedModels: null, ...extra,
  } as UsageCost;
}

function summary(overrides: Partial<TokenUsageSummaryResult> = {}): TokenUsageSummaryResult {
  return {
    fromUtc: null, toUtc: null, bucketMinutes: 60, recordCount: 4, estimatedCount: 0, inputTokens: 600, outputTokens: 300, cachedTokens: 100, totalTokens: 1000, buckets: [],
    byModel: [{ model: 'claude-sonnet-4-5', inputTokens: 500, outputTokens: 250, cachedTokens: 0, totalTokens: 750, recordCount: 3, cost: cost(1.5) } as never],
    otherModels: { model: '(other)', inputTokens: 100, outputTokens: 50, cachedTokens: 0, totalTokens: 250, recordCount: 1, cost: cost(null, true) } as never,
    cost: cost(1.5, true, { unpricedModels: ['local-llama'] }),
    costByProvider: [
      { provider: 'anthropic', inputTokens: 500, outputTokens: 250, cachedTokens: 0, totalTokens: 750, estimatedCost: 1.5, cost: cost(1.5) },
      { provider: 'unknown', inputTokens: 100, outputTokens: 50, cachedTokens: 0, totalTokens: 250, estimatedCost: null, cost: cost(null, true) },
    ] as never,
    pricing: { source: 'Weathertop', sourceUrl: 'https://weathertop.info', state: 'Ready', retrievedUtc: '2026-11-28T10:00:00Z', asOf: null } as never,
    ...overrides,
  };
}

function status(overrides: Partial<UsagePricingStatus> = {}): UsagePricingStatus {
  return {
    enabled: true, baseUrl: 'https://weathertop.info', state: 'Ready', refreshIntervalMinutes: 60, lastAttemptUtc: '2026-11-28T10:00:00Z', lastSuccessUtc: '2026-11-28T10:00:00Z',
    lastError: null, asOf: null, providerCount: 3, modelCount: 42, historyModelCount: 0, ...overrides,
  } as UsagePricingStatus;
}

describe('usage cost (Weathertop)', () => {
  it('shows the window total, cost by provider and by model, the partial note and the attribution', () => {
    const data = summary();
    assert.deepStrictEqual(costTotalField(data), { label: 'API-equivalent cost', value: '$1.50 (Partial)' });
    const html = renderDetailContent({ title: 'Activity Charts', actions: [], sections: usageCostSections(data, () => 'today') });
    for (const text of ['API-equivalent cost', 'Prices from Weathertop (https://weathertop.info) refreshed today', 'Cost by provider', 'Cost by model', 'anthropic', 'Unknown provider', 'Other models', 'claude-sonnet-4-5', 'Not priced', '90% of tokens could be priced', 'Not priced: local-llama']) {
      assert.ok(html.includes(text), `missing ${text}`);
    }
  });

  it('shows nothing priced while off, only the administrator hint', () => {
    const off = summary({ cost: null, costByProvider: null, pricing: null });
    assert.strictEqual(costTotalField(off), undefined);
    const sections = usageCostSections(off);
    assert.strictEqual(sections.length, 1);
    assert.ok(sections[0].kind === 'text' && sections[0].text.includes('turn on Weathertop pricing in Server settings'));
    assert.deepStrictEqual(usageCostSections(undefined), []);
  });

  it('waits for the first refresh and flags stale rates', () => {
    const waiting = usageCostSections(summary({ pricing: { source: 'Weathertop', sourceUrl: 'https://weathertop.info', state: 'Pending', retrievedUtc: null, asOf: null } as never }));
    assert.strictEqual(waiting.length, 1);
    assert.ok(waiting[0].kind === 'text' && waiting[0].text.includes('Waiting for Weathertop rates'));
    const stale = usageCostSections(summary({ pricing: { source: 'Weathertop', sourceUrl: 'https://weathertop.info', state: 'Stale', retrievedUtc: '2026-11-28T10:00:00Z', asOf: null } as never }), () => 'today');
    assert.ok(stale[0].kind === 'text' && stale[0].text.includes('(Stale)'));
  });

  it('formats cost cells without ever showing unpriced usage as zero', () => {
    assert.strictEqual(costText(null), 'Not priced');
    assert.strictEqual(costText(cost(null)), 'Not priced');
    assert.strictEqual(costText(cost(0.0042)), '$0.0042');
  });

  it('builds and validates the Weathertop settings form', () => {
    const fields = weathertopFormFields({ enabled: true, baseUrl: 'http://weathertop:8000', refreshIntervalMinutes: 30, requestTimeoutSeconds: 10 });
    assert.deepStrictEqual(fields.map((f) => [f.key, f.value]), [['enabled', 'true'], ['baseUrl', 'http://weathertop:8000'], ['refreshIntervalMinutes', '30'], ['requestTimeoutSeconds', '10']]);
    assert.strictEqual(weathertopFormFields(undefined)[1].value, 'https://weathertop.info');
    assert.deepStrictEqual(weathertopFromForm({ enabled: 'true', baseUrl: ' ', refreshIntervalMinutes: '60', requestTimeoutSeconds: '15' }).settings, { enabled: true, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: 60, requestTimeoutSeconds: 15 });
    assert.ok(weathertopFromForm({ enabled: 'true', baseUrl: 'ftp://x.example.com', refreshIntervalMinutes: '60', requestTimeoutSeconds: '15' }).error);
    assert.ok(weathertopFromForm({ enabled: 'true', baseUrl: '', refreshIntervalMinutes: '4', requestTimeoutSeconds: '15' }).error);
    assert.ok(weathertopFromForm({ enabled: 'false', baseUrl: '', refreshIntervalMinutes: '60', requestTimeoutSeconds: '121' }).error);
  });

  it('reports the pricing status and the Test connection outcome', () => {
    assert.deepStrictEqual(pricingStatusRecord(status(), () => 'today'), { Status: 'Rates loaded.', 'Weathertop URL': 'https://weathertop.info', 'Last refresh': 'today', 'Priced models': '42' });
    assert.deepStrictEqual(pricingStatusRecord(status({ enabled: false, state: 'Disabled', lastSuccessUtc: null, modelCount: 0 })), { Status: 'Off. No requests are made to Weathertop.', 'Weathertop URL': 'https://weathertop.info' });
    assert.deepStrictEqual(testConnectionMessage(status()), { ok: true, message: 'Connected to Weathertop: 42 priced models.' });
    assert.deepStrictEqual(testConnectionMessage(status({ state: 'Error', lastError: 'timeout' })), { ok: false, message: 'Weathertop could not be reached: timeout' });
  });

  it('offers the Weathertop settings actions on Server Settings, admin-only where they write', () => {
    const specs = resourceCatalog({} as never);
    extendCatalog(specs);
    const settings = specs.find((s) => s.key === 'settings');
    const actions = (settings?.actions ?? []).filter((a) => /Weathertop|Test connection/.test(a.label));
    assert.deepStrictEqual(actions.map((a) => [a.label, !!a.adminOnly]), [['Usage Cost (Weathertop)', true], ['Weathertop status', false], ['Test connection', true]]);
  });

  it('has every Weathertop string in every locale of the shared catalog', () => {
    const catalog = JSON.parse(fs.readFileSync(CATALOG, 'utf8')) as I18nCatalog;
    const strings = ['API-equivalent cost', 'Prices from', 'refreshed {{time}}', 'Stale', 'Partial', 'Not priced', 'Cost by provider', 'Cost by model', 'Unknown provider', 'Other models',
      'Cost is not shown. An administrator can turn on Weathertop pricing in Server settings to show the API-equivalent cost of this usage.',
      'Waiting for Weathertop rates. Cost appears after the first refresh.', 'Partial: {{percent}}% of tokens could be priced. The total leaves out the rest rather than guessing.', 'Not priced: {{models}}',
      'Usage Cost (Weathertop)', 'Weathertop status', 'Test connection', 'Show usage cost', 'Weathertop URL', 'Refresh interval (minutes)', 'Request timeout (seconds)', 'Save Weathertop Settings',
      'Weathertop settings saved and applied.', 'Connected to Weathertop: {{count}} priced models.', 'Weathertop could not be reached: {{message}}', 'Rates loaded.', 'Last refresh', 'Priced models', 'Last error',
      'Must be an absolute http or https URL without a query.'];
    const missing: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === 'en') continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const s of strings) if (!pack.phrases?.[s] && !pack.terms?.[s]) missing.push(`${meta.code}: ${s}`);
    }
    assert.deepStrictEqual(missing, []);
  });

  it('renders the cost card in German', () => {
    useCatalog(JSON.parse(fs.readFileSync(CATALOG, 'utf8')) as I18nCatalog, 'de');
    try {
      const html = renderDetailContent({ title: 'x', actions: [], sections: usageCostSections(summary(), () => 'heute') });
      for (const english of ['Cost by provider', 'Cost by model', 'Unknown provider', 'Other models']) assert.ok(!html.includes(english), `${english} is translated`);
      assert.ok(html.includes('Weathertop'));
    } finally {
      useCatalog(null, 'en');
    }
  });
});
