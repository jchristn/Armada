import AsyncStorage from '@react-native-async-storage/async-storage';
import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import { AppState, Text } from 'react-native';
import * as client from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { findingOutcome, freezeSentence, limitToPass } from '@dashboard/lib/feedbackWords';
import ApprovalsLayout from '../app/(app)/(approvals)/_layout';
import InboxRoute from '../app/(app)/(approvals)/inbox';
import { clearNames } from '../approvals/names';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider } from '../notifications/NotificationContext';
import { canAct, parsePushData } from '../push/payload';
import { LineageDetail } from '../screens/operations/LineageDetail';
import { MissionFindings } from '../screens/operations/LineageFeedback';
import { EmployeeSummary } from '../screens/organization/EmployeeSummary';
import { SocketProvider } from '../socket/SocketContext';
import { socketFactory, type FakeSocket } from '../test/fakeSocket';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => ({
  ...require('../test/askFixtures').askClientMockFactory(),
  ...Object.fromEntries(['dismissInboxNotices', 'getLineage', 'enumerateFindings', 'getFinding', 'enumerateDisputes', 'enumerateEscalations', 'getEffectiveGuards', 'getLineageSummary', 'getInsightsPeople', 'getInsightsDefinitions', 'getInsightsAttention', 'sendMessage'].map((name) => [name, jest.fn()])),
}));

const api = client as jest.Mocked<typeof client>;
const en = (key: string, params?: Record<string, unknown>) => key.replace(/\{\{(\w+)\}\}/g, (_, name: string) => String(params?.[name] ?? ''));

const base = { severity: 'Warning', detail: '', tier: 'Decision', employeeId: 'emp_1', askedBy: 'Ada', lineageId: 'lin_1', waitsKey: 'The mission waits until this is answered.' } as const;
const ESCALATION = {
  ...base, id: 'esc_1', kind: 'escalation', title: 'Ada asks: Which database?', entityType: 'escalation', entityId: 'esc_1', href: '/inbox?item=esc_1', options: ['choose', 'answer'],
  escalation: {
    id: 'esc_1', state: 'Open', question: 'Which database?', context: 'Both work.', options: [{ label: 'SQLite', detail: 'Nothing to install.' }, { label: 'PostgreSQL' }],
    recommendation: 2, severity: 'High', blocking: true, level: 'Person', heldSinceUtc: '', employeeId: 'emp_1', createdUtc: '2026-12-01T00:00:00Z', lastUpdateUtc: '',
  },
} as unknown as InboxItem;
const DISPUTE = {
  ...base, id: 'fnd_1', kind: 'dispute', title: 'Judge and Worker disagree', entityType: 'finding', entityId: 'fnd_1', href: '/inbox?item=fnd_1', options: ['uphold', 'overrule', 'amend_plan', 'amend_specification'],
  dispute: {
    id: 'fnd_1', state: 'Open', subject: 'A timeout is missing', blocking: true, level: 'Person', heldSinceUtc: '', createdUtc: '', lastUpdateUtc: '',
    author: { employeeId: 'emp_j', text: 'The call can hang.', evidence: 'http.cs:12' }, addressee: { employeeId: 'emp_w', text: 'The client has a default.' },
  },
} as unknown as InboxItem;
const FREEZE = {
  ...base, id: 'frz_1', kind: 'guard_freeze', severity: 'Critical', title: 'A guard froze work: Ada', entityName: 'Ada', entityType: 'freeze', entityId: 'frz_1', href: '/lineages/lin_1',
  messageKey: '{{guard}} counted {{used}} and the limit is {{limit}}.', messageParams: { subject: 'Ada', guard: 'LineageWork', used: '200', limit: '200' }, options: ['release', 'raise_limit', 'close_lineage'],
} as unknown as InboxItem;

let sockets: FakeSocket[] = [];
function Providers({ children }: { children: ReactNode }) {
  const { sockets: list, factory } = socketFactory();
  sockets = list;
  return (
    <ThemeProvider>
      <AuthProvider>
        <LocaleProvider serverUrl={null} bundledCatalog={() => ({ defaultLocale: 'en', supportedLocales: [], locales: {} })}>
          <SocketProvider serverUrl="http://h:1" token="tok" factory={factory}>
            <NotificationProvider>
              <ApprovalsProvider enabled>{children}</ApprovalsProvider>
            </NotificationProvider>
          </SocketProvider>
        </LocaleProvider>
      </AuthProvider>
    </ThemeProvider>
  );
}

const EMPLOYEE = { id: 'emp_1', name: 'Ada', status: 'Active', createdUtc: '2026-12-01T00:00:00Z', runtimeKind: 'Captain' };

async function show(url: string, employee: Record<string, unknown> = EMPLOYEE) {
  await renderRouter({
    _layout: () => <Providers><Slot /></Providers>,
    '(approvals)/_layout': ApprovalsLayout,
    '(approvals)/inbox': InboxRoute,
    '(work)/lineages/[id]': () => <LineageDetail id="lin_1" />,
    findings: () => <MissionFindings missionId="msn_1" />,
    employee: () => <EmployeeSummary employee={employee as never} employees={[]} />,
    '(work)/missions/[id]': () => <Text>Mission screen</Text>,
  }, { initialUrl: url });
  await act(async () => { sockets[0]?.open(); });
  await act(async () => { await Promise.resolve(); });
}

const press = (id: string) => act(async () => { await fireEvent.press(screen.getByTestId(id)); });
const type = (id: string, text: string) => act(async () => { await fireEvent.changeText(screen.getByTestId(id), text); });
const page = (objects: unknown[]) => ({ objects, totalRecords: objects.length }) as never;

beforeEach(async () => {
  await AsyncStorage.clear();
  jest.clearAllMocks();
  clearNames();
  Object.defineProperty(AppState, 'currentState', { get: () => 'active', configurable: true });
  api.getEmployee.mockImplementation(async (id: string) => ({ id, name: ({ emp_1: 'Ada', emp_j: 'Judge', emp_w: 'Worker', emp_m: 'Director' } as Record<string, string>)[id] }) as never);
  api.answerInboxItem.mockResolvedValue({ itemId: '', kind: '', option: '' } as never);
});

describe('questions, disputes and freezes in Needs You (AG-7.26)', () => {
  it('an escalation shows its options as buttons with the recommended one marked, and a tap then Send answers', async () => {
    api.getInbox.mockResolvedValue([ESCALATION]);
    await show('/inbox');
    const recommended = await screen.findByTestId('escalation-option-esc_1-2');
    expect(recommended).toHaveTextContent(/PostgreSQL.*Recommended/);
    expect(screen.getByTestId('escalation-option-esc_1-1')).not.toHaveTextContent(/Recommended/);
    await press('escalation-option-esc_1-1');
    expect(api.answerInboxItem).not.toHaveBeenCalled();
    await press('escalation-choice-cancel');
    expect(api.answerInboxItem).not.toHaveBeenCalled();
    api.getInbox.mockResolvedValue([]);
    await press('escalation-option-esc_1-2');
    expect(api.answerInboxItem).not.toHaveBeenCalled();
    await press('escalation-choice-send');
    expect(api.answerInboxItem).toHaveBeenCalledWith('esc_1', { option: 'choose', choice: '2' });
    await waitFor(() => expect(screen.getByTestId('inbox-answers')).toHaveTextContent(/Your answer went to Ada/));
  });

  it('an escalation can be answered in words', async () => {
    api.getInbox.mockResolvedValue([ESCALATION]);
    await show('/inbox');
    await waitFor(() => expect(screen.getByTestId('escalation-write-esc_1')).toBeTruthy());
    await press('escalation-write-esc_1');
    expect(screen.getByTestId('escalation-send')).toBeDisabled();
    await type('escalation-text', ' Use both ');
    await press('escalation-send');
    expect(api.answerInboxItem).toHaveBeenCalledWith('esc_1', { option: 'answer', reason: 'Use both' });
  });

  it('a dispute shows both positions and takes a decision with a reason', async () => {
    api.getInbox.mockResolvedValue([DISPUTE]);
    await show('/inbox');
    await waitFor(() => expect(screen.getByTestId('dispute-author-fnd_1')).toHaveTextContent(/Raised the findingJudge.*The call can hang/));
    expect(screen.getByTestId('dispute-addressee-fnd_1')).toHaveTextContent(/Does not agreeWorker.*The client has a default/);
    await press('dispute-overrule-fnd_1');
    expect(screen.getByTestId('dispute-confirm')).toBeDisabled();
    await type('dispute-reason', 'The default is 30 seconds.');
    await press('dispute-confirm');
    expect(api.answerInboxItem).toHaveBeenCalledWith('fnd_1', { option: 'overrule', reason: 'The default is 30 seconds.' });
  });

  it('a guard freeze says in one sentence what tripped, and is released, raised or closed', async () => {
    api.getInbox.mockResolvedValue([FREEZE]);
    await show('/inbox');
    await waitFor(() => expect(screen.getByTestId('freeze-sentence-frz_1')).toHaveTextContent('One request has caused 200 missions and answers. The limit is 200.'));
    await press('freeze-raise-frz_1');
    await type('freeze-limit', '200');
    expect(screen.getByTestId('freeze-raise-confirm')).toBeDisabled();
    await type('freeze-limit', '500');
    await press('freeze-raise-confirm');
    expect(api.answerInboxItem).toHaveBeenLastCalledWith('frz_1', { option: 'raise_limit', choice: '500' });
    await press('freeze-close-frz_1');
    expect(api.answerInboxItem).toHaveBeenCalledTimes(1);
    await press('freeze-close-confirm-confirm');
    expect(api.answerInboxItem).toHaveBeenLastCalledWith('frz_1', { option: 'close_lineage' });
    await press('freeze-release-frz_1');
    expect(api.answerInboxItem).toHaveBeenLastCalledWith('frz_1', { option: 'release' });
  });

  it('a freeze of the organization offers only what the server takes', async () => {
    api.getInbox.mockResolvedValue([{ ...FREEZE, lineageId: null, options: ['release'], messageParams: { subject: 'Ada', guard: 'RunsPerDay', used: '50', limit: '50' } }]);
    await show('/inbox');
    await waitFor(() => expect(screen.getByTestId('freeze-release-frz_1')).toBeTruthy());
    expect(screen.queryByTestId('freeze-raise-frz_1')).toBeNull();
    expect(screen.queryByTestId('freeze-close-frz_1')).toBeNull();
  });

  it('long-running work asks to go on, and a budget warning uses the standard card of notices, dismissed together', async () => {
    const renewal = { ...FREEZE, id: 'frz_2', entityId: 'frz_2', kind: 'lineage_renewal', messageParams: { guard: 'LineageAge', used: '14', limit: '14' } } as InboxItem;
    const budget = { ...base, id: 'bdg_1', kind: 'budget_warning', tier: 'Notice', title: 'Budget used up: Ada', entityType: 'budget', entityId: 'bdg_1', href: '/server?tab=budgets', options: [] } as unknown as InboxItem;
    api.getInbox.mockResolvedValue([renewal, budget]);
    api.dismissInboxNotices.mockResolvedValue({ dismissed: ['bdg_1'], kept: [] });
    await show('/inbox');
    await waitFor(() => expect(screen.getByTestId('freeze-release-frz_2')).toHaveTextContent('Let it go on'));
    expect(screen.getByTestId('freeze-sentence-frz_2')).toHaveTextContent('This work has been going on for 14 days. The limit is 14.');
    expect(screen.getByTestId('intervention-budget_warning-bdg_1')).toBeTruthy();
    await press('inbox-dismiss-notices');
    expect(api.dismissInboxNotices).toHaveBeenCalledWith({ ids: ['bdg_1'] });
  });

  it('the item a notification names comes first, and says so when it no longer waits', async () => {
    api.getInbox.mockResolvedValue([ESCALATION, DISPUTE]);
    await show('/inbox?item=fnd_1');
    await waitFor(() => expect(screen.getByTestId('inbox-named')).toHaveTextContent(/A timeout is missing/));
    expect(screen.getByText('Waiting for your approval (1)')).toBeTruthy();
    expect(screen.getAllByTestId('feedback-dispute-fnd_1')).toHaveLength(1);
  });

  it('says that a named item is gone', async () => {
    api.getInbox.mockResolvedValue([]);
    await show('/inbox?item=esc_9');
    await waitFor(() => expect(screen.getByTestId('inbox-named')).toHaveTextContent(/no longer waits for an answer/));
  });

  it('pushes of each kind open the item and carry no Approve or Deny', () => {
    for (const [kind, id] of [['escalation', 'esc_1'], ['dispute', 'fnd_1'], ['guard_freeze', 'frz_1'], ['lineage_renewal', 'frz_2']]) {
      const payload = parsePushData({ kind, entityId: id, url: `/inbox?item=${id}`, category: 'Proposal' });
      expect(payload).toMatchObject({ kind, entityId: id, path: `/inbox?item=${id}` });
      expect(canAct(payload!)).toBe(false);
    }
  });
});

describe('a lineage tells its feedback (AG-7.32)', () => {
  const FINDING = { id: 'fnd_1', state: 'Closed', subjectKind: 'Change', severity: 'Blocking', scenario: 'The call can hang.', file: 'http.cs', line: 12, authorEmployeeName: 'Judge', disposition: 'Rejected', dispositionReason: 'Default.', disputeUpheld: false, createdUtc: '2026-12-01T00:00:00Z' };

  it('says what was found, what was done, who decided, and how close the work is to its limits', async () => {
    api.getLineage.mockResolvedValue({
      lineage: { id: 'lin_1', rootKind: 'Person', rootReference: null, rootEmployeeId: 'emp_1', people: [], state: 'Open', missionCount: 0, causedByLineageId: null, createdUtc: '2026-12-01T00:00:00Z', lastActivityUtc: '2026-12-01T00:00:00Z', closedUtc: null },
      rootTotals: { missions: 1, turns: 1, lineages: 1 }, hold: null, missions: [], caused: [], guardEvents: [{ id: 'gev_1', guard: 'PingPong', action: 'FreezeThread', used: 6, limit: 6, createdUtc: '2026-12-01T00:00:00Z' }],
    } as never);
    api.enumerateFindings.mockResolvedValue(page([FINDING]));
    api.getFinding.mockResolvedValue({ finding: FINDING, events: [{ id: 'fne_1', act: 'Decided', createdUtc: '2026-12-01T00:00:00Z' }] } as never);
    api.enumerateDisputes.mockResolvedValue(page([{ ...(DISPUTE.dispute as object), state: 'Decided', decision: 'Overrule', decisionReason: 'It has a default.', decidedByEmployeeId: 'emp_m' }]));
    api.enumerateEscalations.mockResolvedValue(page([{ ...(ESCALATION.escalation as object), state: 'Answered', answerOption: 2, answeredByEmployeeId: 'emp_m' }]));
    api.getEffectiveGuards.mockResolvedValue({ guards: [{ guard: 'HopLimit', limits: [{ setting: 'hopLimit', unit: '', enabled: true, limit: 8, used: 5 }] }] } as never);
    await show('/lineages/lin_1');
    await waitFor(() => expect(screen.getByTestId('lineage-counter-hopLimit')).toHaveTextContent('Hop 5 of 8'));
    expect(screen.getByTestId('lineage-findings')).toHaveTextContent(/1 in all. Every one is settled.*The finding is dropped/);
    await waitFor(() => expect(screen.getByTestId('lineage-dispute-fnd_1')).toHaveTextContent(/Decided by Director: It has a default/));
    expect(screen.getByTestId('lineage-escalation-esc_1')).toHaveTextContent(/Director: PostgreSQL/);
    expect(screen.getByText(/back and forth with nothing new/)).toBeTruthy();
    await press('lineage-finding-fnd_1');
    await waitFor(() => expect(screen.getByTestId('finding-decision')).toHaveTextContent(/Decided by Director.*The finding is dropped. It has a default/));
  });
});

describe('a mission names what reviewers found in it', () => {
  const FINDING = { id: 'fnd_1', state: 'Open', subjectKind: 'Change', severity: 'Blocking', scenario: 'The call can hang.', file: 'http.cs', line: 12, authorEmployeeName: 'Judge', disposition: null, disputeUpheld: null, createdUtc: '2026-12-01T00:00:00Z' };

  it('lists the findings', async () => {
    api.enumerateFindings.mockResolvedValue(page([FINDING]));
    await show('/findings');
    await waitFor(() => expect(screen.getByTestId('mission-finding-fnd_1')).toHaveTextContent(/The call can hang/));
    expect(api.enumerateFindings).toHaveBeenCalledWith(expect.objectContaining({ missionId: 'msn_1' }));
    expect(screen.getByTestId('mission-findings')).toHaveTextContent(/1 in all, 1 not settled yet/);
  });

  it('takes no room without any', async () => {
    api.enumerateFindings.mockResolvedValue(page([]));
    await show('/findings');
    await waitFor(() => expect(api.enumerateFindings).toHaveBeenCalled());
    expect(screen.queryByTestId('mission-findings')).toBeNull();
  });
});

describe('Leave A Message (AG-7.26)', () => {
  it('says why a frozen employee takes none', async () => {
    api.getInbox.mockResolvedValue([]);
    await show('/employee', { ...EMPLOYEE, status: 'Frozen' });
    expect(screen.getByTestId('employee-leave-message')).toBeDisabled();
    expect(screen.getByTestId('employee-summary-when')).toHaveTextContent(/It is frozen, so it takes no message now/);
  });

  it('stands beside Talk with when each is read, and keeps the text when sending fails', async () => {
    api.getInbox.mockResolvedValue([]);
    api.sendMessage.mockRejectedValueOnce(new Error('No way to reach it.')).mockResolvedValueOnce({} as never);
    await show('/employee');
    expect(screen.getByTestId('employee-talk')).toBeTruthy();
    expect(screen.getByTestId('employee-summary-when')).toHaveTextContent(/It answers now, while you wait.*It reads it at its next run/);
    await press('employee-leave-message');
    await type('leave-message-body', 'Hold the release.');
    await press('leave-message-send');
    expect(await screen.findByText('No way to reach it.')).toBeTruthy();
    await press('leave-message-send');
    expect(api.sendMessage).toHaveBeenLastCalledWith({ to: ['emp_1'], subject: null, body: 'Hold the release.' });
    await waitFor(() => expect(screen.queryByTestId('leave-message-body')).toBeNull());
  });

  it.each([['Retired', 'Captain'], ['Active', 'Remote']])('is not offered for an employee that is %s and %s', async (status, runtimeKind) => {
    api.getInbox.mockResolvedValue([]);
    await show('/employee', { ...EMPLOYEE, status, runtimeKind });
    expect(screen.getByTestId('employee-summary')).toBeTruthy();
    expect(screen.queryByTestId('employee-leave-message')).toBeNull();
  });
});

describe('words of the feedback loop', () => {
  it('a freeze without figures shows its reason, and another guard its label and figures', () => {
    expect(freezeSentence(en, { ...FREEZE, messageKey: null, messageParams: { subject: 'Ada' }, detail: 'Stop.' })).toBe('Stop.');
    expect(freezeSentence(en, { ...FREEZE, messageParams: { guard: 'HopLimit', used: '9', limit: '8' } })).toBe('This work was handed from agent to agent 9 times. The limit is 8.');
    expect(limitToPass({ messageParams: { guard: 'LineageWork', used: '900', limit: '200' } })).toBe(900);
  });

  it('says what was done about a finding', () => {
    expect(findingOutcome(en, { state: 'Answered', disposition: 'Fixed', disputeUpheld: null })).toBe('Fixed. Waits for a check');
    expect(findingOutcome(en, { state: 'Closed', disposition: 'Rejected', disputeUpheld: true })).toBe('The finding stands');
    expect(findingOutcome(en, { state: 'Open', disposition: null, disputeUpheld: null })).toBe('Waits for an answer');
  });
});
