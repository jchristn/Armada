import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { lineageTitle } from '@dashboard/lib/lineages';
import { EXECUTIVE_RECORD_KEYS, foldQuiet, metricValue, orderWord } from '@dashboard/lib/executiveRecords';
import { DELIVERY_KIND_TEXT } from '@dashboard/lib/deliveryPreferences';
import { scheduleText } from '@dashboard/lib/standingOrders';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { translateTemplate } from '@dashboard/i18n/catalog';
import ExecutiveRoute from '../app/(app)/(ask)/executives/[executiveId]';
import InboxRoute from '../app/(app)/(approvals)/inbox';
import ActivityRoute from '../app/(app)/(work)/activity';
import EmployeeRoute from '../app/(app)/(work)/employees/[id]';
import OrganizationRoute from '../app/(app)/(work)/organization';
import StandingOrderRoute from '../app/(app)/(work)/standing-orders/[id]';
import WakeRoute from '../app/(app)/(work)/wakes/[id]';
import { clearNames } from '../approvals/names';
import { DeliveryPreferencesSection, isTimeOfDay } from '../push/DeliveryPreferencesSection';
import { inboxShow } from '../screens/NeedsYouScreen';
import { brief, NIGHT, note, order, orderDetail, preferences, wake } from '../test/executiveFixtures';
import { emit, page, renderW4, renderW4Routes, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());
const api = client as jest.Mocked<typeof client>;

const ROUTES = {
  '(ask)/executives/[executiveId]': ExecutiveRoute, '(work)/standing-orders/[id]': StandingOrderRoute, '(work)/wakes/[id]': WakeRoute, '(work)/organization': OrganizationRoute,
  '(work)/activity': ActivityRoute, '(work)/employees/[id]': EmployeeRoute, '(approvals)/inbox': InboxRoute,
};
const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const ADA = { id: 'emp_exec', name: 'Ada', title: 'Executive', status: 'Active', duties: ['Manage'], scope: 'TenantWide', tenantId: 'ten_1', exposure: 'None', createdUtc: '2026-12-01T00:00:00Z', lastUpdateUtc: '2026-12-01T00:00:00Z' } as unknown as Employee;

beforeEach(async () => {
  await resetW4();
  clearNames();
  jest.clearAllMocks();
  const empty = async () => page([]) as never;
  for (const list of [api.enumerateWakes, api.enumerateStandingOrders, api.enumerateReports, api.enumerateFreezes, api.enumerateLineages, api.enumerateConversations, api.enumerateAgentActs, api.listEmployeeMemory, api.enumerateEmployeeInbox, api.listUsers]) (list as jest.Mock).mockImplementation(empty);
  api.getInbox.mockResolvedValue([]);
  api.getExecutive.mockResolvedValue(ADA as never);
  api.getEmployee.mockResolvedValue(ADA);
  api.getOrganizationSubtree.mockResolvedValue({ employee: ADA, reports: [] } as never);
  api.getStandingOrder.mockResolvedValue(orderDetail());
  api.getReport.mockResolvedValue(brief());
});

describe('the words of the records', () => {
  it('fold quiet wakes that follow each other, and never hide one that did something', () => {
    expect(foldQuiet(NIGHT).map((run) => run.wake?.id ?? run.quiet!.map((w) => w.id))).toEqual(['wak_5', 'wak_4', ['wak_3', 'wak_2', 'wak_1']]);
    expect(foldQuiet([])).toEqual([]);
  });

  it('say when an order wakes and what state it is in', () => {
    expect(scheduleText(t, { ...order().definition, schedule: 'Cron', cronExpression: '0 7 * * *', timeZone: 'Europe/Berlin' })).toBe('Every day at 07:00 (Europe/Berlin)');
    expect(orderWord(order({ isHeld: true })).text).toBe('Waits for an answer');
    expect(orderWord(order({ state: 'Paused', isHeld: true })).text).toBe('Paused');
    expect(metricValue({ value: 3, unit: 'h' })).toBe('3 h');
    expect(metricValue({ value: 86, unit: '%' })).toBe('86%');
    expect(lineageTitle({ title: 'Add partial refunds', rootKind: 'Person' }, t)).toBe('Add partial refunds');
    expect(lineageTitle({ title: null, rootKind: 'Schedule' }, t)).toBe('A schedule');
  });

  it('name every kind of Needs You item a person can make an exception for', () => {
    expect(Object.keys(DELIVERY_KIND_TEXT).sort()).toEqual(Object.values(INBOX_KINDS).sort());
    expect(new Set(EXECUTIVE_RECORD_KEYS).size).toBe(EXECUTIVE_RECORD_KEYS.length);
  });
});

describe('a brief', () => {
  it('opens from the link of its push as a page that reads, with each figure leading to what it counted', async () => {
    const h = await renderW4Routes(ROUTES, '/executives/emp_exec?tab=reports&report=rpt_1');
    await waitFor(() => expect(screen.getByTestId('report-title')).toHaveTextContent('A calm night, one repair'));
    expect(api.getReport).toHaveBeenCalledWith('rpt_1');
    expect(screen.getByTestId('report-body')).toHaveTextContent(/green again/);
    expect(screen.getByTestId('report-byline')).toHaveTextContent(/^Ada, .*It covers the time since/);
    expect(screen.getByText('At risk')).toBeTruthy();
    expect(screen.getByText('1,204')).toBeTruthy();
    expect(screen.getByText('81.5%')).toBeTruthy();
    // A figure without a page it came from is plain text, not a button to nowhere.
    expect(screen.getByTestId('report-metric-odd').props.accessibilityRole).toBeUndefined();
    await fireEvent.press(screen.getByTestId('report-metric-acts_without_asking'));
    await waitFor(() => expect(h.getPathname()).toBe('/activity'));
    expect(await screen.findByTestId('agent-acts-since')).toBeTruthy();
    expect(api.enumerateAgentActs).toHaveBeenCalledWith(expect.objectContaining({ decision: 'Allowed', createdAfter: '2026-12-17T06:00:00Z' }));
  });

  it('shows the error and a way to try again when it cannot be read', async () => {
    api.getReport.mockRejectedValueOnce(new Error('No such report'));
    await renderW4Routes(ROUTES, '/executives/emp_exec?tab=reports&report=rpt_1');
    await waitFor(() => expect(screen.getByText('No such report')).toBeTruthy());
    await fireEvent.press(screen.getByText('Retry'));
    await waitFor(() => expect(screen.getByTestId('report')).toBeTruthy());
  });

  it('is listed with the reports of the executive, and the team\'s are a choice away', async () => {
    api.enumerateReports.mockResolvedValue(page([brief()]) as never);
    await renderW4Routes(ROUTES, '/executives/emp_exec?tab=reports');
    await waitFor(() => expect(screen.getByTestId('report-rpt_1')).toBeTruthy());
    expect(screen.getByText('Brief')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('reports-from'));
    await fireEvent.press(screen.getByTestId('reports-from-option-team'));
    await waitFor(() => expect(api.enumerateReports).toHaveBeenLastCalledWith(expect.objectContaining({ belowEmployeeId: 'emp_exec' })));
  });
});

describe('an executive in the morning', () => {
  it('shows the last brief and the night: what it did stands out, and the quiet wakes are one line that opens', async () => {
    api.getEmployeeDesk.mockResolvedValue({ employeeId: 'emp_exec', health: 'AtRisk', healthReasons: ['One report says so.'], team: [], lastBrief: { id: 'rpt_1', text: 'A calm night, one repair', state: 'AtRisk', by: null, utc: '2026-12-18T06:00:00Z' } } as never);
    api.enumerateWakes.mockResolvedValue(page(NIGHT) as never);
    const h = await renderW4Routes(ROUTES, '/executives/emp_exec?tab=desk');
    await waitFor(() => expect(screen.getByTestId('executive-brief-open')).toBeTruthy());
    expect(screen.getByTestId('executive-health')).toHaveTextContent('One report says so.');
    expect(screen.getByText('Repaired the build.')).toBeTruthy();
    expect(screen.queryByTestId('wake-wak_2')).toBeNull();
    const quiet = screen.getByTestId('wakes-quiet-wak_3');
    expect(quiet.props.accessibilityLabel).toMatch(/^3 quiet wakes, nothing to do/);
    await fireEvent.press(quiet);
    expect(screen.getByTestId('wake-wak_2')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('executive-brief-open'));
    await waitFor(() => expect(h.getSearchParams()).toMatchObject({ tab: 'reports', report: 'rpt_1' }));
  });

  it('still shows the desk when the summary cannot be built', async () => {
    api.getEmployeeDesk.mockRejectedValue(new Error('boom'));
    api.enumerateWakes.mockRejectedValue(new Error('boom'));
    await renderW4Routes(ROUTES, '/executives/emp_exec?tab=desk');
    await waitFor(() => expect(screen.getByText('No standing order has woken it yet.')).toBeTruthy());
    expect(screen.queryByTestId('executive-brief')).toBeNull();
  });
});

describe('standing orders', () => {
  it('pause after a confirmation that says what follows', async () => {
    api.pauseStandingOrder.mockResolvedValue(order({ state: 'Paused' }));
    const h = await renderW4Routes(ROUTES, '/standing-orders/sor_1');
    await waitFor(() => expect(screen.getByTestId('standing-order')).toBeTruthy());
    expect(screen.getByTestId('order-schedule')).toHaveTextContent(/Every 30 minutes/);
    expect(screen.queryByTestId('order-resume')).toBeNull();
    api.getStandingOrder.mockResolvedValue(orderDetail({ state: 'Paused', pausedReason: 'Paused by someone.' }));
    await fireEvent.press(screen.getByTestId('order-pause'));
    expect(screen.getByText(/stops waking until someone resumes it/)).toBeTruthy();
    expect(api.pauseStandingOrder).not.toHaveBeenCalled();
    await fireEvent.press(screen.getByTestId('order-confirm-confirm'));
    await waitFor(() => expect(api.pauseStandingOrder).toHaveBeenCalledWith('sor_1'));
    await waitFor(() => expect(screen.getByTestId('order-paused')).toBeTruthy());
    expect(h.notifications().toasts.some((toast) => toast.message === 'The standing order is paused.')).toBe(true);
    expect(screen.getByTestId('order-resume')).toBeTruthy();
    expect(screen.queryByTestId('order-wake')).toBeNull();
  });

  it('show what a wake found and take the answer; a refusal is shown in the server\'s words', async () => {
    api.getStandingOrder.mockResolvedValue(orderDetail({ isHeld: true, heldByWakeId: 'wak_7', heldCondition: 'The build broke three times.' }));
    api.resumeStandingOrder.mockRejectedValue(new Error('Only the owner may change it.'));
    const h = await renderW4Routes(ROUTES, '/standing-orders/sor_1');
    await waitFor(() => expect(screen.getByText('The build broke three times.')).toBeTruthy());
    expect(screen.getByTestId('order-pause')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('order-resume'));
    await fireEvent.press(screen.getByTestId('order-confirm-confirm'));
    await waitFor(() => expect(h.notifications().toasts.some((toast) => toast.message === 'Only the owner may change it.')).toBe(true));
  });

  it('are listed under Organization, follow live wakes, and open', async () => {
    api.enumerateStandingOrders.mockResolvedValue(page([order(), order({ id: 'sor_2', isHeld: true, lastOutcome: 'Attention' })]) as never);
    const h = await renderW4Routes(ROUTES, '/organization?tab=orders');
    await waitFor(() => expect(screen.getByTestId('order-sor_2')).toBeTruthy());
    expect(screen.getByText('Waits for an answer')).toBeTruthy();
    const reads = api.enumerateStandingOrders.mock.calls.length;
    await emit(h, { type: 'wake.changed', data: {} });
    await waitFor(() => expect(api.enumerateStandingOrders.mock.calls.length).toBeGreaterThan(reads));
    await fireEvent.press(screen.getByTestId('order-sor_1'));
    await waitFor(() => expect(h.getPathname()).toBe('/standing-orders/sor_1'));
  });

  it('say why a wake started and lead to what it caused', async () => {
    api.getWake.mockResolvedValue(wake('wak_4', { outcome: 'Acted', source: 'Webhook', note: 'deploy finished', summary: 'Repaired the build.', lineageId: 'lin_1' }));
    await renderW4Routes(ROUTES, '/wakes/wak_4');
    await waitFor(() => expect(screen.getByTestId('wake-reason')).toHaveTextContent(/A webhook: deploy finished/));
    expect(screen.getByTestId('wake-summary')).toHaveTextContent(/Repaired the build/);
    expect(screen.getByTestId('wake-lineage')).toBeTruthy();
    expect(screen.getByTestId('wake-order')).toHaveTextContent(/Keep the nightly build green/);
  });
});

describe('one-time wakes', () => {
  const once = (over = {}) => wake('wak_9', { source: 'Once', state: 'Waiting', outcome: null, standingOrderId: '', sourceReference: 'emp_exec', note: 'Check release 4.', startedUtc: null, endedUtc: null, ...over });
  const next = { employeeId: 'emp_exec', dueUtc: null, source: null, standingOrderId: null, title: null, wakeId: null, frozen: false, triggers: 0, drafts: 1, paused: 0 };

  it('are set from the page of an employee that says what wakes it', async () => {
    api.getNextWake.mockResolvedValue(next as never);
    api.enumerateWakes.mockResolvedValue(page([once({ isPrivate: true, note: null })]) as never);
    api.scheduleWake.mockRejectedValueOnce(new Error('Ten already wait.')).mockResolvedValue(once());
    await renderW4Routes(ROUTES, '/employees/emp_exec');
    await waitFor(() => expect(screen.getByTestId('employee-next-wake')).toHaveTextContent('Nothing wakes it. It works only when somebody asks.'));
    expect(screen.getByText('1 standing order is a draft and has not started.')).toBeTruthy();
    expect(screen.getByText(/so its text is not shown/)).toBeTruthy();
    await fireEvent.press(screen.getByTestId('employee-wake-once'));
    await fireEvent.changeText(screen.getByTestId('schedule-wake-note'), 'Look again');
    await fireEvent.press(screen.getByTestId('schedule-wake-save'));
    await waitFor(() => expect(screen.getByText('Ten already wait.')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('schedule-wake-save'));
    await waitFor(() => expect(api.scheduleWake).toHaveBeenLastCalledWith({ employeeId: 'emp_exec', note: 'Look again', afterMinutes: 60 }));
    await waitFor(() => expect(screen.queryByTestId('schedule-wake-note')).toBeNull());
  });

  it('are cancelled on their page, which has no standing order', async () => {
    api.getWake.mockResolvedValue(once());
    api.cancelWake.mockResolvedValue(once({ state: 'Ended', outcome: 'Skipped' }));
    await renderW4Routes(ROUTES, '/wakes/wak_9');
    await waitFor(() => expect(screen.getByTestId('wake-reason')).toHaveTextContent(/It asked for this itself: Check release 4\./));
    expect(screen.queryByTestId('wake-order')).toBeNull();
    expect(api.getStandingOrder).not.toHaveBeenCalled();
    await fireEvent.press(screen.getByTestId('wake-cancel'));
    await fireEvent.press(screen.getByTestId('wake-confirm-confirm'));
    await waitFor(() => expect(api.cancelWake).toHaveBeenCalledWith('wak_9'));
  });
});

describe('an employee', () => {
  it('shows how much waits for it, its standing orders, and where its pinned notes came from', async () => {
    api.enumerateEmployeeInbox.mockResolvedValue(page([{}], { totalRecords: 3 }) as never);
    api.enumerateStandingOrders.mockResolvedValue(page([order()]) as never);
    api.listEmployeeMemory.mockResolvedValue(page([note('mem_1', { writtenByEmployeeId: 'emp_exec', lineageId: 'lin_1' }), note('mem_2', { memoryScope: 'Team', fromUntrusted: true, content: 'From a web page.' })]) as never);
    await renderW4Routes(ROUTES, '/employees/emp_exec');
    await waitFor(() => expect(screen.getByTestId('employee-summary-incoming')).toHaveTextContent(/3 items wait for it/));
    expect(api.enumerateEmployeeInbox).toHaveBeenCalledWith('emp_exec', { state: 'Pending', maxResults: 1 });
    await waitFor(() => expect(screen.getByTestId('order-sor_1')).toBeTruthy());
    await waitFor(() => expect(screen.getByText(/Its own note, written by Ada on/)).toBeTruthy());
    expect(screen.getByText(/A note of its team, written by Armada on/)).toBeTruthy();
    expect(screen.getByText('From outside content')).toBeTruthy();
    expect(api.listEmployeeMemory).toHaveBeenCalledWith('emp_exec', expect.objectContaining({ reads: true, pinned: true }));
  });
});

describe('Needs You from the figures of a brief', () => {
  it('opens on the tier the figure counted', async () => {
    expect([inboxShow(undefined, 'Notice'), inboxShow('problems'), inboxShow(undefined, 'Decision'), inboxShow('x', 'y')]).toEqual(['notices', 'problems', 'decisions', 'all']);
    await renderW4Routes(ROUTES, '/inbox?tier=Notice');
    await waitFor(() => expect(screen.getByTestId('inbox-show-notices').props.accessibilityState).toMatchObject({ selected: true }));
  });
});

describe('delivery preferences', () => {
  const last = () => api.setDeliveryPreferences.mock.calls.at(-1)![0];

  it('change how a group reaches the person and say that this holds on every device', async () => {
    api.getDeliveryPreferences.mockResolvedValue(preferences());
    api.setDeliveryPreferences.mockImplementation(async (next) => ({ ...preferences(), ...next }));
    await renderW4(<DeliveryPreferencesSection />);
    await waitFor(() => expect(screen.getByTestId('delivery-tier-Notice')).toBeTruthy());
    expect(screen.getByText(/applies to you on every phone and tablet/)).toBeTruthy();
    await fireEvent.press(screen.getByTestId('delivery-tier-Notice'));
    await fireEvent.press(screen.getByTestId('delivery-tier-Notice-option-InAppOnly'));
    await waitFor(() => expect(api.setDeliveryPreferences).toHaveBeenCalled());
    expect(last().tiers).toContainEqual({ tier: 'Notice', mode: 'InAppOnly', isDefault: false });
    expect(last().tiers).toHaveLength(3);
  });

  it('make an exception for one kind and take it back', async () => {
    api.getDeliveryPreferences.mockResolvedValue(preferences());
    api.setDeliveryPreferences.mockImplementation(async (next) => ({ ...preferences(), ...next }));
    await renderW4(<DeliveryPreferencesSection />);
    await waitFor(() => expect(screen.getByTestId('delivery-kind-add')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('delivery-kind-add'));
    await fireEvent.press(screen.getByTestId('delivery-kind-add-option-model_alert'));
    await waitFor(() => expect(last().kinds).toEqual([{ kind: 'model_alert', mode: 'PushNow' }]));
    await waitFor(() => expect(screen.getByTestId('delivery-kind-model_alert')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('delivery-kind-model_alert'));
    await fireEvent.press(screen.getByTestId('delivery-kind-model_alert-option-follow'));
    await waitFor(() => expect(last().kinds).toEqual([]));
  });

  it('set quiet hours in the zone of the phone, refuse a time that is none, and show what the server refused', async () => {
    api.getDeliveryPreferences.mockResolvedValue(preferences());
    api.setDeliveryPreferences.mockImplementation(async (next) => ({ ...preferences(), ...next }));
    await renderW4(<DeliveryPreferencesSection />);
    await waitFor(() => expect(screen.getByTestId('quiet-hours')).toBeTruthy());
    await act(async () => { await fireEvent(screen.getByTestId('quiet-hours'), 'valueChange', true); });
    await waitFor(() => expect(last().quietHours).toMatchObject({ start: '22:00', end: '07:00', firstTierBreaks: true }));
    await waitFor(() => expect(screen.getByTestId('quiet-start')).toBeTruthy());
    const saves = api.setDeliveryPreferences.mock.calls.length;
    await fireEvent.changeText(screen.getByTestId('quiet-start'), '25:00');
    await fireEvent.press(screen.getByTestId('quiet-save'));
    expect(screen.getByText('Write the time as 22:30.')).toBeTruthy();
    expect(api.setDeliveryPreferences.mock.calls.length).toBe(saves);
    api.setDeliveryPreferences.mockRejectedValueOnce(new Error('Unknown time zone Mars.'));
    await fireEvent.changeText(screen.getByTestId('quiet-start'), '21:30');
    await fireEvent.changeText(screen.getByTestId('quiet-zone'), 'Mars');
    await fireEvent.press(screen.getByTestId('quiet-save'));
    await waitFor(() => expect(screen.getByTestId('delivery-error')).toHaveTextContent('Unknown time zone Mars.'));
    // What the person typed is still there to correct.
    expect(screen.getByTestId('quiet-zone').props.value).toBe('Mars');
    expect([isTimeOfDay('07:05'), isTimeOfDay('7:05'), isTimeOfDay('24:00')]).toEqual([true, false, false]);
  });

  it('offer another try when they cannot be read', async () => {
    api.getDeliveryPreferences.mockRejectedValueOnce(new Error('Offline')).mockResolvedValue(preferences());
    await renderW4(<DeliveryPreferencesSection />);
    await waitFor(() => expect(screen.getByText('Offline')).toBeTruthy());
    await fireEvent.press(screen.getByText('Retry'));
    await waitFor(() => expect(screen.getByTestId('delivery-tier-Decision')).toBeTruthy());
  });
});
