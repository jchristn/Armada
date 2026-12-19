import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import type { InsightView } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { clearInsights } from '../lib/useInsights';
import { comparison, countValue, insightRow, insightsReport, insightTableOf, rateValue, ratioValue, unavailableValue } from '../test/insightFixtures';

const api = vi.hoisted(() => ({ getInsights: vi.fn(), getInsightsDefinitions: vi.fn(), getEmployeeRevisionEffect: vi.fn(), getInbox: vi.fn(), exportInsights: vi.fn(), exportInsightsJson: vi.fn(), enumerateSecrets: vi.fn(), listEmployees: vi.fn(), enumerateEmployees: vi.fn(), getSettings: vi.fn() }));
const auth = vi.hoisted(() => ({ isAdmin: false, isTenantAdmin: true }));
const toast = vi.hoisted(() => vi.fn());
const saveBlob = vi.hoisted(() => vi.fn());
vi.mock('../components/shared/saveBlob', () => ({ saveBlob }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../lib/employees', async (original) => ({ ...(await original<object>()), listWorkingEmployees: () => Promise.resolve([{ id: 'emp_1', name: 'Scout' }, { id: 'emp_2', name: 'Ranger' }]) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: toast }) }));
vi.mock('../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  const value = { t, locale: 'en', formatDateTime: (utc: string) => utc, formatDate: (utc: string) => utc, formatRelativeTime: () => 'a minute ago' };
  return { useLocale: () => value };
});

import InsightsHub from './InsightsHub';

const peopleTable = insightTableOf('by_employee', ['firstPassRate', 'missionsFinished'], [
  insightRow('emp_1', { firstPassRate: rateValue(6, 20, 0.15, 0.52), missionsFinished: countValue(20) }, { name: 'Scout' }),
  insightRow('emp_2', { firstPassRate: rateValue(2, 3, 0, 1), missionsFinished: countValue(3) }, { name: 'Ranger' }),
]);
const trend = insightTableOf('trend', ['firstPassRate', 'missionsFinished'], [
  insightRow('2026-12-11', { firstPassRate: rateValue(6, 8, 0.4, 0.93), missionsFinished: countValue(8) }, { bucket: '2026-12-11' }),
  insightRow('2026-12-12', { firstPassRate: unavailableValue(), missionsFinished: unavailableValue() }, { bucket: '2026-12-12' }),
]);
const REPORTS: Partial<Record<InsightView, ReturnType<typeof insightsReport>>> = {
  Attention: insightsReport('Attention', { attentionActs: countValue(12, 'attentionActs'), attentionPerChange: ratioValue(12, 5, 1.2, 4.2), attentionBacklog: countValue(3, 'attentionBacklog'), attentionOldest: countValue(7200000, 'attentionOldest', 'Milliseconds', '2 h 0 min') }, [],
    [comparison('attentionActs', countValue(20, 'attentionActs'), countValue(12, 'attentionActs'), 'NotCompared'), comparison('attentionPerChange', ratioValue(20, 2, 8, 13), ratioValue(12, 5, 1.2, 4.2), 'Better')]),
  People: insightsReport('People', { firstPassRate: rateValue(60, 80, 0.64, 0.83), missionsFinished: countValue(90) }, [peopleTable, trend]),
  Organization: insightsReport('Organization', { changesLanded: countValue(5, 'changesLanded'), missionsFinished: unavailableValue() }, []),
  Guards: insightsReport('Guards', { guardTrips: countValue(2, 'guardTrips') }, []),
  Wakes: insightsReport('Wakes', { wakes: countValue(0, 'wakes') }, []),
};
const open = (path = '/insights') => render(<MemoryRouter initialEntries={[path]}><Routes><Route path="/insights" element={<InsightsHub />} /></Routes></MemoryRouter>);

describe('InsightsHub', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    clearInsights();
    api.getInsights.mockImplementation((view: InsightView) => Promise.resolve(REPORTS[view] ?? insightsReport(view, {}, [])));
    api.getInsightsDefinitions.mockResolvedValue([{ id: 'firstPassRate', name: 'First-pass rate', text: 'Missions whose work passed its first review.' }]);
    api.getInbox.mockResolvedValue([{ title: 'Approve the release', waitingSinceUtc: '2026-12-18T07:00:00Z', askedBy: 'Scout' }]);
    api.enumerateSecrets.mockResolvedValue({ objects: [], totalRecords: 0 });
    api.exportInsights.mockResolvedValue('a,b');
  });

  it('answers the five questions in sentences that link to their evidence', async () => {
    open();
    const attention = within(await screen.findByRole('region', { name: 'How much of my attention did it take?' }));
    expect(await attention.findByText('People acted 12 times, against 20 in the 7 days before.')).toBeInTheDocument();
    expect(attention.getByText('Each shipped change took less attention than before.')).toBeInTheDocument();
    expect(attention.getByRole('link', { name: 'See attention' })).toHaveAttribute('href', '/insights?tab=attention');
    const struggling = within(screen.getByRole('region', { name: 'Which employee is struggling?' }));
    expect(await struggling.findByText(/^Scout: its work passes the first review less often/)).toBeInTheDocument();
    expect(struggling.getByRole('link', { name: 'Open the employee' })).toHaveAttribute('href', '/employees/emp_1');
    expect(await screen.findByText('"Approve the release" has waited 2 h 0 min.')).toBeInTheDocument();
    expect(await screen.findByText('Nobody was retuned in the last 30 days.')).toBeInTheDocument();
    expect(await screen.findByText('No tokens were recorded in this time.')).toBeInTheDocument();
  });

  it('hides a tab that has no data yet, and shows it when the address asks for it', async () => {
    const { unmount } = open();
    expect(await screen.findByRole('tab', { name: 'Guards' })).toBeInTheDocument();
    expect(screen.queryByRole('tab', { name: 'Wakes' })).toBeNull();
    expect(screen.queryByRole('tab', { name: 'A2A' })).toBeNull();
    unmount();
    open('/insights?tab=wakes');
    expect(await screen.findByRole('tab', { name: 'Wakes' })).toHaveAttribute('aria-selected', 'true');
  });

  it('says that a value is unavailable and never shows it as zero', async () => {
    open('/insights?tab=organization');
    expect((await screen.findAllByText('Unavailable: No day of this range was rolled up.')).length).toBeGreaterThan(0);
    expect(screen.getByText('No number')).toBeInTheDocument();
  });

  it('draws a rate with its counts, shows too few as counts, and has the same numbers as a table', async () => {
    open('/insights?tab=people');
    const card = within(await screen.findByRole('region', { name: 'First-pass rate by employee' }));
    expect(card.getByText('R41')).toBeInTheDocument();
    expect(await card.findByText('6 of 20 (30%, 15 to 52)')).toBeInTheDocument();
    const few = card.getByRole('img', { name: 'Ranger: 2 of 3 (too few for a rate)' });
    expect(few.querySelector('circle')).toBeNull();
    expect(card.getByText('Missions whose work passed its first review.')).toBeInTheDocument();
    await userEvent.click(card.getByRole('button', { name: 'Table' }));
    const table = within(card.getByRole('table'));
    expect(table.getByRole('link', { name: 'Scout' })).toHaveAttribute('href', '/employees/emp_1');
    expect(table.getByText('2 of 3 (too few for a rate)')).toBeInTheDocument();
  });

  it('saves a chart and a table as CSV and as JSON', async () => {
    api.exportInsightsJson.mockResolvedValue({ view: 'People' });
    open('/insights?tab=people');
    const card = within(await screen.findByRole('region', { name: 'First-pass rate by employee' }));
    await card.findByText('6 of 20 (30%, 15 to 52)');
    await userEvent.click(card.getByRole('button', { name: 'Actions' }));
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Save as CSV' }));
    await waitFor(() => expect(saveBlob).toHaveBeenLastCalledWith(expect.any(Blob), 'armada-insights-people-by_employee.csv'));
    await userEvent.click(card.getByRole('button', { name: 'Actions' }));
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Save as JSON' }));
    await waitFor(() => expect(saveBlob).toHaveBeenLastCalledWith(expect.any(Blob), 'armada-insights-people-by_employee.json'));
    expect(api.exportInsightsJson).toHaveBeenCalledWith('People', expect.objectContaining({ table: 'by_employee' }));
  });

  it('folds the employees with nothing in the time, and shows them when asked', async () => {
    const none = (id: string) => insightRow(id, { firstPassRate: rateValue(0, 0, 0, 0), missionsFinished: countValue(0) }, { name: id });
    const uncounted = insightRow('emp_7', { firstPassRate: unavailableValue(), missionsFinished: unavailableValue() }, { name: 'Uncounted' });
    api.getInsights.mockResolvedValue(insightsReport('People', {}, [insightTableOf('by_employee', ['firstPassRate', 'missionsFinished'], [...peopleTable.rows, none('Idle1'), none('Idle2'), none('Idle3'), uncounted])]));
    open('/insights?tab=people');
    const card = within(await screen.findByRole('region', { name: 'First-pass rate by employee' }));
    await userEvent.click(await card.findByRole('button', { name: 'Table' }));
    expect(card.queryByText('Idle1')).toBeNull();
    expect(card.getByText('Uncounted')).toBeInTheDocument();
    await userEvent.click(card.getByRole('button', { name: 'Show 3 more with nothing in this time' }));
    expect(card.getByText('Idle1')).toBeInTheDocument();
  });

  it('hatches a day that was not counted and names it', async () => {
    open('/insights?tab=people');
    const card = within(await screen.findByRole('region', { name: 'First-pass rate over time' }));
    expect(await card.findByText('Not counted')).toBeInTheDocument();
    expect(card.getByRole('img', { name: 'First-pass rate over time' }).querySelectorAll('circle')).toHaveLength(1);
  });

  it('asks again with the range and the filter that were chosen', async () => {
    open('/insights?tab=people');
    await userEvent.selectOptions(await screen.findByLabelText('Time'), '30d');
    await waitFor(() => expect(api.getInsights).toHaveBeenCalledWith('People', { range: '30d' }));
  });
});
