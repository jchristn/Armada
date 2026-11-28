import { render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import catalogSource from '../../../../Armada.Server/wwwroot/i18n/armada.json?raw';
import panelSource from './UsageCostPanel.tsx?raw';
import settingsSource from '../settings/WeathertopSettings.tsx?raw';
import drilldownSource from './UsageMissionDrilldown.tsx?raw';
import UsageCostPanel from './UsageCostPanel';
import UsageMissionDrilldown from './UsageMissionDrilldown';
import { getUsageMissions } from '../../api/client';
import { API_EQUIVALENT_LABEL, API_EQUIVALENT_TOOLTIP, formatUsd, isValidWeathertopUrl } from '../../lib/usageCost';
import type { I18nCatalog } from '../../i18n/runtime';
import type { TokenUsageSummaryResult, UsageCost, UsageMissionResult, UsageMissionRow } from '../../types/models';

vi.mock('../../api/client', () => ({ getUsageMissions: vi.fn() }));
vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  const value = {
    locale: 'en',
    t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
    formatDateTime: (v: string | null | undefined) => v ?? '',
    formatRelativeTime: (v: string | null | undefined) => (v ? 'recently' : ''),
  };
  return { useLocale: () => value };
});

function cost(overrides: Partial<UsageCost> = {}): UsageCost {
  return {
    amount: 1.5, reportedAmount: null, currency: 'USD', basis: 'Estimated', recordCount: 2, pricedRecordCount: 2, unpricedRecordCount: 0,
    reportedRecordCount: 0, pricedTokens: 3000, unpricedTokens: 0, coverage: 1, partial: false, unpricedModels: null, ...overrides,
  };
}

function summary(overrides: Partial<TokenUsageSummaryResult> = {}): TokenUsageSummaryResult {
  return {
    fromUtc: null, toUtc: null, bucketMinutes: 15, recordCount: 2, estimatedCount: 0, inputTokens: 2000, outputTokens: 1000, cachedTokens: 0, totalTokens: 3000,
    buckets: [], byModel: [{ model: 'claude-sonnet-4-5', inputTokens: 2000, outputTokens: 1000, cachedTokens: 0, totalTokens: 3000, estimatedCost: 1.5, cost: cost() }],
    ...overrides,
  };
}

function renderPanel(data: TokenUsageSummaryResult) {
  return render(<MemoryRouter><UsageCostPanel data={data} modelRows={data.byModel} otherKey="(other)" /></MemoryRouter>);
}

describe('UsageCostPanel', () => {
  it('points admins to the setting when pricing is off', () => {
    renderPanel(summary({ byModel: [{ model: 'opus', inputTokens: 1, outputTokens: 1, cachedTokens: 0, totalTokens: 2 }] }));
    const note = screen.getByTestId('usage-cost-off');
    expect(note).toHaveTextContent('An administrator can turn on Weathertop pricing in Server settings');
    expect(within(note).getByRole('link', { name: 'Server settings' })).toHaveAttribute('href', '/server');
    expect(screen.queryByText('Cost by model')).not.toBeInTheDocument();
  });

  it('shows cost by provider and model with the Weathertop attribution', () => {
    renderPanel(summary({
      cost: cost(),
      estimatedCost: 1.5,
      costByProvider: [{ provider: 'anthropic', inputTokens: 2000, outputTokens: 1000, cachedTokens: 0, totalTokens: 3000, estimatedCost: 1.5, cost: cost() }],
      pricing: { source: 'Weathertop', sourceUrl: 'http://weathertop.example.com', state: 'Ready', retrievedUtc: '2026-11-28T10:00:00Z', asOf: '2026-11-28' },
    }));
    expect(screen.getByRole('heading', { name: API_EQUIVALENT_LABEL })).toHaveAttribute('title', API_EQUIVALENT_TOOLTIP);
    const providers = screen.getByRole('table', { name: 'Cost by provider' });
    expect(within(providers).getByText('anthropic')).toBeInTheDocument();
    expect(within(providers).getByText(formatUsd(1.5)!)).toBeInTheDocument();
    const models = screen.getByRole('table', { name: 'Cost by model' });
    expect(within(models).getByText('claude-sonnet-4-5')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Weathertop' })).toHaveAttribute('href', 'http://weathertop.example.com');
    expect(screen.getByText(/refreshed 2026-11-28T10:00:00Z/)).toBeInTheDocument();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('says partial and lists unpriced models instead of counting them as zero', () => {
    renderPanel(summary({
      byModel: [
        { model: 'claude-sonnet-4-5', inputTokens: 2000, outputTokens: 1000, cachedTokens: 0, totalTokens: 3000, estimatedCost: 1.5, cost: cost() },
        { model: 'mystery-model', inputTokens: 1000, outputTokens: 0, cachedTokens: 0, totalTokens: 1000, estimatedCost: null, cost: cost({ amount: null, basis: null, pricedRecordCount: 0, unpricedRecordCount: 1, pricedTokens: 0, unpricedTokens: 1000, coverage: 0, partial: true }) },
      ],
      cost: cost({ unpricedRecordCount: 1, unpricedTokens: 1000, coverage: 0.75, partial: true, unpricedModels: ['mystery-model'] }),
      costByProvider: [],
      pricing: { source: 'Weathertop', sourceUrl: 'https://weathertop.info', state: 'Ready', retrievedUtc: '2026-11-28T10:00:00Z', asOf: null },
    }));
    expect(screen.getByRole('status')).toHaveTextContent('Partial: 75% of tokens could be priced.');
    expect(screen.getByRole('status')).toHaveTextContent('Not priced: mystery-model');
    const models = screen.getByRole('table', { name: 'Cost by model' });
    expect(within(models).getByText('Not priced')).toBeInTheDocument();
    expect(within(models).queryByText('$0.00')).not.toBeInTheDocument();
  });

  it('waits for the first refresh before showing amounts', () => {
    renderPanel(summary({ cost: cost({ amount: null }), pricing: { source: 'Weathertop', sourceUrl: 'https://weathertop.info', state: 'Pending', retrievedUtc: null, asOf: null } }));
    expect(screen.getByText('Waiting for Weathertop rates. Cost appears after the first refresh.')).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });
});

describe('usage cost helpers', () => {
  it('formats small amounts with enough digits and null as unknown', () => {
    expect(formatUsd(null)).toBeNull();
    expect(formatUsd(0.0042)).toContain('0.0042');
    expect(formatUsd(12.5)).toContain('12.50');
  });

  it('accepts absolute http and https URLs only', () => {
    expect(isValidWeathertopUrl('https://weathertop.info')).toBe(true);
    expect(isValidWeathertopUrl('http://weathertop:8000')).toBe(true);
    expect(isValidWeathertopUrl('ftp://weathertop.info')).toBe(false);
    expect(isValidWeathertopUrl('weathertop.info')).toBe(false);
    expect(isValidWeathertopUrl('https://weathertop.info/?x=1')).toBe(false);
  });
});

function missionRow(overrides: Partial<UsageMissionRow> = {}): UsageMissionRow {
  return {
    missionId: 'msn_cost', title: 'Priced mission', status: 'Complete', vesselId: 'vsl_1', vesselName: 'armada', captainId: 'cpt_1', captainName: 'Ada',
    accountKey: null, hostId: null, missionUrl: '/missions/msn_cost', completedUtc: '2026-10-01T13:59:00.000Z',
    inputTokens: 1200, outputTokens: 300, cachedTokens: 100, totalTokens: 1500, reportedCost: null, costCurrency: null, estimated: false, costCoverage: 0, ...overrides,
  };
}

describe('UsageMissionDrilldown with pricing', () => {
  beforeEach(() => vi.mocked(getUsageMissions).mockReset());

  it('shows the displayed cost with its basis and the page total', async () => {
    const page: UsageMissionResult = {
      success: true, pageNumber: 1, pageSize: 25, totalPages: 1, totalRecords: 2, totalMs: 1,
      coverage: { unattributedRecords: 0, excludedUnattributedRecords: 0, nonMissionRecords: 0, missionRecords: 2, knownCostRecords: 1, seriesTruncated: false, warning: null },
      pricing: { source: 'Weathertop', sourceUrl: 'https://weathertop.info', state: 'Ready', retrievedUtc: '2026-11-28T10:00:00Z', asOf: null },
      objects: [
        missionRow({ estimatedCost: 0.25, cost: cost({ amount: 0.25, recordCount: 1, pricedRecordCount: 1 }) }),
        missionRow({ missionId: 'msn_rep', title: 'Reported mission', reportedCost: 0.5, costCurrency: 'USD', costCoverage: 1, estimatedCost: 0.4, cost: cost({ amount: 0.5, basis: 'Reported', reportedAmount: 0.5 }) }),
      ],
    };
    vi.mocked(getUsageMissions).mockResolvedValue(page);
    render(<MemoryRouter><UsageMissionDrilldown selection={{ from: '2026-10-01T13:00:00.000Z', to: '2026-10-01T14:00:00.000Z', provider: 'anthropic' }} /></MemoryRouter>);
    await waitFor(() => expect(screen.getByText(formatUsd(0.25)!)).toBeInTheDocument());
    expect(screen.getByText('API-equivalent')).toBeInTheDocument();
    expect(screen.getByText('Reported')).toBeInTheDocument();
    expect(screen.getByText((_, el) => el?.tagName === 'LI' && (el.textContent ?? '').includes(`Cost on this page: ${formatUsd(0.75)}`))).toBeInTheDocument();
    expect(screen.queryByText(/Known cost on this page/)).not.toBeInTheDocument();
  });
});

describe('usage cost i18n', () => {
  it('has a translation for every string in every non-English locale', () => {
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    const keys = new Set<string>([API_EQUIVALENT_LABEL, API_EQUIVALENT_TOOLTIP]);
    for (const source of [panelSource, settingsSource, drilldownSource]) {
      for (const m of source.matchAll(/\bt\(\s*'((?:[^'\\]|\\.)*)'/g)) keys.add(m[1].replace(/\\'/g, "'"));
    }
    expect(keys.size).toBeGreaterThan(40);
    const missing: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === catalog.defaultLocale) continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const key of keys) {
        const text = pack.phrases?.[key] ?? pack.terms?.[key] ?? pack.sections?.[key];
        if (!text) missing.push(`${meta.code}: ${key}`);
        else if (key.includes('Weathertop') && !text.includes('Weathertop')) missing.push(`${meta.code}: Weathertop translated in ${key}`);
      }
    }
    expect(missing).toEqual([]);
  });
});
