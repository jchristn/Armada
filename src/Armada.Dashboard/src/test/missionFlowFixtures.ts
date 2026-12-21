import type { Duty, Mission, MissionFlow, MissionFlowLink, MissionFlowRun, MissionFlowStage, MissionFlowUsage } from 'armada-ai-client/types/models';

/** Journeys for the flow tests. Minutes count from START. */
export const START = Date.parse('2026-10-08T12:00:00Z');
export const minute = (value: number): string => new Date(START + value * 60000).toISOString();

export function usage(input: number, output: number, amount: number | null = null): MissionFlowUsage {
  return { inputTokens: input, outputTokens: output, cachedTokens: 0, estimated: false, cost: amount === null ? null : { amount, currency: 'USD', basis: 'Reported', partial: false } as MissionFlowUsage['cost'] };
}

export function run(overrides: Partial<MissionFlowRun> = {}): MissionFlowRun {
  return {
    attempt: 1, captainId: 'cpt_1', captainName: 'Ada', runtime: 'ClaudeCode', model: 'opus', disposition: 'Completed', verdict: null, failureReason: null, failureKind: null,
    startedUtc: null, endedUtc: null, usage: null, ...overrides,
  };
}

export function stage(missionId: string, overrides: Partial<MissionFlowStage> = {}): MissionFlowStage {
  const status = overrides.status ?? 'WorkProduced';
  const startedUtc = overrides.startedUtc === undefined ? (status === 'Pending' ? null : minute(1)) : overrides.startedUtc;
  const completedUtc = overrides.completedUtc === undefined ? (['Pending', 'InProgress'].includes(status) ? null : minute(5)) : overrides.completedUtc;
  const base: MissionFlowStage = {
    missionId, title: `[${overrides.employeeName ?? 'Worker'}] Fix the export`, status, employeeId: overrides.employeeName ? `emp_${overrides.employeeName}` : null, employeeName: null, duty: null,
    dependsOnMissionId: null, rescueOfMissionId: null, reworkRound: 0, reworkTieredUp: false, tierUpCount: 0, createdUtc: minute(0), startedUtc, completedUtc, branchName: 'armada/fix', commitHash: null,
    prUrl: null, landingHeld: false, failureReason: null, failureKind: null, blackBoxEntryId: null, runs: [], runCount: 1, usage: null, diff: null, submissionKind: null, submissionSummary: null,
    verdict: null, findingCount: null, planMissionCount: null, artifactCount: 0, ...overrides,
  };
  if (!overrides.runs) base.runs = status === 'Pending' ? [run({ captainId: null, captainName: null, model: null, runtime: null, disposition: null })] : [run({ startedUtc, endedUtc: completedUtc, usage: base.usage, disposition: status === 'InProgress' ? null : 'Completed' })];
  if (overrides.runCount === undefined) base.runCount = base.runs.length;
  return base;
}

export function flow(stages: MissionFlowStage[], overrides: Partial<MissionFlow> = {}): MissionFlow {
  return {
    missionId: stages[0]?.missionId ?? 'msn_1', title: 'Fix the export', voyageId: 'vyg_1', voyageTitle: 'Fix the export', vesselId: 'vsl_1',
    request: { rootKind: 'Person', employeeId: null, employeeName: null, userId: 'usr_1', userName: 'Grace Hopper', lineageId: 'lin_1', brief: 'The export drops the last row. Find out why, fix it and add a test.', briefLength: 68, createdUtc: minute(0) },
    stages, truncated: false, links: [], linkCount: overrides.links?.length ?? 0, generatedUtc: minute(100), ...overrides,
  };
}

export function link(missionId: string, kind: MissionFlowLink['kind'], overrides: Partial<MissionFlowLink> = {}): MissionFlowLink {
  return { missionId, kind, stageMissionId: 'build', title: `Linked ${missionId}`, status: 'Complete', employeeName: null, duty: null, ...overrides };
}

export const singleStage = (): MissionFlow => flow([
  stage('build', { employeeName: 'Backend Engineer', duty: 'Build', status: 'Complete', commitHash: 'abcdef1234567', startedUtc: minute(2), completedUtc: minute(12), usage: usage(120000, 9000, 1.25), diff: { files: 3, added: 40, removed: 6 }, submissionKind: 'Result', submissionSummary: 'Fixed the off by one.' }),
]);

/** Build, review sent back, build again, review passed. */
export const reworkLoop = (rounds = 1): MissionFlow => {
  const stages: MissionFlowStage[] = [];
  let before: string | null = null;
  for (let round = 0; round <= rounds; round++) {
    const at = round * 20;
    const suffix = round === 0 ? '' : String(round);
    stages.push(stage(`build${suffix}`, { employeeName: 'Backend Engineer', duty: 'Build', dependsOnMissionId: before, reworkRound: round, createdUtc: minute(at), startedUtc: minute(at + 1), completedUtc: minute(at + 9), commitHash: `${round}bcdef1234567`, usage: usage(100000, 8000, 1), diff: { files: 3 + round, added: 40, removed: 6 }, submissionKind: 'Result', submissionSummary: `Build ${round}.` }));
    const passed = round === rounds;
    stages.push(stage(`judge${suffix}`, { employeeName: 'Reviewer', duty: 'Judge', dependsOnMissionId: `build${suffix}`, status: passed ? 'Complete' : 'WorkProduced', createdUtc: minute(at), startedUtc: minute(at + 12), completedUtc: minute(at + 18), verdict: passed ? 'PASS' : 'NEEDS_REVISION', findingCount: passed ? 0 : 2, commitHash: passed ? `${round}bcdef1234567` : null, usage: usage(50000, 2000, 0.5), submissionKind: 'Verdict' }));
    before = `judge${suffix}`;
  }
  return flow(stages, { links: [] });
};

const EIGHT: [string, Duty][] = [['Lead Product Manager', 'Plan'], ['Architect', 'Plan'], ['Backend Engineer', 'Build'], ['Frontend Engineer', 'Build'], ['Test Engineer', 'Test'], ['Security Engineer', 'Judge'], ['Senior Reviewer', 'Judge'], ['Release Manager', 'Release']] as [string, Duty][];

/** Eight stages of which the fifth works and the rest wait their turn. */
export const eightStages = (): MissionFlow => flow(EIGHT.map(([employeeName, duty], index) => stage(`s${index}`, {
  employeeName, duty, dependsOnMissionId: index === 0 ? null : `s${index - 1}`, status: index < 4 ? 'WorkProduced' : index === 4 ? 'InProgress' : 'Pending',
  startedUtc: index <= 4 ? minute(index * 20 + 4) : null, completedUtc: index < 4 ? minute(index * 20 + 20) : null, usage: index < 4 ? usage(90000 * (index + 1), 7000) : null,
  planMissionCount: duty === 'Plan' ? 2 : null, commitHash: duty === 'Build' ? `${index}bcdef1234567` : null, diff: duty === 'Build' ? { files: 12, added: 340, removed: 61 } : null,
})), { missionId: 's2', links: [link('p1', 'Parent', { title: 'Improve every export', stageMissionId: 's0' }), link('c1', 'Child', { stageMissionId: 's3', title: 'Write the release note', status: 'InProgress' })] });

/** A run that was tiered up, then failed, then rescued by a person's incident. */
export const tierUpAndRescue = (): MissionFlow => flow([
  stage('build', {
    employeeName: 'Backend Engineer', duty: 'Build', status: 'Failed', tierUpCount: 1, failureReason: 'The tests still fail.', failureKind: 'Tests', blackBoxEntryId: 'bbx_1', completedUtc: minute(30), usage: usage(40000, 4000),
    runs: [run({ startedUtc: minute(1), endedUtc: minute(10), disposition: 'TieredUp', model: 'haiku', usage: usage(10000, 1000) }), run({ attempt: 2, captainName: 'Lin', startedUtc: minute(12), endedUtc: minute(30), disposition: 'Failed', usage: usage(30000, 3000) })],
  }),
  stage('rescue', { employeeName: 'Site Reliability Engineer', duty: 'Build', rescueOfMissionId: 'build', status: 'InProgress', createdUtc: minute(40), startedUtc: minute(42), completedUtc: null }),
]);

export function missionOf(from: MissionFlowStage, overrides: Partial<Mission> = {}): Mission {
  return {
    id: from.missionId, title: from.title, description: `Full brief of ${from.missionId}`, status: from.status, employeeId: from.employeeId, employeeName: from.employeeName, duty: from.duty, voyageId: 'vyg_1', vesselId: 'vsl_1',
    createdUtc: from.createdUtc, startedUtc: from.startedUtc, completedUtc: from.completedUtc, lastUpdateUtc: minute(100), branchName: from.branchName, commitHash: from.commitHash, prUrl: from.prUrl,
    captainId: 'cpt_1', failureReason: from.failureReason, playbookSnapshots: [], ...overrides,
  } as unknown as Mission;
}
