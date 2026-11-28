import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import * as client from '@dashboard/api/client';
import type { TokenUsageSummaryResult, UsageCost, UsagePricingStatus } from '@dashboard/types/models';
import MoreLayout from '../app/(app)/(more)/_layout';
import ServerRoute from '../app/(app)/(more)/server';
import WorkLayout from '../app/(app)/(work)/_layout';
import ActivityRoute from '../app/(app)/(work)/activity';
import { costModelRows } from '../screens/activity/UsageCostCard';
import { validateWeathertopDraft, weathertopDraft, weathertopPayload } from '../screens/system/WeathertopSettingsSection';
import { page, renderW4Routes, resetW4 } from '../test/w4';

jest.mock('@dashboard/api/client', () => require('../test/w4Client').autoMockClient());

const api = client as jest.Mocked<typeof client>;

const ROUTES = {
  '(more)/_layout': MoreLayout,
  '(more)/more': () => null,
  '(more)/server': ServerRoute,
  '(more)/setup': () => null,
  '(work)/_layout': WorkLayout,
  '(work)/home': () => null,
  '(work)/activity': ActivityRoute,
};

function cost(over: Partial<UsageCost> = {}): UsageCost {
  return {
    amount: 1.5, reportedAmount: null, currency: 'USD', basis: 'Estimated', recordCount: 4, pricedRecordCount: 4, unpricedRecordCount: 0,
    reportedRecordCount: 0, pricedTokens: 3500, unpricedTokens: 0, coverage: 1, partial: false, unpricedModels: [], ...over,
  };
}

function summary(over: Partial<TokenUsageSummaryResult> = {}): TokenUsageSummaryResult {
  return {
    fromUtc: null, toUtc: null, bucketMinutes: 15, recordCount: 4, estimatedCount: 0, inputTokens: 1000, outputTokens: 500, cachedTokens: 2000, totalTokens: 3500,
    buckets: [],
    byModel: [{ model: 'claude-opus-5-5', inputTokens: 1000, outputTokens: 500, cachedTokens: 2000, totalTokens: 3000, cost: cost({ amount: 1.25 }) }],
    otherModels: { model: '(other)', inputTokens: 0, outputTokens: 0, cachedTokens: 0, totalTokens: 500, cost: cost({ amount: null, basis: null, partial: true, coverage: 0 }) },
    ...over,
  };
}

const PRICED = {
  cost: cost({ amount: 1.25, partial: true, coverage: 0.857, unpricedModels: ['local-llama'] }),
  costByProvider: [
    { provider: 'anthropic', inputTokens: 1000, outputTokens: 500, cachedTokens: 2000, totalTokens: 3000, estimatedCost: 1.25, cost: cost({ amount: 1.25 }) },
    { provider: 'unknown', inputTokens: 0, outputTokens: 0, cachedTokens: 0, totalTokens: 500, estimatedCost: null, cost: cost({ amount: null, basis: null, partial: true, coverage: 0 }) },
  ],
  pricing: { source: 'Weathertop', sourceUrl: 'https://weathertop.example.com', state: 'Ready', retrievedUtc: '2026-11-28T10:00:00Z', asOf: null },
};

function status(over: Partial<UsagePricingStatus> = {}): UsagePricingStatus {
  return {
    enabled: true, baseUrl: 'https://weathertop.info', state: 'Ready', refreshIntervalMinutes: 60, lastAttemptUtc: '2026-11-28T10:00:00Z',
    lastSuccessUtc: '2026-11-28T10:00:00Z', lastError: null, asOf: null, providerCount: 3, modelCount: 42, historyModelCount: 0, ...over,
  };
}

const SETTINGS = {
  admiralPort: 7890, mcpPort: 7891, maxCaptains: 5, heartbeatIntervalSeconds: 30, stallThresholdMinutes: 10, idleCaptainTimeoutSeconds: 0,
  landingMode: 'MergeAndPush', dataDirectory: '/data', databasePath: '/data/armada.db', logDirectory: '/data/logs', docksDirectory: '/data/docks',
  reposDirectory: '/data/repos', selfVesselId: null,
};

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.getHealth.mockResolvedValue({ status: 'Healthy', ports: { admiral: 7890, mcp: 7891, webSocket: 7892 } } as never);
  api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'armada' }]) as never);
  api.listFleets.mockResolvedValue(page([{ id: 'flt_1', name: 'Default' }]) as never);
  api.listCaptains.mockResolvedValue(page([{ id: 'cpt_1', name: 'Ada' }]) as never);
  api.getRebuildStatus.mockResolvedValue({ status: null } as never);
  api.getUsagePricingStatus.mockResolvedValue(status({ enabled: false, state: 'Disabled', lastSuccessUtc: null, modelCount: 0 }) as never);
});

describe('Weathertop settings model', () => {
  it('defaults to off and the public instance, validates like the dashboard, and sends the whole group', () => {
    const draft = weathertopDraft(null);
    expect(draft).toEqual({ enabled: false, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: '60', requestTimeoutSeconds: '15' });
    expect(validateWeathertopDraft(draft)).toEqual({});
    expect(validateWeathertopDraft({ ...draft, baseUrl: 'ftp://x', refreshIntervalMinutes: '4', requestTimeoutSeconds: '121' })).toEqual({ baseUrl: true, refreshIntervalMinutes: true, requestTimeoutSeconds: true });
    expect(weathertopPayload({ ...draft, enabled: true, baseUrl: '  ' })).toEqual({ enabled: true, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: 60, requestTimeoutSeconds: 15 });
  });

  it('cost rows add the (other) aggregate after the listed models', () => {
    expect(costModelRows(summary()).map((m) => m.model)).toEqual(['claude-opus-5-5', '(other)']);
    expect(costModelRows(null)).toEqual([]);
  });
});

describe('Token Usage cost', () => {
  it('cost off shows no cost, only the administrator hint that opens Server settings', async () => {
    api.getTokenUsage.mockResolvedValue(summary() as never);
    api.getSettings.mockResolvedValue(SETTINGS as never);
    const h = await renderW4Routes(ROUTES, '/activity?source=tokens');
    await waitFor(() => expect(screen.getByTestId('usage-cost-off')).toBeTruthy());
    expect(screen.getByText(/An administrator can turn on Usage Cost \(Weathertop\) in Server settings/)).toBeTruthy();
    expect(screen.queryByTestId('tokens-cost-tile')).toBeNull();
    expect(screen.queryByTestId('usage-cost-card')).toBeNull();
    expect(screen.getByTestId('usage-cost-settings-link')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('usage-cost-settings-link'));
    await waitFor(() => expect(h.getPathname()).toBe('/server'));
  });

  it('a user without admin rights gets the hint without the settings link', async () => {
    api.getTokenUsage.mockResolvedValue(summary() as never);
    await renderW4Routes(ROUTES, '/activity?source=tokens', 'user');
    await waitFor(() => expect(screen.getByTestId('usage-cost-off')).toBeTruthy());
    expect(screen.queryByTestId('usage-cost-settings-link')).toBeNull();
  });

  it('cost on shows the total, provider and model costs, the partial note and the Weathertop attribution', async () => {
    api.getTokenUsage.mockResolvedValue(summary(PRICED as Partial<TokenUsageSummaryResult>) as never);
    await renderW4Routes(ROUTES, '/activity?source=tokens');
    await waitFor(() => expect(screen.getByTestId('usage-cost-card')).toBeTruthy());
    const tile = screen.getByTestId('tokens-cost-tile');
    expect(within(tile).getByText('$1.25')).toBeTruthy();
    expect(within(tile).getByText('API-equivalent cost')).toBeTruthy();
    expect(within(tile).getByText('Partial')).toBeTruthy();
    expect(screen.getByTestId('usage-cost-partial').props.children.join('')).toContain('86% of tokens could be priced');
    expect(screen.getByText(/Not priced: local-llama/)).toBeTruthy();
    expect(within(screen.getByTestId('usage-cost-provider-anthropic')).getByText('$1.25')).toBeTruthy();
    expect(within(screen.getByTestId('usage-cost-provider-unknown')).getByText('Unknown provider')).toBeTruthy();
    expect(within(screen.getByTestId('usage-cost-provider-unknown')).getByText('Not priced')).toBeTruthy();
    expect(within(screen.getByTestId('usage-cost-model-(other)')).getByText('Other models')).toBeTruthy();
    expect(within(screen.getByTestId('usage-cost-attribution')).getByText(/Prices from/)).toBeTruthy();
    expect(within(screen.getByTestId('usage-cost-attribution')).getByText('Weathertop')).toBeTruthy();
    expect(screen.queryByTestId('usage-cost-off')).toBeNull();
  });

  it('before the first refresh it waits instead of showing amounts', async () => {
    api.getTokenUsage.mockResolvedValue(summary({ ...PRICED, pricing: { ...PRICED.pricing, state: 'Pending', retrievedUtc: null } } as Partial<TokenUsageSummaryResult>) as never);
    await renderW4Routes(ROUTES, '/activity?source=tokens');
    await waitFor(() => expect(screen.getByTestId('usage-cost-waiting')).toBeTruthy());
    expect(screen.queryByTestId('usage-cost-providers')).toBeNull();
  });

  it('flags stale rates', async () => {
    api.getTokenUsage.mockResolvedValue(summary({ ...PRICED, pricing: { ...PRICED.pricing, state: 'Stale' } } as Partial<TokenUsageSummaryResult>) as never);
    await renderW4Routes(ROUTES, '/activity?source=tokens');
    await waitFor(() => expect(screen.getByText('The last refresh failed, so the previous rates are still in use.')).toBeTruthy());
    expect(within(screen.getByTestId('usage-cost-attribution')).getByText('Stale')).toBeTruthy();
  });
});

describe('Settings > Server, Usage Cost (Weathertop)', () => {
  it('turns pricing on, saves the whole group, then tests the connection', async () => {
    api.getSettings.mockResolvedValue({ ...SETTINGS, weathertop: { enabled: false, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: 60, requestTimeoutSeconds: 15 } } as never);
    api.updateSettings.mockImplementation(async (body) => ({ ...SETTINGS, ...body }) as never);
    const h = await renderW4Routes(ROUTES, '/server');
    await waitFor(() => expect(screen.getByTestId('settings-weathertop-save')).toBeTruthy());
    expect(within(screen.getByTestId('settings-weathertop-state')).getByText('Off. No requests are made to Weathertop.')).toBeTruthy();
    expect(screen.getByTestId('settings-weathertop-save')).toBeDisabled();
    expect(screen.getByTestId('settings-weathertop-test')).toBeDisabled();

    await fireEvent(screen.getByTestId('settings-weathertop-enabled'), 'valueChange', true);
    await fireEvent.changeText(screen.getByTestId('settings-weathertop-baseUrl'), 'not a url');
    expect(screen.getByText('Must be an absolute http or https URL without a query.')).toBeTruthy();
    expect(screen.getByTestId('settings-weathertop-save')).toBeDisabled();
    await fireEvent.changeText(screen.getByTestId('settings-weathertop-baseUrl'), 'http://weathertop:8000');
    await fireEvent.changeText(screen.getByTestId('settings-weathertop-refreshIntervalMinutes'), '120');

    api.getUsagePricingStatus.mockResolvedValue(status({ baseUrl: 'http://weathertop:8000', state: 'Pending', lastSuccessUtc: null, modelCount: 0 }) as never);
    await act(async () => { await fireEvent.press(screen.getByTestId('settings-weathertop-save')); });
    expect(api.updateSettings).toHaveBeenCalledWith({ weathertop: { enabled: true, baseUrl: 'http://weathertop:8000', refreshIntervalMinutes: 120, requestTimeoutSeconds: 15 } });
    await waitFor(() => expect(h.notifications().toasts.map((x) => x.message)).toContain('Weathertop settings saved and applied.'));
    await waitFor(() => expect(within(screen.getByTestId('settings-weathertop-state')).getByText('Waiting for the first refresh.')).toBeTruthy());

    api.refreshUsagePricing.mockResolvedValue(status({ baseUrl: 'http://weathertop:8000' }) as never);
    await act(async () => { await fireEvent.press(screen.getByTestId('settings-weathertop-test')); });
    expect(api.refreshUsagePricing).toHaveBeenCalled();
    await waitFor(() => expect(h.notifications().toasts.map((x) => x.message)).toContain('Connected to Weathertop: 42 priced models.'));
    expect(within(screen.getByTestId('settings-weathertop-state')).getByText('Rates loaded.')).toBeTruthy();
  });

  it('a failed test reports the error', async () => {
    api.getSettings.mockResolvedValue({ ...SETTINGS, weathertop: { enabled: true, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: 60, requestTimeoutSeconds: 15 } } as never);
    api.getUsagePricingStatus.mockResolvedValue(status() as never);
    api.refreshUsagePricing.mockResolvedValue(status({ state: 'Error', lastError: 'timed out' }) as never);
    const h = await renderW4Routes(ROUTES, '/server');
    await waitFor(() => expect(screen.getByTestId('settings-weathertop-test')).not.toBeDisabled());
    await act(async () => { await fireEvent.press(screen.getByTestId('settings-weathertop-test')); });
    await waitFor(() => expect(h.notifications().toasts.map((x) => x.message)).toContain('Weathertop could not be reached: timed out'));
  });

  it('an older server without the group shows the defaults', async () => {
    api.getSettings.mockResolvedValue(SETTINGS as never);
    await renderW4Routes(ROUTES, '/server');
    await waitFor(() => expect(screen.getByTestId('settings-weathertop-save')).toBeTruthy());
    expect(screen.getByTestId('settings-weathertop-baseUrl').props.value).toBe('https://weathertop.info');
    expect(screen.getByTestId('settings-weathertop-requestTimeoutSeconds').props.value).toBe('15');
  });

  it('is hidden from tenant admins', async () => {
    api.getSettings.mockResolvedValue(SETTINGS as never);
    await renderW4Routes(ROUTES, '/server', 'tenantAdmin');
    await waitFor(() => expect(screen.getByTestId('settings-agent-save')).toBeTruthy());
    expect(screen.queryByTestId('settings-weathertop')).toBeNull();
  });
});
