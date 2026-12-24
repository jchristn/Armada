import AsyncStorage from '@react-native-async-storage/async-storage';
import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import { AppState, Linking, Text } from 'react-native';
import * as client from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import ApprovalsLayout from '../app/(app)/(approvals)/_layout';
import ApprovalsRoute from '../app/(app)/(approvals)/approvals';
import InboxRoute from '../app/(app)/(approvals)/inbox';
import {
  approvalTargetFromInboxItem,
  approvalTargetFromPush,
  approvalTargetKey,
  decideApproval,
  interventionFor,
  runIntervention,
} from '../approvals/actions';
import { newApprovalItems, approvalKey } from '../approvals/approvalToasts';
import { clearNames } from '../approvals/names';
import { hireOf, orderedChanges, organizationRequestKind, retuneOf } from '../approvals/organizationRequests';
import { setOpenAskThread } from '../ask/openThread';
import * as auth from '../auth/AuthContext';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider, useNotifications, type NotificationState } from '../notifications/NotificationContext';
import { SocketProvider } from '../socket/SocketContext';
import { socketFactory, type FakeSocket } from '../test/fakeSocket';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
jest.mock('@dashboard/lib/askPaging', () => require('../test/askFixtures').askPagingMockFactory());

const api = client as jest.Mocked<typeof client>;

function item(over: Partial<InboxItem>): InboxItem {
  return { kind: 'failed', severity: 'Warning', title: 'Failed: Fix login', detail: 'boom', entityType: 'mission', entityId: 'msn_1', href: '/missions/msn_1', ...over };
}

const ASK_ITEM = item({ kind: 'proposal', title: 'Waiting for your approval: Dispatch 1 mission', detail: 'Armada proposed an action', entityType: 'proposal', entityId: 'prp_1', href: '/conversations/thr_1' });
const CLI_ITEM = item({
  kind: 'cli_permission', title: 'CLI permission: Bash git push', entityType: 'cli_permission_request', entityId: 'cpr_1', href: '/server?tab=cli-permissions&request=cpr_1',
  cliPermission: { id: 'cpr_1', toolName: 'Bash', summaryText: 'git push', status: 'Pending', canDecide: true, conversationId: 'thr_9', conversationTitle: 'Release' },
});
const REVIEW_ITEM = item({ kind: 'review', title: 'Review: Fix login', entityType: 'mission', entityId: 'msn_7', entityName: 'Fix login', href: '/missions/msn_7' });
const DEPLOY_ITEM = item({ kind: 'deployment_approval', title: 'Deploy', entityType: 'deployment', entityId: 'dpl_1', environmentName: 'production', deploymentTitle: 'Release 2.3', href: '/deployments/dpl_1' });
const LANDING_ITEM = item({ kind: 'landing_failed', severity: 'Critical', title: 'Landing failed: Fix login', entityId: 'msn_2', href: '/missions/msn_2' });
const STALLED_ITEM = item({ kind: 'stalled_captain', title: 'Stalled captain: Ada', entityType: 'captain', entityId: 'cpt_1', href: '/captains/cpt_1' });

describe('approval actions (shared with push actions)', () => {
  beforeEach(() => jest.clearAllMocks());

  it('maps inbox items to approval targets', () => {
    expect(approvalTargetFromInboxItem(ASK_ITEM)).toEqual({ kind: 'proposal', conversationId: 'thr_1', proposalId: 'prp_1' });
    expect(approvalTargetFromInboxItem(CLI_ITEM)).toEqual({ kind: 'cli_permission', requestId: 'cpr_1' });
    expect(approvalTargetFromInboxItem(REVIEW_ITEM)).toEqual({ kind: 'review', missionId: 'msn_7' });
    expect(approvalTargetFromInboxItem(DEPLOY_ITEM)).toEqual({ kind: 'deployment_approval', deploymentId: 'dpl_1' });
    expect(approvalTargetFromInboxItem(LANDING_ITEM)).toBeNull();
    expect(approvalTargetFromInboxItem({ ...ASK_ITEM, href: '/inbox' })).toEqual({ kind: 'proposal', conversationId: null, proposalId: 'prp_1' });
    expect(approvalTargetFromInboxItem({ ...ASK_ITEM, href: '/ask/thr_2' })).toEqual({ kind: 'proposal', conversationId: 'thr_2', proposalId: 'prp_1' });
  });

  it('maps push payloads (PushMessageData) to approval targets', () => {
    expect(approvalTargetFromPush({ kind: 'proposal', entityId: 'prp_1', conversationId: 'thr_1', url: '/ask/thr_1' })).toEqual({ kind: 'proposal', conversationId: 'thr_1', proposalId: 'prp_1' });
    expect(approvalTargetFromPush({ kind: 'proposal', entityId: 'prp_1', url: '/ask/thr%201' })).toEqual({ kind: 'proposal', conversationId: 'thr 1', proposalId: 'prp_1' });
    expect(approvalTargetFromPush({ kind: 'cli_permission', entityId: 'cpr_1', url: '/server?tab=cli-permissions&request=cpr_1' })).toEqual({ kind: 'cli_permission', requestId: 'cpr_1' });
    expect(approvalTargetFromPush({ kind: 'review', entityId: 'msn_1' })).toEqual({ kind: 'review', missionId: 'msn_1' });
    expect(approvalTargetFromPush({ kind: 'deployment_approval', entityId: 'dpl_1' })).toEqual({ kind: 'deployment_approval', deploymentId: 'dpl_1' });
    expect(approvalTargetFromPush({ kind: 'voyage_finished', entityId: 'vyg_1' })).toBeNull();
    expect(approvalTargetFromPush({ kind: 'model_alert', entityId: 'mal_1', url: '/inbox?modelAlert=mal_1' })).toBeNull();
    expect(approvalTargetFromPush({ kind: 'proposal', entityId: 'prp_1' })).toEqual({ kind: 'proposal', conversationId: null, proposalId: 'prp_1' });
    expect(approvalTargetFromPush(null)).toBeNull();
  });

  it('decides through the dashboard endpoints', async () => {
    api.answerInboxItem.mockResolvedValue({ proposal: { id: 'prp_1', status: 'Executed' } } as never);
    const result = await decideApproval({ kind: 'proposal', conversationId: 'thr_1', proposalId: 'prp_1' }, 'approve');
    expect(api.answerInboxItem).toHaveBeenLastCalledWith('prp_1', { option: 'approve', reason: undefined });
    expect(result).toMatchObject({ decision: 'approve', status: 'Executed', proposal: { id: 'prp_1' } });
    await decideApproval({ kind: 'proposal', conversationId: null, proposalId: 'prp_1' }, 'deny', { comment: ' not now ' });
    expect(api.answerInboxItem).toHaveBeenLastCalledWith('prp_1', { option: 'deny', reason: 'not now' });
    await decideApproval({ kind: 'proposal', conversationId: null, proposalId: 'prp_1' }, 'approve', { allow: { expiresUtc: null } });
    expect(api.answerInboxItem).toHaveBeenLastCalledWith('prp_1', { option: 'approve_and_allow', reason: undefined, confirm: true, expiresUtc: null });
    expect(api.approveProposal).not.toHaveBeenCalled();

    await decideApproval({ kind: 'cli_permission', requestId: 'cpr_1' }, 'approve');
    expect(api.decideCliPermissionRequest).toHaveBeenLastCalledWith('cpr_1', { decision: 'AllowOnce' });
    await decideApproval({ kind: 'cli_permission', requestId: 'cpr_1' }, 'approve', { remember: { pattern: ' Bash(git push:*) ', scope: 'Vessel' } });
    expect(api.decideCliPermissionRequest).toHaveBeenLastCalledWith('cpr_1', { decision: 'AllowAndRemember', rulePattern: 'Bash(git push:*)', ruleScope: 'Vessel' });
    await decideApproval({ kind: 'cli_permission', requestId: 'cpr_1' }, 'approve', { forConversation: true });
    expect(api.decideCliPermissionRequest).toHaveBeenLastCalledWith('cpr_1', { decision: 'AllowForConversation' });
    await decideApproval({ kind: 'cli_permission', requestId: 'cpr_1' }, 'deny', { comment: '  no  ' });
    expect(api.decideCliPermissionRequest).toHaveBeenLastCalledWith('cpr_1', { decision: 'Deny', message: 'no' });
    await decideApproval({ kind: 'cli_permission', requestId: 'cpr_1' }, 'deny');
    expect(api.decideCliPermissionRequest).toHaveBeenLastCalledWith('cpr_1', { decision: 'Deny' });

    await decideApproval({ kind: 'review', missionId: 'msn_7' }, 'approve');
    expect(api.approveMissionReview).toHaveBeenLastCalledWith('msn_7', { comment: undefined });
    await decideApproval({ kind: 'review', missionId: 'msn_7' }, 'approve', { comment: 'tighten tests', reviewVariant: 'conditional' });
    expect(api.approveMissionReview).toHaveBeenLastCalledWith('msn_7', { comment: 'tighten tests', conditional: true });
    await decideApproval({ kind: 'review', missionId: 'msn_7' }, 'deny', { comment: 'redo', reviewVariant: 'RetryStage' });
    expect(api.denyMissionReview).toHaveBeenLastCalledWith('msn_7', { comment: 'redo', action: 'RetryStage' });
    await decideApproval({ kind: 'review', missionId: 'msn_7' }, 'deny');
    expect(api.denyMissionReview).toHaveBeenLastCalledWith('msn_7', { comment: undefined, action: 'FailPipeline' });

    await decideApproval({ kind: 'deployment_approval', deploymentId: 'dpl_1' }, 'approve');
    expect(api.approveDeployment).toHaveBeenLastCalledWith('dpl_1', undefined);
    await decideApproval({ kind: 'deployment_approval', deploymentId: 'dpl_1' }, 'deny', { comment: 'freeze' });
    expect(api.denyDeployment).toHaveBeenLastCalledWith('dpl_1', 'freeze');
  });

  it('propagates server errors to the caller', async () => {
    api.approveDeployment.mockRejectedValue(new client.ApiError('Deployment is not pending approval.', 409, null));
    await expect(decideApproval({ kind: 'deployment_approval', deploymentId: 'dpl_1' }, 'approve')).rejects.toMatchObject({ status: 409 });
  });

  it('offers and runs the intervention for failures and stalls', async () => {
    expect(interventionFor(LANDING_ITEM)).toEqual({ kind: 'retry_landing', missionId: 'msn_2' });
    expect(interventionFor(item({}))).toEqual({ kind: 'restart_mission', missionId: 'msn_1' });
    // A model scorecard alert is advisory: no approval target and no one-tap fix; the item links to Needs You.
    expect(interventionFor({ kind: 'model_alert', entityId: 'mal_1' })).toBeNull();
    expect(interventionFor(STALLED_ITEM)).toEqual({ kind: 'stop_captain', captainId: 'cpt_1' });
    expect(interventionFor(item({ kind: 'merge_failed' }))).toBeNull();
    await runIntervention({ kind: 'retry_landing', missionId: 'msn_2' });
    expect(api.retryMissionLanding).toHaveBeenCalledWith('msn_2');
    await runIntervention({ kind: 'restart_mission', missionId: 'msn_1' });
    expect(api.restartMission).toHaveBeenCalledWith('msn_1');
    await runIntervention({ kind: 'stop_captain', captainId: 'cpt_1' });
    expect(api.stopCaptain).toHaveBeenCalledWith('cpt_1');
  });

  it('keys targets stably', () => {
    expect(approvalTargetKey({ kind: 'review', missionId: 'msn_1' })).toBe('review:msn_1');
  });
});

describe('approval toasts', () => {
  it('the first load raises none; later only new approval items raise one, except the open conversation', () => {
    expect(newApprovalItems(null, [REVIEW_ITEM], null)).toEqual([]);
    const seen = new Set([approvalKey(REVIEW_ITEM)]);
    expect(newApprovalItems(seen, [REVIEW_ITEM, DEPLOY_ITEM, LANDING_ITEM], null)).toEqual([DEPLOY_ITEM]);
    expect(newApprovalItems(seen, [ASK_ITEM], 'thr_1')).toEqual([]);
    expect(newApprovalItems(seen, [ASK_ITEM], 'thr_2')).toEqual([ASK_ITEM]);
    expect(newApprovalItems(seen, [CLI_ITEM], 'thr_9')).toEqual([]);
  });
});

let sockets: FakeSocket[] = [];
let notifications: NotificationState | null = null;
function Probe() {
  notifications = useNotifications();
  return null;
}

function Providers({ children }: { children: ReactNode }) {
  const { sockets: list, factory } = socketFactory();
  sockets = list;
  return (
    <ThemeProvider>
      <AuthProvider>
        <LocaleProvider serverUrl={null} bundledCatalog={() => ({ defaultLocale: 'en', supportedLocales: [], locales: {} })}>
          <SocketProvider serverUrl="http://h:1" token="tok" factory={factory}>
            <NotificationProvider>
              <ApprovalsProvider enabled><Probe />{children}</ApprovalsProvider>
            </NotificationProvider>
          </SocketProvider>
        </LocaleProvider>
      </AuthProvider>
    </ThemeProvider>
  );
}

const ROUTES = {
  _layout: () => <Providers><Slot /></Providers>,
  '(approvals)/_layout': ApprovalsLayout,
  '(approvals)/approvals': ApprovalsRoute,
  '(approvals)/inbox': InboxRoute,
  '(ask)/conversations/[conversationId]': () => <Text>Conversation screen</Text>,
  '(work)/missions/[id]': () => <Text>Mission screen</Text>,
};

async function renderApprovals(url = '/inbox') {
  const result = renderRouter(ROUTES, { initialUrl: url });
  await result;
  await act(async () => { sockets[0]?.open(); });
  await act(async () => { await Promise.resolve(); });
  return { getPathname: () => result.getPathname() };
}

describe('approvals center', () => {
  beforeEach(async () => {
    await AsyncStorage.clear();
    jest.clearAllMocks();
    setOpenAskThread(null);
    Object.defineProperty(AppState, 'currentState', { get: () => 'active', configurable: true });
  });

  it('says that the inbox loads, then that it could not be read, and Retry reads it', async () => {
    let fail: (reason: Error) => void = () => undefined;
    api.getInbox.mockReturnValue(new Promise((_resolve, reject) => { fail = reject; }) as never);
    await renderApprovals();
    expect(screen.getByText('Loading...')).toBeTruthy();
    expect(screen.queryByText('You are all caught up.')).toBeNull();
    await act(async () => { fail(new Error('No route to host')); });
    await waitFor(() => expect(screen.getByText('Failed to load inbox.')).toBeTruthy());
    expect(screen.getByText('No route to host')).toBeTruthy();
    expect(screen.queryByText('You are all caught up.')).toBeNull();
    api.getInbox.mockResolvedValue([LANDING_ITEM]);
    await act(async () => { await fireEvent.press(screen.getByText('Retry')); });
    await waitFor(() => expect(screen.getByText(/Landing failed: Fix login/)).toBeTruthy());
    // A later read that fails keeps the list and says that it is old.
    api.getInbox.mockRejectedValue(new Error('No route to host'));
    await act(async () => { sockets[0].message({ type: 'proposal.changed', data: {} }); });
    await waitFor(() => expect(screen.getByTestId('inbox-stale-retry')).toBeTruthy());
    expect(screen.getByText(/Landing failed: Fix login/)).toBeTruthy();
  });

  it('is all caught up when nothing waits', async () => {
    api.getInbox.mockResolvedValue([]);
    await renderApprovals();
    await waitFor(() => expect(screen.getByText('You are all caught up.')).toBeTruthy());
  });

  it('lists what was put aside and brings it back', async () => {
    api.getInbox.mockResolvedValue([]);
    api.getSnoozedInbox.mockResolvedValueOnce([{ ...LANDING_ITEM, id: 'msn_2' }]);
    await renderApprovals();
    await act(async () => { await fireEvent.press(await screen.findByText('Put aside (1)')); });
    expect(screen.getByText(/Landing failed: Fix login/)).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('bring-back-msn_2')); });
    expect(api.snoozeInboxItem).toHaveBeenCalledWith('msn_2', 0);
    await waitFor(() => expect(screen.queryByTestId('inbox-aside')).toBeNull());
  });

  it('offers every option an item declares: a closed pull request also cancels its mission, after a question', async () => {
    api.getInbox.mockResolvedValue([{ ...LANDING_ITEM, id: 'msn_2', entityName: 'Fix login', options: ['retry_landing', 'cancel'] }]);
    api.answerInboxItem.mockResolvedValue({} as never);
    await renderApprovals('/inbox');
    await waitFor(() => expect(screen.getByTestId('intervention-cancel-msn_2')).toBeTruthy());
    expect(screen.getByTestId('intervention-run-msn_2')).toBeTruthy();
    expect(screen.queryByTestId('intervention-retry_landing-msn_2')).toBeNull();
    await act(async () => { await fireEvent.press(screen.getByTestId('intervention-cancel-msn_2')); });
    expect(screen.getByText(/Cancel mission "Fix login"\?/)).toBeTruthy();
    expect(screen.getByText('Keep it')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('intervention-confirm-confirm')); });
    await waitFor(() => expect(api.answerInboxItem).toHaveBeenCalledWith('msn_2', { option: 'cancel' }));
  });

  it('answers a wake that holds a standing order after saying what the answer does', async () => {
    api.getInbox.mockResolvedValue([item({ kind: 'wake_attention', tier: 'Decision', id: 'wak_1', entityId: 'wak_1', title: 'Director needs you' })]);
    api.answerInboxItem.mockResolvedValue({} as never);
    await renderApprovals('/inbox');
    await waitFor(() => expect(screen.getByTestId('intervention-pause-wak_1')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('intervention-resume-wak_1')); });
    expect(screen.getByText('The order goes back to its schedule.')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('intervention-confirm-confirm')); });
    await waitFor(() => expect(api.answerInboxItem).toHaveBeenCalledWith('wak_1', { option: 'resume' }));
  });

  it('groups requests, problems and notices with counts, and filters by what an item wants', async () => {
    api.getInbox.mockResolvedValue([LANDING_ITEM, REVIEW_ITEM, DEPLOY_ITEM, STALLED_ITEM, item({ kind: 'voyage_finished', tier: 'Notice', entityId: 'vyg_1', title: 'Voyage finished' })]);
    await renderApprovals('/inbox');
    await waitFor(() => expect(screen.getByText('Waiting for your approval (2)')).toBeTruthy());
    expect(screen.getByText('Needs intervention (2)')).toBeTruthy();
    expect(screen.getByText('Good to know (1)')).toBeTruthy();
    expect(screen.getByText('Deploy to production: Release 2.3')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('inbox-show-problems'));
    expect(screen.queryByText(/Waiting for your approval/)).toBeNull();
    expect(screen.getByText('Needs intervention (2)')).toBeTruthy();
  });

  it('the old /approvals address opens Needs You with only the requests', async () => {
    api.getInbox.mockResolvedValue([LANDING_ITEM, REVIEW_ITEM]);
    const { getPathname } = await renderApprovals('/approvals');
    await waitFor(() => expect(getPathname()).toBe('/inbox'));
    await waitFor(() => expect(screen.getByText('Waiting for your approval (1)')).toBeTruthy());
    expect(screen.queryByText(/Needs intervention/)).toBeNull();
  });

  it('filters by the executive that asks', async () => {
    api.getInbox.mockResolvedValue([{ ...ASK_ITEM, id: 'prp_1', executiveId: 'emp_1' }, { ...CLI_ITEM, id: 'cpr_1', executiveId: 'emp_2' }]);
    api.getInboxItem.mockRejectedValue(new client.ApiError('gone', 404, null));
    await renderApprovals('/inbox?executive=emp_2');
    await waitFor(() => expect(screen.getByText('Waiting for your approval (1)')).toBeTruthy());
    expect(screen.getByTestId('cli-allow-cpr_1')).toBeTruthy();
  });

  it('a proposal says who asks, what it recommends, what is missing and why you, and can be approved in place', async () => {
    api.getInbox.mockResolvedValue([ASK_ITEM]);
    api.getInboxItem.mockResolvedValue({
      ...ASK_ITEM, options: [{ name: 'approve' }, { name: 'deny' }, { name: 'approve_and_allow' }],
      proposal: {
        id: 'prp_1', conversationId: 'thr_1', toolName: 'dispatch', argumentsText: '{"vesselId":"vsl_1"}', argumentsBasis: '0A1B2C3D4E5F6071', source: 'Captain', status: 'Pending', summaryText: 'Dispatch 1 mission',
        reasonText: 'The login bug blocks the release.', reason: 'MissingAuthority', missingKind: 'Dispatch', employeeId: 'emp_1',
        approvers: [{ userId: 'usr_1', because: 'Owner of Armada' }],
        standingAllow: { employeeId: 'emp_1', employeeName: 'Armada', kind: 'Dispatch', kindText: 'Dispatch', scopes: [{ kind: 'Vessel', value: 'vsl_1' }], approvedBefore: 3, deniedBefore: 0 },
      },
    } as never);
    api.answerInboxItem.mockResolvedValue({ proposal: { id: 'prp_1', conversationId: 'thr_1', toolName: 'dispatch', source: 'Captain', status: 'Executed' } } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('proposal-approve-prp_1')).toBeTruthy());
    expect(screen.getByText(/"vesselId": "vsl_1"/)).toBeTruthy();
    api.getInbox.mockResolvedValue([]);
    expect(screen.getByText('Armada asks for your approval')).toBeTruthy();
    expect(screen.getByTestId('proposal-reason-prp_1')).toHaveTextContent(/The login bug blocks the release/);
    expect(screen.getByTestId('proposal-missing-prp_1')).toBeTruthy();
    expect(screen.getByTestId('proposal-allow-prp_1')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('proposal-approve-prp_1')); });
    // The approval runs only the arguments the card showed.
    expect(api.answerInboxItem).toHaveBeenCalledWith('prp_1', { option: 'approve', reason: undefined, argumentsBasis: '0A1B2C3D4E5F6071' });
    await waitFor(() => expect(screen.getByTestId('inbox-answers')).toHaveTextContent(/Sent/));
    await waitFor(() => expect(screen.getByText('You are all caught up.')).toBeTruthy());
  });

  it('names the place a permission does not reach from what the server sent, with no lookup of its own', async () => {
    api.getInbox.mockResolvedValue([ASK_ITEM]);
    api.getInboxItem.mockResolvedValue({
      ...ASK_ITEM, options: [{ name: 'approve' }, { name: 'deny' }],
      proposal: {
        id: 'prp_1', conversationId: 'thr_1', toolName: 'dispatch', argumentsText: '{"vesselId":"vsl_1"}', source: 'Captain', status: 'Pending', summaryText: 'Dispatch 1 mission',
        reason: 'OutOfScope', missingKind: 'Dispatch', employeeId: 'emp_1', missingPlace: [{ kind: 'Vessel', value: 'vsl_1', name: 'storefront' }],
      },
    } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('proposal-missing-prp_1')).toHaveTextContent(/Its permission "Start work" does not reach Vessel: storefront\./));
  });

  it.each([['Partner Co', true], [null, false]])('marks a proposal with the peer whose task waits for it (%s)', async (waitingPeerName, marked) => {
    api.getInbox.mockResolvedValue([ASK_ITEM]);
    api.getInboxItem.mockResolvedValue({
      ...ASK_ITEM, options: [{ name: 'approve' }, { name: 'deny' }], waitingPeerName,
      proposal: { id: 'prp_1', conversationId: 'thr_1', toolName: 'dispatch', argumentsText: '{}', source: 'Captain', status: 'Pending', summaryText: 'Dispatch 1 mission', employeeId: 'emp_1', approvers: [] },
    } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('proposal-approve-prp_1')).toBeTruthy());
    if (marked) expect(screen.getByTestId('proposal-peer-prp_1')).toHaveTextContent(/Who is waitingPartner Co, an agent from outside/);
    else expect(screen.queryByTestId('proposal-peer-prp_1')).toBeNull();
  });

  it('a hire request shows who would be hired and under whom, is approved in place, and opens on desktop to edit (AG-3.25)', async () => {
    const hire = { name: 'Engineering Director', title: 'Director', duties: ['Manage'], parentEmployeeId: 'emp_1', templateId: 'etp_director', instructions: 'Lead the engineers.', authority: [{ kind: 'Hire' }] };
    const HIRE_ITEM = item({ kind: 'proposal', title: 'Hire Engineering Director', entityType: 'proposal', entityId: 'prp_h', href: '/conversations/thr_1' });
    api.getInbox.mockResolvedValue([HIRE_ITEM]);
    api.getInboxItem.mockResolvedValue({
      ...HIRE_ITEM, options: [{ name: 'approve' }, { name: 'deny' }],
      proposal: { id: 'prp_h', conversationId: 'thr_1', toolName: 'hire_employee', argumentsText: JSON.stringify(hire), source: 'Captain', status: 'Pending', summaryText: 'Hire Engineering Director', employeeId: 'emp_1', approvers: [] },
    } as never);
    api.getHireRequest.mockResolvedValue({ id: 'prp_h', hire: { ...hire, title: 'Director of Engineering' } } as never);
    api.getEmployee.mockResolvedValue({ id: 'emp_1', name: 'VP of Product' } as never);
    clearNames();
    api.answerInboxItem.mockResolvedValue({ proposal: { id: 'prp_h', conversationId: 'thr_1', toolName: 'hire_employee', source: 'Captain', status: 'Executed' } } as never);
    const realUseAuth = auth.useAuth;
    const useAuth = jest.spyOn(auth, 'useAuth').mockImplementation(() => ({ ...realUseAuth(), activeProfile: { id: 'p1', name: 'Home', url: 'https://armada.example' } as never }));
    const open = jest.spyOn(Linking, 'openURL').mockResolvedValue(true);
    try {
      await renderApprovals();
      const card = await screen.findByTestId('hire-request-prp_h');
      await waitFor(() => expect(card).toHaveTextContent(/Engineering Director, Director of Engineering/));
      await waitFor(() => expect(card).toHaveTextContent(/Reports toVP of Product/));
      expect(api.getHireRequest).toHaveBeenCalledWith('prp_h');
      await fireEvent.press(screen.getByTestId('organization-request-desktop-prp_h'));
      expect(open).toHaveBeenCalledWith('https://armada.example/dashboard/inbox');
      await act(async () => { await fireEvent.press(screen.getByTestId('proposal-approve-prp_h')); });
      expect(api.answerInboxItem).toHaveBeenCalledWith('prp_h', { option: 'approve', reason: undefined });
    } finally {
      useAuth.mockRestore();
      open.mockRestore();
    }
  });

  it('a retune request shows the diff and whether each finding it cites has happened again, and can be denied (AG-3.25)', async () => {
    const args = { employeeId: 'emp_3', additionalInstructions: 'Fail a review that adds no tests.', reason: 'Reviews keep missing tests.', evidence: ['fnd_1', 'fnd_2'] };
    const RETUNE_ITEM = item({ kind: 'proposal', title: 'Retune Judge', entityType: 'proposal', entityId: 'prp_r', href: '/conversations/thr_1' });
    api.getInbox.mockResolvedValue([RETUNE_ITEM]);
    api.getInboxItem.mockResolvedValue({
      ...RETUNE_ITEM, options: [{ name: 'approve' }, { name: 'deny' }],
      proposal: { id: 'prp_r', conversationId: 'thr_1', toolName: 'retune_employee', argumentsText: JSON.stringify(args), source: 'Captain', status: 'Pending', summaryText: 'Retune Judge', employeeId: 'emp_1', approvers: [] },
    } as never);
    api.previewRetune.mockResolvedValue({
      employeeId: 'emp_3', employeeName: 'Judge', classes: ['Instructions'], origin: 'SelfInitiated', lockedFields: [], matchesRevision: null, effect: 'BecomesRequest',
      allowed: false, needsApproval: true, refusals: [], projectProfileId: null, explanation: '',
      changes: [{ field: 'AdditionalInstructions', class: 'Instructions', before: null, after: 'Fail a review that adds no tests.' }],
      evidence: [
        { id: 'fnd_1', kind: 'Finding', found: true, concernsEmployee: true, recurred: true, detail: null },
        { id: 'fnd_2', kind: 'Finding', found: true, concernsEmployee: true, recurred: false, detail: null },
      ],
    } as never);
    api.answerInboxItem.mockResolvedValue({ proposal: { id: 'prp_r', conversationId: 'thr_1', toolName: 'retune_employee', source: 'Captain', status: 'Rejected' } } as never);
    await renderApprovals();
    const card = await screen.findByTestId('retune-request-prp_r');
    await waitFor(() => expect(screen.getByTestId('retune-request-diff-prp_r')).toHaveTextContent(/\+ Fail a review that adds no tests\./));
    expect(api.previewRetune).toHaveBeenCalledWith('emp_3', { additionalInstructions: 'Fail a review that adds no tests.', reason: 'Reviews keep missing tests.', evidence: ['fnd_1', 'fnd_2'] });
    expect(card).toHaveTextContent(/Judge/);
    expect(card).toHaveTextContent(/Reviews keep missing tests\./);
    expect(screen.getByTestId('retune-request-evidence-prp_r')).toHaveTextContent(/fnd_1: has happened again since.*fnd_2: has not happened again since/);
    await fireEvent.press(screen.getByTestId('proposal-deny-prp_r'));
    await act(async () => { await fireEvent.press(await screen.findByTestId('deny-confirm')); });
    expect(api.answerInboxItem).toHaveBeenCalledWith('prp_r', expect.objectContaining({ option: 'deny' }));
  });

  it('tells hire and retune requests from other proposals and reads their arguments', () => {
    expect(organizationRequestKind('hire_employee')).toBe('hire');
    expect(organizationRequestKind('retune_employee')).toBe('retune');
    expect(organizationRequestKind('dispatch')).toBeNull();
    expect(hireOf('{"name":"Ada"}')).toEqual({ name: 'Ada' });
    expect(hireOf('not json')).toBeNull();
    expect(retuneOf('{"reason":"x"}')).toBeNull();
    expect(retuneOf('{"employeeId":"emp_1","duties":["Test"]}')).toEqual({ employeeId: 'emp_1', request: { duties: ['Test'] } });
    expect(orderedChanges([{ field: 'Duties', class: 'Duties', before: null, after: null }, { field: 'Prompt', class: 'Instructions', before: null, after: null }]).map((c) => c.field)).toEqual(['Prompt', 'Duties']);
  });

  it('a proposal that another person answers names who can, and does not ask for your approval', async () => {
    api.getInbox.mockResolvedValue([ASK_ITEM]);
    api.getInboxItem.mockResolvedValue({
      ...ASK_ITEM, options: [{ name: 'approve' }, { name: 'deny' }],
      proposal: {
        id: 'prp_1', conversationId: 'thr_1', toolName: 'dispatch', source: 'Captain', status: 'Pending', summaryText: 'Dispatch 1 mission', employeeId: 'emp_1',
        approvers: [{ kind: 'Person', id: 'usr_9', name: 'owner@armada', because: 'Owner of Armada' }],
      },
    } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('proposal-who-prp_1')).toHaveTextContent(/owner@armada/));
    expect(screen.queryByText('Armada asks for your approval')).toBeNull();
    expect(screen.getAllByText('Approval needed').length).toBeGreaterThan(0);
  });

  it('a weak connection never leaves the answer in doubt: it is checked again and shown as sent', async () => {
    api.getInbox.mockResolvedValue([REVIEW_ITEM]);
    api.denyMissionReview.mockRejectedValue(new client.NetworkError('Network request failed', null));
    // Not signed in here, so the answer is ours when the mission names nobody else.
    api.getMission.mockResolvedValue({ id: 'msn_7', status: 'Failed', reviewedByUserId: null } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('review-open-msn_7')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('review-open-msn_7')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('review-deny')); });
    await waitFor(() => expect(screen.getByTestId('inbox-answers')).toHaveTextContent(/Sent/));
    expect(screen.getByTestId('inbox-answers')).toHaveTextContent(/Review denied for "Fix login"/);
    expect(api.getMission).toHaveBeenCalledWith('msn_7');
  });

  it('an answer that did not arrive says so and can be sent again', async () => {
    api.getInbox.mockResolvedValue([REVIEW_ITEM]);
    api.denyMissionReview.mockRejectedValueOnce(new client.NetworkError('Network request failed', null)).mockResolvedValueOnce({ id: 'msn_7', status: 'Failed' } as never);
    api.getMission.mockResolvedValue({ id: 'msn_7', status: 'Review' } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('review-open-msn_7')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('review-open-msn_7')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('review-deny')); });
    await waitFor(() => expect(screen.getAllByTestId('decision-failed-msn_7').length).toBeGreaterThan(0));
    await act(async () => { await fireEvent.press(screen.getAllByTestId('decision-retry-msn_7')[0]); });
    await waitFor(() => expect(screen.getAllByTestId('decision-sent-msn_7').length).toBeGreaterThan(0));
    expect(api.denyMissionReview).toHaveBeenCalledTimes(2);
  });

  it('an item answered by somebody else names who answered it', async () => {
    api.getInbox.mockResolvedValue([REVIEW_ITEM]);
    api.getMission.mockResolvedValue({ id: 'msn_7', status: 'Complete', reviewedByUserId: 'usr_2' } as never);
    api.listUsers.mockResolvedValue({ objects: [{ id: 'usr_2', email: 'ann@armada' }] } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('review-open-msn_7')).toBeTruthy());
    api.getInbox.mockResolvedValue([]);
    await act(async () => { sockets[0].message({ type: 'cli_permission.requested', data: {} }); });
    await waitFor(() => expect(screen.getByTestId('inbox-answers')).toHaveTextContent(/ann@armada/));
    expect(screen.getByTestId('decision-elsewhere-msn_7')).toBeTruthy();
  });

  it('a deployment is approved only after the confirmation', async () => {
    api.getInbox.mockResolvedValue([DEPLOY_ITEM]);
    api.approveDeployment.mockResolvedValue({ id: 'dpl_1', status: 'Running' } as never);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('deployment-approve-dpl_1')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('deployment-approve-dpl_1')); });
    expect(screen.getByText('Approve and execute "Deploy to production: Release 2.3"?')).toBeTruthy();
    expect(api.approveDeployment).not.toHaveBeenCalled();
    await act(async () => { await fireEvent.press(screen.getByTestId('deployment-confirm-confirm')); });
    expect(api.approveDeployment).toHaveBeenCalledWith('dpl_1', undefined);
    expect(notifications!.toasts.map((x) => x.message)).toContain('Approved "Deploy to production: Release 2.3".');
  });

  it('a mission review needs feedback for the conditional verdicts', async () => {
    api.getInbox.mockResolvedValue([REVIEW_ITEM]);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('review-open-msn_7')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('review-open-msn_7')); });
    expect(screen.getByTestId('review-conditional')).toBeDisabled();
    expect(screen.getByTestId('review-more-work')).toBeDisabled();
    await act(async () => { await fireEvent.changeText(screen.getByTestId('review-comment'), 'Add a test'); });
    expect(screen.getByTestId('review-more-work')).toBeEnabled();
    await act(async () => { await fireEvent.press(screen.getByTestId('review-more-work')); });
    expect(api.denyMissionReview).toHaveBeenCalledWith('msn_7', { comment: 'Add a test', action: 'RetryStage' });
  });

  it('a CLI permission request is allowed from the center', async () => {
    api.getInbox.mockResolvedValue([CLI_ITEM]);
    api.decideCliPermissionRequest.mockResolvedValue({ ...CLI_ITEM.cliPermission!, status: 'Allowed' });
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('cli-allow-cpr_1')).toBeTruthy());
    expect(screen.getByText('Release')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('cli-allow-cpr_1')); });
    expect(api.decideCliPermissionRequest).toHaveBeenCalledWith('cpr_1', { decision: 'AllowOnce' });
  });

  it('a failed landing is retried after the confirmation', async () => {
    api.getInbox.mockResolvedValue([LANDING_ITEM]);
    await renderApprovals();
    await waitFor(() => expect(screen.getByTestId('intervention-run-msn_2')).toBeTruthy());
    await act(async () => { await fireEvent.press(screen.getByTestId('intervention-run-msn_2')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('intervention-confirm-confirm')); });
    expect(api.retryMissionLanding).toHaveBeenCalledWith('msn_2');
  });

  it('a new approval arriving later raises a toast that opens the center', async () => {
    api.getInbox.mockResolvedValue([]);
    await renderApprovals();
    await waitFor(() => expect(api.getInbox).toHaveBeenCalled());
    api.getInbox.mockResolvedValue([REVIEW_ITEM]);
    await act(async () => { sockets[0].message({ type: 'cli_permission.requested', data: {} }); });
    await waitFor(() => expect(notifications!.toasts.map((x) => x.message)).toContain('Approval needed: Review: Fix login'));
    expect(notifications!.toasts.find((x) => x.message === 'Approval needed: Review: Fix login')?.href).toBe('/inbox');
  });
});
