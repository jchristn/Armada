/** The executive every conversation of these tests is with. */
export const EXECUTIVE = { id: 'emp_1', name: 'Armada', title: 'Chief of staff', status: 'Active', isBuiltIn: true };

/**
 * `jest.mock('armada-ai-client', ...)` factory for the Ask and approvals tests: the W0 mock (real error
 * classes and pure helpers, auth calls as jest.fn) plus every Ask, CLI permission, approval, and list call the
 * Executives and Needs You screens make, each a jest.fn() the test configures.
 *
 *   jest.mock('armada-ai-client', () => require('../test/askFixtures').askClientMockFactory());
 */
export function askClientMockFactory(): Record<string, unknown> {
  const base = (jest.requireActual('./mockClient') as { clientMockFactory: () => Record<string, unknown> }).clientMockFactory();
  const names = [
    'listCaptains', 'getCaptainTools', 'getConversationActions', 'enumerateConversations', 'createConversation', 'getConversation',
    'updateConversation', 'deleteConversation', 'enumerateConversationMessages', 'sendConversationMessage', 'cancelTurn', 'summarizeConversation',
    'markConversationRead', 'runConversationAction', 'approveProposal', 'denyProposal', 'getTrackedWork',
    'setConversationCommandPolicy', 'decideCliPermissionRequest', 'getCliPermissionRequest', 'listVessels', 'listPipelines',
    'enumerateFleetActions', 'approveMissionReview', 'denyMissionReview', 'approveDeployment', 'denyDeployment',
    'retryMissionLanding', 'restartMission', 'stopCaptain',
    'enumerateTrackedWork', 'enumerateTrackedWorkMissions', 'enumerateTrackedWorkTargets', 'enumerateProposals', 'enumerateConversationToolCalls',
    'enumerateConversationTurnToolCalls', 'listCliPermissionRequests',
    'getInboxItem', 'answerInboxItem', 'snoozeInboxItem', 'enumerateFreezes', 'getEmployee', 'getVessel', 'listUsers', 'getMission', 'getDeployment',
    'getConversationFolder', 'createConversationFolder', 'updateConversationFolder', 'deleteConversationFolder', 'moveConversations',
    'answerConversationQuestions', 'dismissConversationQuestions',
    'getHireRequest', 'previewRetune', 'getExecutiveReadiness', 'getSnoozedInbox',
  ];
  const mocks: Record<string, unknown> = {};
  for (const name of names) mocks[name] = jest.fn(async () => undefined);
  mocks.enumerateExecutives = jest.fn(async () => ({ objects: [EXECUTIVE], totalRecords: 1 }));
  mocks.getExecutive = jest.fn(async (id: string) => ({ ...EXECUTIVE, id }));
  mocks.enumerateConversationFolders = jest.fn(async () => ({ objects: [], totalRecords: 0 }));
  return { ...base, ...mocks };
}

/**
 * `jest.mock('@dashboard/lib/askPaging', ...)` factory: the screens read a thread's collections through askPaging (unit
 * tested in the dashboard); these tests describe the composed view directly through the mocked getConversation.
 *
 *   jest.mock('@dashboard/lib/askPaging', () => require('../test/askFixtures').askPagingMockFactory());
 */
export function askPagingMockFactory(): Record<string, unknown> {
  const actual = jest.requireActual('@dashboard/lib/askPaging') as Record<string, unknown>;
  return {
    ...actual,
    loadAskThreadView: (id: string) => (jest.requireMock('armada-ai-client') as { getConversation: (id: string) => unknown }).getConversation(id),
    withToolCalls: async (_threadId: string, messages: unknown) => messages,
    withWorkRows: async (_threadId: string, _workId: string, snapshot: unknown) => snapshot,
    loadToolCalls: async () => [],
  };
}
