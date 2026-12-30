import type { MissionFlowStage, VoyageFlow, VoyageFlowMission } from 'armada-ai-client/types/models';
import { flow, minute, reworkLoop, run, stage, tierUpAndRescue, usage } from './missionFlowFixtures';

/** Voyages for the voyage flow tests. A mission has the id of its first stage; later stages are named after it. */
export function voyageFlow(missions: VoyageFlowMission[], overrides: Partial<VoyageFlow> = {}): VoyageFlow {
  return {
    voyageId: 'vyg_1', title: 'Improve every export', status: 'InProgress', vesselId: 'vsl_1', createdUtc: minute(0), completedUtc: null, request: flow([]).request,
    missions, missionCount: missions.length, truncated: false, generatedUtc: minute(100), ...overrides,
  };
}

export function mission(id: string, stages: MissionFlowStage[], overrides: Partial<VoyageFlowMission> = {}): VoyageFlowMission {
  return { missionId: id, title: `Mission ${id}`, vesselId: 'vsl_1', parentMissionId: null, branchStrategy: 'New', waitForVoyageWorkers: false, stages, ...overrides };
}

type State = 'done' | 'running' | 'pending';

/** A build and its review: both done, the build at work, or neither started. */
export function buildAndReview(id: string, state: State = 'done', after: string | null = null, from = 0): MissionFlowStage[] {
  const at = (value: number) => minute(from + value);
  return [
    stage(id, {
      employeeName: 'Backend Engineer', duty: 'Build', dependsOnMissionId: after, status: state === 'done' ? 'WorkProduced' : state === 'running' ? 'InProgress' : 'Pending',
      startedUtc: state === 'pending' ? null : at(1), completedUtc: state === 'done' ? at(10) : null, commitHash: state === 'done' ? 'abcdef1234567' : null,
      usage: state === 'done' ? usage(1000, 100, 1) : null, diff: state === 'done' ? { files: 3, added: 40, removed: 6 } : null,
    }),
    stage(`${id}-judge`, {
      employeeName: 'Reviewer', duty: 'Judge', dependsOnMissionId: id, status: state === 'done' ? 'Complete' : 'Pending', startedUtc: state === 'done' ? at(12) : null, completedUtc: state === 'done' ? at(18) : null,
      commitHash: state === 'done' ? 'abcdef1234567' : null, verdict: state === 'done' ? 'PASS' : null, findingCount: state === 'done' ? 0 : null, usage: state === 'done' ? usage(500, 50, 0.5) : null,
    }),
  ];
}

/** The stages of a journey of missionFlowFixtures as those of the mission with this id. */
function stagesAs(id: string, stages: MissionFlowStage[]): MissionFlowStage[] {
  const names = new Map(stages.map((one, index) => [one.missionId, index === 0 ? id : `${id}-${one.missionId}`]));
  const name = (value: string | null) => (value ? names.get(value) ?? value : null);
  return stages.map((one) => ({ ...one, missionId: name(one.missionId) ?? id, dependsOnMissionId: name(one.dependsOnMissionId), rescueOfMissionId: name(one.rescueOfMissionId) }));
}

export const oneMission = (): VoyageFlow => voyageFlow([mission('a', buildAndReview('a'))], { status: 'Complete', completedUtc: minute(20) });

/** Three side by side: done, at work, and waiting for a captain. */
export const parallel = (): VoyageFlow => voyageFlow([mission('a', buildAndReview('a')), mission('b', buildAndReview('b', 'running')), mission('c', buildAndReview('c', 'pending'))]);

/** Each after the review of the one before it: done, at work, not started. */
export const chain = (): VoyageFlow => voyageFlow([
  mission('a', buildAndReview('a')),
  mission('b', buildAndReview('b', 'running', 'a-judge', 20), { parentMissionId: 'a', branchStrategy: 'ContinueParent' }),
  mission('c', buildAndReview('c', 'pending', 'b-judge'), { parentMissionId: 'b', branchStrategy: 'ForkFromParent' }),
]);

export const withRework = (rounds = 1): VoyageFlow => voyageFlow([mission('a', stagesAs('a', reworkLoop(rounds).stages)), mission('b', buildAndReview('b'))]);

/** A run handed to a stronger captain, which failed and is being rescued. */
export const withRescue = (): VoyageFlow => voyageFlow([mission('a', stagesAs('a', tierUpAndRescue().stages)), mission('b', buildAndReview('b'))]);

/** A build that failed, so that the server cancelled its review and the mission after it. */
export const withFailure = (): VoyageFlow => {
  const cancelled = { status: 'Cancelled', startedUtc: null, failureKind: 'DependencyFailed', failureReason: 'Blocked by failed dependency a' };
  return voyageFlow([
    mission('a', [
      stage('a', { duty: 'Build', status: 'Failed', failureReason: 'The tests still fail.', failureKind: 'Tests', runs: [run({ startedUtc: minute(1), endedUtc: minute(5), disposition: 'Failed' })] }),
      stage('a-judge', { duty: 'Judge', dependsOnMissionId: 'a', ...cancelled }),
    ]),
    mission('b', [stage('b', { duty: 'Build', dependsOnMissionId: 'a-judge', ...cancelled })]),
    mission('c', buildAndReview('c')),
  ], { status: 'Failed', completedUtc: minute(30) });
};

export const notStarted = (): VoyageFlow => voyageFlow([mission('a', buildAndReview('a', 'pending')), mission('b', buildAndReview('b', 'pending', 'a-judge'))], { status: 'Open' });

/** Two side by side, one of them with a mission after it, and the integration of all of them, received first. */
export const withIntegration = (): VoyageFlow => voyageFlow([
  mission('z', buildAndReview('z', 'pending'), { waitForVoyageWorkers: true }),
  mission('a', buildAndReview('a')), mission('b', buildAndReview('b', 'running')), mission('a2', buildAndReview('a2', 'done', 'a-judge', 20)),
]);

/** A plan and its three slices, of which the first has a slice of its own after it. */
export const planAndSlices = (): VoyageFlow => voyageFlow([
  mission('plan', [stage('plan', { employeeName: 'Architect', duty: 'Plan', status: 'Complete', planMissionCount: 3 })]),
  mission('a', buildAndReview('a', 'done', 'plan')), mission('b', buildAndReview('b', 'running', 'plan')), mission('c', buildAndReview('c', 'pending', 'plan')), mission('a2', buildAndReview('a2', 'running', 'a-judge', 20)),
]);

/** So many missions: every third starts a chain of three, and some were reworked. */
export const large = (count: number): VoyageFlow => voyageFlow(Array.from({ length: count }, (_, index) => {
  const id = `m${index}`;
  const after = index % 3 === 0 ? null : `m${index - 1}`;
  return mission(id, index % 9 === 0 ? stagesAs(id, reworkLoop(2).stages) : buildAndReview(id, 'done', after), { parentMissionId: after, branchStrategy: after ? 'ContinueParent' : 'New' });
}));
