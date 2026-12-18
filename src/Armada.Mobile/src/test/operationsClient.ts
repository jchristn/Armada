/**
 * Client mock for the Operations screens (W2): the foundation mock plus every call those screens make as a
 * jest.fn() (each test sets the results it needs).
 *
 *   jest.mock('armada-ai-client', () => require('../test/operationsClient').operationsClientMockFactory());
 */
const OPERATIONS_CALLS = [
  'authorizeCaptainSelectionRecovery', 'getCaptainSelection', 'getCaptainSelectionHistory', 'getCaptainSelectionDecision', 'getCaptainSelectionCandidates', 'previewCaptainSelection',
  'getStatus', 'getHealth', 'getDoctor', 'getSettings',
  'getVoyageTree', 'getVoyageBlockers', 'getMissionWaits', 'getVesselConcurrency',
  'listMissions', 'listMissionSummaries', 'getMission', 'getMissionHistory', 'getTokenUsage', 'getMissionLandingPreview',
  'getMissionAttempts', 'listMissionSubmissions', 'listModelProfiles', 'getModelProfile',
  'getMissionGitHubPullRequest', 'enumerateMissionPullRequestReviews', 'enumerateMissionPullRequestChecks', 'createMission', 'updateMission', 'deleteMission', 'purgeMission', 'dispatchMission',
  'restartMission', 'retryMissionLanding', 'transitionMission', 'approveMissionReview', 'denyMissionReview',
  'getMissionDiff', 'getMissionLog', 'getMissionInstructions', 'getEntity',
  'listVoyages', 'getVoyage', 'getVoyageStatus', 'enumerateVoyageProgress', 'createVoyage', 'cancelVoyage', 'purgeVoyage',
  'listMergeQueue', 'getMergeEntry', 'enqueueMerge', 'deleteMergeEntry', 'processMergeEntry', 'processAllMergeQueue', 'cancelMergeEntry',
  'listDocks', 'getDock', 'deleteDock',
  'listSignals', 'getSignal', 'sendSignal', 'markSignalRead', 'deleteSignalsBatch',
  'listEvents', 'getEvent', 'deleteEventsBatch',
  'listVessels', 'getVessel', 'listCaptains', 'getCaptain', 'listFleets', 'getFleet',
  'enumerateFleetActionRuns', 'getVesselHealthSummary', 'enumerateVesselHealth',
  'listPipelines', 'listPlaybooks', 'enumerateEmployees', 'listUsers',
];

/**
 * Black box calls the mission and voyage screens make. They answer 404 BlackBoxNotFound by default (the subject has
 * no entry), so suites that do not test the black box see the plain failure reason.
 */
const BLACKBOX_CALLS = [
  'getMissionBlackBox', 'getVoyageBlackBox', 'getBlackBox', 'getBlackBoxBrief', 'listBlackBox', 'runBlackBoxRecovery',
  'resolveBlackBox', 'addBlackBoxNote',
];

export function operationsClientMockFactory(): Record<string, unknown> {
  const base = (jest.requireActual('./mockClient') as { clientMockFactory: () => Record<string, unknown> }).clientMockFactory();
  const actual = jest.requireActual('armada-ai-client') as Record<string, unknown>;
  const calls: Record<string, unknown> = {};
  for (const name of OPERATIONS_CALLS) {
    if (typeof actual[name] !== 'function') throw new Error(`operationsClient: ${name} is not a client export`);
    calls[name] = jest.fn(async () => { throw new Error(`${name} not mocked`); });
  }
  const ApiError = actual.ApiError as new (message: string, status: number, data: unknown) => Error;
  for (const name of BLACKBOX_CALLS) {
    if (typeof actual[name] !== 'function') throw new Error(`operationsClient: ${name} is not a client export`);
    calls[name] = jest.fn(async () => { throw new ApiError('No black box entry.', 404, { code: 'BlackBoxNotFound' }); });
  }
  calls.getCaptainSelection = jest.fn(async (missionId: string) => ({ missionId, currentMode: 'Observe', currentStrategy: 'FirstAvailable', historyAvailable: false, currentAttempt: null, latestDecision: null }));
  return { ...base, ...calls };
}

/** The first page of an enumeration for list mocks: it carries a token when more rows exist than one page holds. */
export function page<T>(objects: T[], totalRecords = objects.length, pageSize = 25) {
  return { success: true, totalRecords, objects, totalMs: 1, continuationToken: totalRecords > pageSize ? 'page_2' : null };
}
