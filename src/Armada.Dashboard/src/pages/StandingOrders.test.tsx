import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { Employee, StandingOrder, StandingOrderDefinition, StandingOrderRevision, Trigger, TriggerFire, TriggerTestResult, Wake } from 'armada-ai-client/types/models';
import {
  ApiError, createStandingOrder, createTrigger, enumerateEmployees, enumerateStandingOrderRevisions, enumerateStandingOrders, enumerateTriggerFires, enumerateTriggers, enumerateWakes, getStandingOrder, getTrigger, getWake,
  pauseStandingOrder, cancelWake, getNextWake, resumeStandingOrder, scheduleWake, testTrigger, wakeStandingOrder,
} from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import NextWakeCard from '../components/orders/NextWakeCard';
import OrganizationHub from './OrganizationHub';
import StandingOrderDetail from './StandingOrderDetail';
import TriggerDetail from './TriggerDetail';
import WakeDetail from './WakeDetail';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const none = { success: true, totalRecords: 0, totalMs: 1, objects: [] };
  return {
    ...actual,
    createStandingOrder: vi.fn(), createTrigger: vi.fn(), enumerateEmployees: vi.fn(), enumerateStandingOrderRevisions: vi.fn(), enumerateStandingOrders: vi.fn(), enumerateTriggerFires: vi.fn(), enumerateTriggers: vi.fn(),
    enumerateWakes: vi.fn(), getStandingOrder: vi.fn(), getTrigger: vi.fn(), getWake: vi.fn(), pauseStandingOrder: vi.fn(), cancelWake: vi.fn(), getNextWake: vi.fn(), resumeStandingOrder: vi.fn(), scheduleWake: vi.fn(), testTrigger: vi.fn(), wakeStandingOrder: vi.fn(),
    listUsers: vi.fn(async () => ({ ...none, totalRecords: 1, objects: [{ id: 'usr_1', tenantId: 'default', email: 'owner@example.com' }] })), listVessels: vi.fn(async () => none), listPipelines: vi.fn(async () => none),
    listAuthorityGrants: vi.fn(async () => none), enumerateAuthorityGrants: vi.fn(async () => none), getEmployee: vi.fn(async (id: string) => ({ id, name: 'Quinn' })),
  };
});

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatDate: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
const auth = { isTenantAdmin: true, isAdmin: true, user: { user: { id: 'usr_1', tenantId: 'default' } } };
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const employee = { id: 'emp_1', tenantId: 'default', handle: 'quinn', name: 'Quinn', title: 'QA engineer', duties: ['Test'], hasOffice: true, status: 'Active', exposure: 'None', runtimeKind: 'Captain', tags: [], skills: [] } as unknown as Employee;
const definition = (over: Partial<StandingOrderDefinition> = {}): StandingOrderDefinition => ({
  title: 'Watch main', objective: 'Watch the main branch', healthy: 'The build is green.', mayDo: null, escalateTo: null, schedule: 'Interval', minIntervalMinutes: 30, maxIntervalMinutes: 1440, cronExpression: null, timeZone: null,
  action: 'Wake', vesselId: null, pipeline: null, instructions: null, catchUp: 'Skip', ...over,
});
const order = (over: Partial<StandingOrder> = {}): StandingOrder => ({
  id: 'sor_1', tenantId: 'default', employeeId: 'emp_1', employeeName: 'Quinn', definition: definition(), state: 'Active', revision: 2, origin: 'Person', requestedByUserId: 'usr_1', createdByEmployeeId: null, currentIntervalMinutes: 120,
  nextDueUtc: '2026-12-02T10:00:00Z', lastWakeUtc: '2026-12-02T08:00:00Z', lastOutcome: 'Quiet', lastWakeId: 'wak_2', consecutiveFailures: 0, heldByWakeId: null, heldCondition: null, heldItemId: null, pausedReason: null, isHeld: false,
  createdUtc: '2026-12-01T00:00:00Z', lastUpdateUtc: '2026-12-02T08:00:00Z', ...over,
});
const wake = (over: Partial<Wake> = {}): Wake => ({
  id: 'wak_1', tenantId: 'default', standingOrderId: 'sor_1', employeeId: 'emp_1', dueUtc: '2026-12-02T06:00:00Z', source: 'Schedule', sourceReference: null, note: null, askedUtc: null, conversationId: null, missionId: null, isPrivate: false, state: 'Ended', outcome: 'Quiet', summary: 'The build is green.', condition: null,
  requestedNextUtc: null, attempt: 1, claimedBy: null, inboxItemId: null, turnId: null, voyageId: null, lineageId: null, requestedByUserId: null, intervalMinutes: 60, createdUtc: '2026-12-02T06:00:00Z', startedUtc: '2026-12-02T06:00:00Z',
  endedUtc: '2026-12-02T06:03:00Z', lastUpdateUtc: '2026-12-02T06:03:00Z', ...over,
});
const trigger = (over: Partial<Trigger> = {}): Trigger => ({
  id: 'trg_1', tenantId: 'default', name: 'storefront issues', kind: 'GitHub', enabled: true, targetKind: 'StandingOrder', employeeId: 'emp_1', standingOrderId: 'sor_1', pipelineId: null, vesselId: null, intakeAction: null, authorityKinds: [],
  eventTypes: ['issues'], filter: 'example/storefront', labelMappings: [], secretId: 'sec_1', hasSigningSecret: true, ratePerMinute: 60, webhookPath: '/api/v1/triggers/trg_1/webhook', createdByUserId: 'usr_1', updatedByUserId: null,
  lastFiredUtc: null, lastOutcome: null, chatLinkId: null, chatSender: null, createdUtc: '2026-12-01', lastUpdateUtc: '2026-12-01', ...over,
});
const WAKES = [
  wake({ id: 'wak_2', startedUtc: '2026-12-02T08:00:00Z', endedUtc: '2026-12-02T08:03:00Z', intervalMinutes: 120 }),
  wake({ id: 'wak_1', source: 'GitHub', sourceReference: 'trg_1', outcome: 'Acted', summary: 'I sent out a fix.', note: 'Issue example/storefront#1 opened: Sample title' }),
];
const detail = (over: Partial<StandingOrder> = {}) => ({ order: order(over), employeeName: 'Quinn', minIntervalMinutes: 30, maxIntervalMinutes: 1440, recentWakes: WAKES, openWake: null }) as never;

const Where = () => { const location = useLocation(); return <output data-testid="where">{location.pathname}{location.search}</output>; };
function renderAt(address: string) {
  return render(
    <MemoryRouter initialEntries={[address]}>
      <Routes>
        <Route path="/organization" element={<OrganizationHub />} />
        <Route path="/standing-orders/:id" element={<StandingOrderDetail />} />
        <Route path="/wakes/:id" element={<WakeDetail />} />
        <Route path="/triggers/:id" element={<TriggerDetail />} />
      </Routes>
      <Where />
    </MemoryRouter>,
  );
}

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  Object.assign(auth, { isTenantAdmin: true, isAdmin: true });
  vi.mocked(enumerateEmployees).mockResolvedValue(page([employee]));
  vi.mocked(enumerateStandingOrders).mockResolvedValue(page([order()]));
  vi.mocked(getStandingOrder).mockResolvedValue(detail());
  vi.mocked(enumerateWakes).mockResolvedValue(page(WAKES));
  vi.mocked(enumerateTriggers).mockResolvedValue(page([trigger()]));
  vi.mocked(enumerateTriggerFires).mockResolvedValue(page([]));
  vi.mocked(getTrigger).mockResolvedValue(trigger() as never);
  vi.mocked(getWake).mockResolvedValue(WAKES[1] as never);
  vi.mocked(enumerateStandingOrderRevisions).mockResolvedValue(page([
    { standingOrderId: 'sor_1', number: 2, tenantId: 'default', origin: 'Person', userId: 'usr_1', employeeId: null, change: 'Updated', reason: 'It touched release once', state: 'Active', definition: definition({ mayDo: 'Never change release.' }), createdUtc: '2026-12-02' },
    { standingOrderId: 'sor_1', number: 1, tenantId: 'default', origin: 'Person', userId: 'usr_1', employeeId: null, change: 'Created', reason: null, state: 'Active', definition: definition(), createdUtc: '2026-12-01' },
  ] as StandingOrderRevision[]));
});

describe('Standing Orders', () => {
  it('lists each order with its schedule, its next wake and what its last wakes came to', async () => {
    renderAt('/organization?tab=orders');
    const row = (await screen.findByRole('link', { name: 'Watch main' })).closest('tr') as HTMLElement;
    expect(row).toHaveTextContent('Every 30 minutes to 1 day');
    expect(row).toHaveTextContent('2026-12-02T10:00:00Z');
    expect(await within(row).findByRole('img', { name: 'The last 2 wakes: Nothing found 1, Acted 1' })).toBeInTheDocument();
  });

  it('stops an order that wakes every minute before it is sent, and sends one that is sound', async () => {
    vi.mocked(createStandingOrder).mockResolvedValue(order() as never);
    renderAt('/organization?tab=orders');
    fireEvent.click(await screen.findByRole('button', { name: '+ Standing order' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'New standing order' }));
    await dialog.findByRole('option', { name: /Quinn/ });
    fireEvent.change(dialog.getByRole('combobox', { name: /Who keeps it/ }), { target: { value: 'emp_1' } });
    fireEvent.change(dialog.getByRole('textbox', { name: /What it watches or does/ }), { target: { value: 'Look at the queue' } });
    const soonest = dialog.getByRole('spinbutton', { name: /soonest/ });
    fireEvent.change(soonest, { target: { value: '1' } });
    expect(dialog.getByRole('status')).toHaveTextContent(/more often than every 5 minutes.*use a trigger/);
    expect(dialog.getByRole('button', { name: 'Add standing order' })).toBeDisabled();
    fireEvent.change(soonest, { target: { value: '10' } });
    fireEvent.click(dialog.getByRole('button', { name: 'Add standing order' }));
    await waitFor(() => expect(createStandingOrder).toHaveBeenCalledWith(expect.objectContaining({ employeeId: 'emp_1', objective: 'Look at the queue', minIntervalMinutes: 10, state: 'Active' })));
  });

  it('shows the reason when the server refuses a cron expression that never comes due', async () => {
    vi.mocked(createStandingOrder).mockRejectedValue(new ApiError('The cron expression "0 0 31 2 *" never comes due: no date matches all of its fields.', 400, null));
    renderAt('/organization?tab=orders');
    fireEvent.click(await screen.findByRole('button', { name: '+ Standing order' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'New standing order' }));
    await dialog.findByRole('option', { name: /Quinn/ });
    fireEvent.change(dialog.getByRole('combobox', { name: /Who keeps it/ }), { target: { value: 'emp_1' } });
    fireEvent.change(dialog.getByRole('textbox', { name: /What it watches or does/ }), { target: { value: 'Brief me' } });
    fireEvent.click(dialog.getByRole('radio', { name: /At set times/ }));
    fireEvent.change(dialog.getByRole('combobox', { name: /Days/ }), { target: { value: 'custom' } });
    fireEvent.change(dialog.getByRole('textbox', { name: /Cron expression/ }), { target: { value: '0 0 31 2 *' } });
    fireEvent.click(dialog.getByRole('button', { name: 'Add standing order' }));
    expect(await dialog.findByRole('alert')).toHaveTextContent(/never comes due/);
  });

  it('says when an order wakes next, why then and what can wake it sooner, and draws the wait over time', async () => {
    renderAt('/standing-orders/sor_1');
    const next = (await screen.findByRole('heading', { name: 'Next wake' })).closest('section') as HTMLElement;
    expect(next).toHaveTextContent('It waits 2 hours, because it found nothing to do.');
    expect(await within(next).findByRole('link', { name: 'storefront issues' })).toHaveAttribute('href', '/triggers/trg_1');
    const strip = within(screen.getByRole('list', { name: 'Recent outcomes, oldest first' })).getAllByRole('link');
    expect(strip.map((mark) => mark.getAttribute('href'))).toEqual(['/wakes/wak_1', '/wakes/wak_2']);
    expect(strip[0]).toHaveAccessibleName(/Acted.*I sent out a fix/);
    expect(await screen.findByText('The wait went from 1 hour to 2 hours over 2 wakes.')).toBeInTheDocument();
  });

  it('shows what a revision changed, who changed it and why', async () => {
    renderAt('/standing-orders/sor_1');
    fireEvent.click(await screen.findByRole('button', { name: 'Revision 2' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Revision 2' }));
    const changed = dialog.getByRole('heading', { name: 'What changed' }).closest('section') as HTMLElement;
    expect(changed).toHaveTextContent('What it may do');
    expect(changed).toHaveTextContent('Never change release.');
    expect(changed).not.toHaveTextContent('What healthy looks like');
    expect(dialog.getByText('It touched release once')).toBeInTheDocument();
  });

  it('points a held order at the wake that found something and at Needs You', async () => {
    vi.mocked(getStandingOrder).mockResolvedValue(detail({ isHeld: true, heldByWakeId: 'wak_9', heldCondition: 'release-branch-red' }));
    renderAt('/standing-orders/sor_1');
    expect(await screen.findByRole('link', { name: 'See that wake' })).toHaveAttribute('href', '/wakes/wak_9');
    expect(screen.getByRole('link', { name: 'Answer it in Needs You' })).toHaveAttribute('href', '/inbox');
    expect(screen.getByRole('button', { name: 'Resume' })).toBeInTheDocument();
  });

  it('asks before it wakes or pauses an order', async () => {
    vi.mocked(wakeStandingOrder).mockResolvedValue(wake() as never);
    vi.mocked(pauseStandingOrder).mockResolvedValue(order({ state: 'Paused' }) as never);
    renderAt('/standing-orders/sor_1');
    fireEvent.click(await screen.findByRole('button', { name: 'Wake now' }));
    expect(wakeStandingOrder).not.toHaveBeenCalled();
    fireEvent.click(within(await screen.findByRole('dialog')).getByRole('button', { name: /^Wake/ }));
    await waitFor(() => expect(wakeStandingOrder).toHaveBeenCalledWith('sor_1', null));
    fireEvent.click(await screen.findByRole('button', { name: 'Pause' }));
    fireEvent.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Pause' }));
    await waitFor(() => expect(pauseStandingOrder).toHaveBeenCalled());
  });

  it('says why a wake happened, what it was told and what came of it', async () => {
    renderAt('/wakes/wak_1');
    expect(await screen.findByText('I sent out a fix.')).toBeInTheDocument();
    expect(await screen.findByText(/The trigger storefront issues/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open the trigger' })).toHaveAttribute('href', '/triggers/trg_1');
    expect(screen.getByText('Issue example/storefront#1 opened: Sample title')).toBeInTheDocument();
    expect(screen.getByText('(took 3 minutes)')).toBeInTheDocument();
  });

  it('says that an order is not there, and offers the list', async () => {
    vi.mocked(getStandingOrder).mockRejectedValue(new ApiError('Not found', 404, null));
    renderAt('/standing-orders/sor_gone');
    expect(await screen.findByText('Standing order not found.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open Standing Orders' })).toHaveAttribute('href', '/organization?tab=orders');
  });
});

describe('Triggers', () => {
  it('shows the signing secret once, after the trigger is made, and then opens its page', async () => {
    vi.mocked(createTrigger).mockResolvedValue({ trigger: trigger(), signingSecret: 'canary-signing-secret' } as never);
    renderAt('/organization?tab=orders&view=triggers');
    fireEvent.click(await screen.findByRole('button', { name: '+ Trigger' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'New trigger' }));
    fireEvent.change(dialog.getByRole('textbox', { name: 'Name' }), { target: { value: 'storefront issues' } });
    await dialog.findByRole('option', { name: /Watch main/ });
    fireEvent.change(dialog.getByRole('combobox', { name: /Standing order/ }), { target: { value: 'sor_1' } });
    fireEvent.click(dialog.getByRole('button', { name: 'Add trigger' }));
    const shown = await screen.findByRole('dialog', { name: 'Signing secret of storefront issues' });
    expect(createTrigger).toHaveBeenCalledWith(expect.objectContaining({ kind: 'GitHub', targetKind: 'StandingOrder', standingOrderId: 'sor_1', authorityKinds: [] }));
    expect(within(shown).getByDisplayValue('canary-signing-secret')).toBeInTheDocument();
    fireEvent.click(within(shown).getAllByRole('button', { name: /Done|Close/ }).pop() as HTMLElement);
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/triggers/trg_1'));
    expect(await screen.findByText(/\/api\/v1\/triggers\/trg_1\/webhook/)).toBeInTheDocument();
    expect(screen.queryByDisplayValue('canary-signing-secret')).not.toBeInTheDocument();
  });

  it('previews what the employee would read without firing, then fires for real', async () => {
    const preview = { triggerId: 'trg_1', outcome: 'Accepted', wouldStart: 'Wake', employeeId: 'emp_1', employeeName: 'Quinn', authorityKinds: [], delivered: 'Issue example/storefront#1 opened: Sample title', explanation: '', fire: null } as unknown as TriggerTestResult;
    vi.mocked(testTrigger).mockResolvedValueOnce(preview).mockResolvedValueOnce({ ...preview, fire: { id: 'tfr_1', result: 'Started', startedKind: 'Wake', startedId: 'wak_3' } as TriggerFire });
    renderAt('/triggers/trg_1');
    fireEvent.click(await screen.findByRole('button', { name: 'Test' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Test storefront issues' }));
    fireEvent.click(dialog.getByRole('button', { name: 'Preview' }));
    expect(await dialog.findByText('Issue example/storefront#1 opened: Sample title')).toBeInTheDocument();
    expect(dialog.getByText(/It would wake Quinn for the standing order/)).toBeInTheDocument();
    expect(testTrigger).toHaveBeenLastCalledWith('trg_1', expect.stringContaining('Sample title'), 'issues', false);
    fireEvent.click(dialog.getByRole('button', { name: 'Fire it for real' }));
    expect(await dialog.findByRole('link', { name: 'Open what it started' })).toHaveAttribute('href', '/wakes/wak_3');
    expect(testTrigger).toHaveBeenLastCalledWith('trg_1', expect.any(String), 'issues', true);
  });

  it('logs what arrived, and says what was wrong with a delivery that was refused', async () => {
    vi.mocked(enumerateTriggerFires).mockResolvedValue(page([
      { id: 'tfr_1', triggerId: 'trg_1', kind: 'GitHub', outcome: 'BadSignature', result: null, isTest: false, eventName: 'issues', action: 'opened', summary: null, payloadBytes: 100, createdUtc: '2026-12-02T09:00:00Z' } as unknown as TriggerFire,
    ]));
    renderAt('/triggers/trg_1');
    const log = (await screen.findByRole('heading', { name: 'Log' })).closest('section') as HTMLElement;
    const row = (await within(log).findByText('Wrong signature', { selector: 'td *' })).closest('tr') as HTMLElement;
    expect(row).toHaveTextContent('issues');
    expect(within(row).getByText('Wrong signature').closest('td')).toHaveAttribute('title', expect.stringMatching(/uses the signing secret of this trigger/));
  });

  it('shows no controls to a person who may not change triggers', async () => {
    Object.assign(auth, { isTenantAdmin: false, isAdmin: false });
    renderAt('/triggers/trg_1');
    expect(await screen.findByRole('heading', { name: 'storefront issues' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Test' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Delete' })).not.toBeInTheDocument();
  });
});

describe('One-time wakes', () => {
  const once = (over: Partial<Wake> = {}) => wake({ id: 'wak_9', standingOrderId: '', source: 'Once', sourceReference: 'emp_1', state: 'Waiting', outcome: null, summary: null, note: 'Check release 4.', askedUtc: '2026-12-02T05:00:00Z', startedUtc: null, endedUtc: null, ...over });
  const next = { employeeId: 'emp_1', dueUtc: '2026-12-02T06:00:00Z', source: 'Once', standingOrderId: null, title: null, wakeId: 'wak_9', frozen: false, triggers: 0, drafts: 1, paused: 0 } as never;

  it('says when an employee wakes next, starts a draft, sets a wake and cancels one', async () => {
    vi.mocked(getNextWake).mockResolvedValue(next);
    vi.mocked(enumerateWakes).mockResolvedValue(page([once()]));
    vi.mocked(enumerateStandingOrders).mockResolvedValue(page([order({ state: 'Draft' })]));
    vi.mocked(resumeStandingOrder).mockResolvedValue(order());
    vi.mocked(scheduleWake).mockResolvedValue(once());
    vi.mocked(cancelWake).mockResolvedValue(once({ state: 'Ended', outcome: 'Skipped' }));
    render(<MemoryRouter><NextWakeCard employee={employee} /></MemoryRouter>);
    expect(await screen.findByText('Wakes 2026-12-02T06:00:00Z, for a one-time wake')).toBeInTheDocument();
    expect(screen.getByText('1 standing order is a draft and has not started.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Start: Watch main' }));
    await waitFor(() => expect(resumeStandingOrder).toHaveBeenCalledWith('sor_1'));

    fireEvent.click(screen.getByRole('button', { name: 'Wake it once' }));
    const dialog = screen.getByRole('dialog', { name: 'Wake Quinn once' });
    expect(within(dialog).getByRole('button', { name: 'Set the wake' })).toBeDisabled();
    fireEvent.change(within(dialog).getByLabelText('What it should look at or do'), { target: { value: 'Look again' } });
    fireEvent.change(within(dialog).getByLabelText('When'), { target: { value: '180' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Set the wake' }));
    await waitFor(() => expect(scheduleWake).toHaveBeenCalledWith({ employeeId: 'emp_1', note: 'Look again', afterMinutes: 180 }));

    fireEvent.click(screen.getByRole('button', { name: /^Cancel the wake: / }));
    fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Cancel the wake' }));
    await waitFor(() => expect(cancelWake).toHaveBeenCalledWith('wak_9'));
  });

  it('lists those that wait, and shows one without an order behind it', async () => {
    vi.mocked(enumerateWakes).mockResolvedValue(page([once({ isPrivate: true, note: null })]));
    renderAt('/organization?tab=orders&view=once');
    expect(await screen.findByText(/so its text is not shown/)).toBeInTheDocument();
    expect(enumerateWakes).toHaveBeenCalledWith(expect.objectContaining({ source: 'Once', status: 'Waiting' }));
    vi.mocked(getWake).mockResolvedValue(once({ conversationId: 'cnv_1' }));
    fireEvent.click(screen.getByRole('link', { name: '2026-12-02T06:00:00Z' }));
    expect(await screen.findByRole('heading', { name: 'One-time wake' })).toBeInTheDocument();
    expect(screen.getByText('It asked for this itself')).toBeInTheDocument();
    expect(screen.getByText('Check release 4.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cancel the wake' })).toBeInTheDocument();
    expect(getStandingOrder).not.toHaveBeenCalled();
  });
});
