import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import { comparison, countValue, insightRow, insightsReport, insightTableOf, rateValue, ratioValue, unavailableValue } from '@dashboard/test/insightFixtures';
import type { InboxItem, InsightsReport } from 'armada-ai-client/types/models';
import { AttentionCard } from '../components/insights/AttentionCard';
import { CapacityCard } from '../components/insights/CapacityCard';
import { EmployeeScorecard } from '../components/insights/EmployeeScorecard';
import { firstPassByEmployee, OrganizationHealth } from '../components/insights/OrganizationHealth';
import { UsageByEmployee } from '../components/insights/UsageByEmployee';
import { LineageTook } from '../screens/operations/LineageFeedback';
import { mockRouter } from '../test/routerMock';
import { renderScreen } from '../test/screen';

const mockInbox: { items: InboxItem[]; loaded: boolean } = { items: [], loaded: true };
const mockShare = jest.fn(async (..._args: unknown[]) => undefined);
jest.mock('armada-ai-client', () => {
  const names = ['getInsightsAttention', 'getInsightsOrganization', 'getInsightsPeople', 'getInsightsDefinitions', 'getInsightsCapacity', 'getInsightsCost', 'exportInsightsJson', 'exportInsights', 'getLineageSummary'];
  return { ...require('../test/operationsClient').operationsClientMockFactory(), ...Object.fromEntries(names.map((name) => [name, jest.fn()])) };
});
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());
jest.mock('../notifications/ApprovalsContext', () => ({ ...jest.requireActual('../notifications/ApprovalsContext'), useApprovals: () => mockInbox }));
jest.mock('../screens/activity/exportFile', () => ({ ...jest.requireActual('../screens/activity/exportFile'), shareTextFile: (...args: unknown[]) => mockShare(...args) }));

const api = client as jest.Mocked<typeof client>;
const press = (id: string) => act(async () => { await fireEvent.press(screen.getByTestId(id)); });
const item = (id: string, title: string, waitingSinceUtc?: string) => ({ id, title, kind: 'proposal', tier: 'Decision', waitingSinceUtc }) as unknown as InboxItem;

const attention = insightsReport('Attention', { attentionActs: countValue(4, 'attentionActs'), attentionBacklog: countValue(2, 'attentionBacklog'), attentionOldest: countValue(1, 'attentionOldest', 'Milliseconds', '2 h 5 min') }, [], [
  comparison('attentionActs', countValue(9, 'attentionActs'), countValue(4, 'attentionActs'), 'NotCompared'),
  comparison('attentionPerChange', ratioValue(9, 3, 1, 5), ratioValue(4, 8, 0.2, 0.9), 'Better'),
]);

beforeEach(() => {
  jest.clearAllMocks();
  mockInbox.items = [];
  api.getInsightsAttention.mockResolvedValue(attention);
});

describe('attention on Home and in Needs You (AG-9.16)', () => {
  it('says what the week took against the week before, and opens the item that has waited the longest', async () => {
    mockInbox.items = [item('b', 'Newer', '2026-12-18T07:00:00Z'), item('a', 'Older', '2026-12-17T07:00:00Z'), item('c', 'Undated')];
    await renderScreen(<AttentionCard testID="card" />);
    await waitFor(() => expect(screen.getByTestId('card-spent')).toHaveTextContent(/People acted 4 times, against 9 in the 7 days before\.Each shipped change took less attention than before\./));
    expect(screen.getByTestId('card-oldest')).toHaveTextContent(/"Older" has waited 2 h 5 min\..*2 items wait for you now/);
    await press('card-oldest');
    expect(mockRouter.push).toHaveBeenCalledWith('/inbox?item=a');
  });

  it('leaves an empty list to Needs You, and says it on Home', async () => {
    api.getInsightsAttention.mockResolvedValue({ ...attention, values: { ...attention.values, attentionBacklog: countValue(0, 'attentionBacklog') } });
    await renderScreen(<AttentionCard testID="card" showEmpty={false} />);
    await screen.findByTestId('card-spent');
    expect(screen.queryByTestId('card-oldest')).toBeNull();
    await renderScreen(<AttentionCard testID="home" />);
    await waitFor(() => expect(screen.getByTestId('home-oldest')).toHaveTextContent(/Nothing waits for you/));
  });

  it('says why there are no numbers', async () => {
    api.getInsightsAttention.mockRejectedValue(new Error('The database is busy.'));
    await renderScreen(<AttentionCard testID="card" />);
    await waitFor(() => expect(screen.getByTestId('card')).toHaveTextContent(/The database is busy/));
  });
});

describe('the organization and an employee (AG-9.16)', () => {
  const organization = insightsReport('Organization', { changesLanded: countValue(12, 'changesLanded'), firstPassRate: rateValue(80, 100, 0.71, 0.87), failureRate: rateValue(2, 100, 0.01, 0.07, 'failureRate') }, [
    insightTableOf('by_employee', ['firstPassRate'], [
      insightRow('emp_1', { firstPassRate: rateValue(2, 20, 0.03, 0.3) }, { name: 'Ada' }), insightRow('emp_2', { firstPassRate: rateValue(3, 4, 0, 0) }, { name: 'Bo' }), insightRow('emp_3', { firstPassRate: rateValue(0, 0, 0, 0) }, { name: 'Cy' }),
    ]),
  ]);

  it('names the employee that stands out and opens it, with the three numbers under it', async () => {
    await renderScreen(<OrganizationHealth insights={{ data: organization, loading: false, error: '' }} />);
    expect(screen.getByTestId('org-health-answer')).toHaveTextContent(/Ada: its work passes the first review less often/);
    expect(screen.getByTestId('measure-firstPassRate')).toHaveTextContent(/80 of 100 \(80%, 71 to 87\)/);
    await press('org-health-answer');
    expect(mockRouter.push).toHaveBeenCalledWith('/employees/emp_1');
  });

  it('gives each row its rate, counts when they are few, and nothing when nothing was reviewed', () => {
    const shown = firstPassByEmployee((text, params) => text.replace(/\{\{(\w+)\}\}/g, (_, name: string) => String(params?.[name])), organization);
    expect([...shown]).toEqual([['emp_1', '10% passed the first review'], ['emp_2', '3 of 4 passed the first review']]);
  });

  it('a scorecard shows four numbers first, and an unknown one in words', async () => {
    api.getInsightsDefinitions.mockResolvedValue([{ id: 'firstPassRate', name: 'First-pass rate' }, { id: 'cost', name: 'Cost' }] as never);
    const values = { missionsFinished: countValue(5), firstPassRate: rateValue(3, 4, 0, 0), failureRate: rateValue(0, 5, 0, 0.4, 'failureRate'), attentionActs: countValue(1), cost: unavailableValue('None of these tokens has a known price. Turn on Weathertop pricing in the settings.', 'cost') };
    api.getInsightsPeople.mockResolvedValue(insightsReport('People', {}, [insightTableOf('by_employee', Object.keys(values), [insightRow('emp_1', values, { name: 'Ada' })])]));
    await renderScreen(<EmployeeScorecard employeeId="emp_1" />);
    await waitFor(() => expect(screen.getByTestId('scorecard-firstPassRate')).toHaveTextContent('First-pass rate3 of 4 (too few for a rate)'));
    expect(screen.queryByTestId('scorecard-cost')).toBeNull();
    await press('scorecard-more');
    expect(screen.getByTestId('scorecard-cost')).toHaveTextContent(/Unavailable: None of these tokens has a known price/);
    expect(api.getInsightsPeople).toHaveBeenCalledWith(expect.objectContaining({ range: '30d', employeeId: 'emp_1' }));
  });
});

describe('capacity, usage by employee and a lineage (AG-9.16)', () => {
  it('tells where the allowance went and what runs out', async () => {
    const used = (percent: number, out: InsightsReport['values'][string]) => ({ allowanceUsed: { ...countValue(percent / 100, 'allowanceUsed', 'Rate', `${percent}%`) }, windowRunsOutIn: out });
    api.getInsightsCapacity.mockResolvedValue(insightsReport('Capacity', { seatTime: countValue(1, 'seatTime', 'Milliseconds', '12 h'), capacityWait: unavailableValue() }, [
      insightTableOf('allowance', ['allowanceUsed', 'windowRunsOutIn'], [
        insightRow('rlg_1', used(90, countValue(1, 'windowRunsOutIn', 'Milliseconds', '2 h')), { name: 'work', group: 'FiveHours' }), insightRow('rlg_1', used(40, countValue(1, 'windowRunsOutIn', 'Milliseconds', '1 d')), { name: 'work', group: 'Week' }),
      ]),
    ]));
    await renderScreen(<CapacityCard />);
    await waitFor(() => expect(screen.getByTestId('capacity-answer')).toHaveTextContent(/Fullest now: work, 5-hour window, 90% used/));
    expect(screen.getByTestId('capacity-card')).toHaveTextContent(/work, Weekly window40% used\. Runs out in 1 d at this rate\./);
    expect(screen.getByTestId('measure-capacityWait')).toHaveTextContent(/Unavailable: No day of this range was rolled up/);
  });

  it('lists who used the tokens, without those who used none, and shares the same table', async () => {
    const row = (id: string, tokens: number, cost: InsightsReport['values'][string], unpriced = 0) => insightRow(id, { cost, tokens: countValue(tokens, 'tokens'), unpricedTokens: countValue(unpriced, 'unpricedTokens') }, { name: id });
    api.getInsightsCost.mockResolvedValue(insightsReport('Cost', {}, [insightTableOf('by_employee', ['cost', 'tokens', 'unpricedTokens'], [
      row('emp_1', 1200, { ...countValue(2, 'cost', 'Usd', '$2.00'), estimated: true }, 200), row('emp_2', 300, unavailableValue('None of these tokens has a known price. Turn on Weathertop pricing in the settings.', 'cost'), 300), row('emp_3', 0, countValue(0, 'cost')),
    ])]));
    api.exportInsights.mockResolvedValue('view,table\n');
    await renderScreen(<UsageByEmployee />);
    await waitFor(() => expect(screen.getByTestId('usage-employee-emp_1')).toHaveTextContent(/1,200 tokens, \$2\.00 \(estimate\) API-equivalent cost, 200 tokens have no known price/));
    expect(screen.getByTestId('usage-employee-emp_2')).toHaveTextContent(/300 tokens, No known price/);
    expect(screen.queryByTestId('usage-employee-emp_3')).toBeNull();
    await press('employee-usage-30d');
    await press('usage-employee-share');
    expect(api.exportInsights).toHaveBeenCalledWith('Cost', expect.objectContaining({ range: '30d', table: 'by_employee' }));
    expect(mockShare).toHaveBeenCalledWith(expect.stringMatching(/^armada-usage-by-employee-.*\.csv$/), 'view,table\n', 'text/csv');
    api.exportInsightsJson.mockResolvedValue(insightsReport('Cost', {}));
    await press('usage-employee-share-json');
    expect(api.exportInsightsJson).toHaveBeenCalledWith('Cost', expect.objectContaining({ range: '30d', table: 'by_employee' }));
    expect(mockShare).toHaveBeenLastCalledWith(expect.stringMatching(/\.json$/), expect.stringContaining('"view": "Cost"'), 'application/json');
  });

  it('counts an open lineage so far, and tells how a closed one ended', async () => {
    api.getLineageSummary.mockResolvedValue({ durationMs: 60000, missions: 2, missionsFailed: 1, landed: 1, humanActs: 3, employees: 2, highestHop: 1, reworkRounds: 0, findings: 0, guardTrips: 0, tokens: 0, coordinationTokens: 0, costMicros: 0, unpricedTokens: 0, outcome: 'Landed' } as never);
    await renderScreen(<LineageTook lineageId="lin_1" state="Open" />);
    await waitFor(() => expect(screen.getByTestId('lineage-took')).toHaveTextContent(/What it took so far.*2, of which 1 failed.*Decisions by people3/));
    expect(screen.queryByTestId('lineage-took-outcome')).toBeNull();
    await renderScreen(<LineageTook lineageId="lin_2" state="Closed" />);
    await waitFor(() => expect(screen.getByTestId('lineage-took-outcome')).toHaveTextContent(/A change landed/));
  });
});
