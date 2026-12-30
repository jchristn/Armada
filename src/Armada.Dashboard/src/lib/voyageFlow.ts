import type { MissionFlow, VoyageFlow, VoyageFlowMission } from 'armada-ai-client/types/models';
import type { FlowEdge, FlowGraph, FlowNode, FlowOutcome, FlowOutcomeState, FlowStats, FlowTone } from './missionFlow';
import { FLOW_OUTCOME_TEXT, OUTCOME_TONE, buildFlowGraph, finalStage, flowOutcome, flowStats, flowTimeline } from './missionFlow';

/**
 * A voyage (GET /api/v1/voyages/{id}/flow) as a picture: who asked, one group per logical mission with its steps as in the
 * flow of that mission, and the result. No React and no DOM. Texts are English catalog keys that the view translates.
 */

/** One logical mission of a voyage. */
export interface VoyageLane {
  /** The first stage, which stands for the whole mission. */
  id: string;
  title: string;
  state: FlowOutcomeState;
  tone: FlowTone;
  /** Catalog key of the state in words. */
  status: string;
  /** Why it ended or waits, as written or as a catalog key, or null. */
  reason: string | null;
  /** The lane it starts after, or null. Never leads back to itself. */
  after: string | null;
  integration: boolean;
  /** Catalog key: 'integration', 'continues parent', 'forks from parent', or null. */
  branch: string | null;
  flow: MissionFlow;
  /** Its runs and the arrows between them only: no request, result or links. */
  graph: FlowGraph;
}

export interface VoyageStats {
  total: number;
  done: number;
  running: number;
  failed: number;
  waiting: number;
  cancelled: number;
  /** Time, tokens and cost of every stage together. */
  flow: FlowStats;
  /** Something still works or waits. */
  open: boolean;
}

/** The id of a mission's heading node. */
export const missionNodeId = (missionId: string): string => `mission:${missionId}`;

/** Whether a mission of a voyage is done. An open pull request and work that has not landed still wait. */
export const laneDone = (lane: Pick<VoyageLane, 'state'>): boolean => lane.state === 'landed' || lane.state === 'complete';

const laneActive = (lane: Pick<VoyageLane, 'state'>): boolean => lane.state === 'running';
const laneOver = (lane: Pick<VoyageLane, 'state'>): boolean => laneDone(lane) || lane.state === 'failed' || lane.state === 'cancelled';

const VOYAGE_OVER = new Set(['Complete', 'Failed', 'Cancelled']);

/** A state with its tone and words. A mission at work looks like a run at work. */
const look = (state: FlowOutcomeState): Pick<VoyageLane, 'state' | 'tone' | 'status'> => ({
  state, tone: state === 'running' ? 'running' : OUTCOME_TONE[state], status: FLOW_OUTCOME_TEXT[state],
});

/** What a mission handed on is enough for the next one to start: the server does not wait for the landing. */
const handedOn = (lane: VoyageLane): boolean => laneDone(lane) || lane.state === 'pullRequest' || finalStage(lane.flow.stages)?.status === 'WorkProduced';

function branchOf(mission: VoyageFlowMission): string | null {
  if (mission.waitForVoyageWorkers) return 'integration';
  if (!mission.parentMissionId) return null;
  return mission.branchStrategy === 'ContinueParent' ? 'continues parent' : mission.branchStrategy === 'ForkFromParent' ? 'forks from parent' : null;
}

function laneOf(voyage: VoyageFlow, mission: VoyageFlowMission): VoyageLane {
  const flow: MissionFlow = {
    missionId: mission.missionId, title: mission.title, voyageId: voyage.voyageId, voyageTitle: voyage.title, vesselId: mission.vesselId, request: voyage.request,
    stages: mission.stages, truncated: voyage.truncated, links: [], linkCount: 0, generatedUtc: voyage.generatedUtc,
  };
  const whole = buildFlowGraph(flow);
  const nodes = whole.nodes.filter((node) => node.kind === 'run');
  const ids = new Set(nodes.map((node) => node.id));
  const outcome = refined(flow, whole.outcome, nodes, voyage.status === 'Complete');
  return {
    id: mission.missionId, title: mission.title, ...look(outcome.state), reason: outcome.reason, after: null, integration: mission.waitForVoyageWorkers, branch: branchOf(mission), flow,
    graph: { nodes, edges: whole.edges.filter((edge) => ids.has(edge.from) && ids.has(edge.to)), outcome },
  };
}

/**
 * The outcome of a mission as its heading says it. It runs only while a captain works on it
 * or is starting, which is what counts against the vessel's limit: between two stages, which
 * the flow of the mission calls in progress, it waits. When a stage failed, the server cancels those after it, and then
 * the mission failed and was not cancelled.
 */
function refined(flow: MissionFlow, outcome: FlowOutcome, runs: readonly FlowNode[], voyageDone: boolean): FlowOutcome {
  if (runs.some((node) => node.tone === 'running') || flow.stages.some((stage) => stage.status === 'Assigned')) return { ...outcome, state: 'running', reason: null };
  if (outcome.state === 'running') return { ...outcome, state: 'waiting' };
  // Where nothing lands by itself, a voyage completes with its work produced; then nobody waits for the landing any more.
  if (voyageDone && outcome.stage?.status === 'WorkProduced' && !outcome.stage.landingHeld) return { ...outcome, state: 'complete', reason: null };
  if (outcome.state === 'cancelled' && outcome.stage?.failureKind === 'DependencyFailed') {
    const failed = [...flow.stages].reverse().find((stage) => stage.status === 'Failed' || stage.status === 'LandingFailed');
    if (failed) return { ...outcome, state: 'failed', stage: failed, reason: failed.failureReason };
  }
  return outcome;
}

/** The missions of a voyage: each one, then those that start after it. Integration and what follows it come last. */
export function voyageLanes(voyage: VoyageFlow): VoyageLane[] {
  const lanes = voyage.missions.map((mission) => laneOf(voyage, mission));
  const byId = new Map(lanes.map((lane) => [lane.id, lane]));
  const laneOfStage = new Map(lanes.flatMap((lane) => [[lane.id, lane] as const, ...lane.flow.stages.map((stage) => [stage.missionId, lane] as const)]));
  const leadsTo = (from: VoyageLane, target: VoyageLane): boolean => {
    for (let lane: VoyageLane | undefined = from; lane; lane = lane.after ? byId.get(lane.after) : undefined) if (lane === target) return true;
    return false;
  };
  voyage.missions.forEach((mission, index) => {
    const lane = lanes[index];
    if (lane.integration) return;
    for (const id of [mission.stages[0]?.dependsOnMissionId, mission.parentMissionId]) {
      const before = id ? laneOfStage.get(id) : undefined;
      if (!before || leadsTo(before, lane)) continue;
      lane.after = before.id;
      return;
    }
  });

  const next = new Map<string, VoyageLane[]>();
  for (const lane of lanes) if (lane.after) next.set(lane.after, [...(next.get(lane.after) ?? []), lane]);
  const inOrder = (roots: VoyageLane[]): VoyageLane[] => {
    const ordered: VoyageLane[] = [];
    const open = [...roots].reverse();
    for (let lane = open.pop(); lane; lane = open.pop()) {
      ordered.push(lane);
      open.push(...[...(next.get(lane.id) ?? [])].reverse());
    }
    return ordered;
  };
  const roots = lanes.filter((lane) => !lane.after);
  const workers = inOrder(roots.filter((lane) => !lane.integration));
  const last = inOrder(roots.filter((lane) => lane.integration));

  // A mission alone cannot know that it waits for another one, so its first stage says so here. A cancelled mission does not hold integration back.
  const workersOver = workers.every((lane) => handedOn(lane) || lane.state === 'cancelled');
  for (const lane of lanes) {
    const before = lane.after ? byId.get(lane.after) : undefined;
    const held = lane.integration ? !workersOver : !!before && !handedOn(before);
    const first = lane.flow.stages[0];
    if (!held || first?.status !== 'Pending') continue;
    lane.graph.nodes = lane.graph.nodes.map((node) => (node.stage === first && node.lastRun ? { ...node, tone: 'pending', status: 'Not started' } : node));
  }
  return [...workers, ...last];
}

/** The voyage as one journey, for what shows or counts a journey: the details dialog and the numbers. */
export function voyageAsFlow(voyage: VoyageFlow, description?: string | null): MissionFlow {
  const brief = description || voyage.request.brief || voyage.title;
  const briefLength = !description && voyage.request.brief ? voyage.request.briefLength : brief.length;
  return {
    missionId: voyage.voyageId, title: voyage.title, voyageId: null, voyageTitle: null, vesselId: voyage.vesselId, request: { ...voyage.request, brief, briefLength },
    stages: voyageLanes(voyage).flatMap((lane) => lane.flow.stages), truncated: voyage.truncated, links: [], linkCount: 0, generatedUtc: voyage.generatedUtc,
  };
}

function voyageOutcome(voyage: VoyageFlow, lanes: readonly VoyageLane[]): FlowOutcome {
  const state = (): FlowOutcomeState => {
    if (voyage.status === 'Complete') return lanes.length > 0 && !voyage.truncated && lanes.every((lane) => lane.state === 'landed') ? 'landed' : 'complete';
    if (voyage.status === 'Failed') return 'failed';
    if (voyage.status === 'Cancelled') return 'cancelled';
    // Between two missions, and until the server closes the voyage, it still goes on.
    if (lanes.some((lane) => laneActive(lane) || laneOver(lane))) return 'running';
    return lanes.some((lane) => lane.state !== 'pending') ? 'waiting' : 'pending';
  };
  return { state: state(), stage: null, commit: null, prUrl: null, reason: null, missions: { done: lanes.filter(laneDone).length, total: voyage.missionCount } };
}

/**
 * The whole voyage: the request, every mission as a heading followed by its runs, and the result. The ids in collapsed are
 * those of the lanes; a collapsed mission is its heading only.
 */
export function buildVoyageGraph(voyage: VoyageFlow, lanes: readonly VoyageLane[], collapsed: ReadonlySet<string>): FlowGraph {
  const outcome = voyageOutcome(voyage, lanes);
  const nodes: FlowNode[] = [{ id: 'request', kind: 'request', tone: 'neutral', status: 'Asked for' }];
  const edges: FlowEdge[] = [];
  const between = (from: string, to: string, pending: boolean) => {
    edges.push({ id: `${from}>${to}`, from, to, kind: 'forward', cargo: null, count: null, detail: null, pending, between: true });
  };
  const hasNext = new Set(lanes.map((lane) => lane.after));
  const last = lanesAtEnd(lanes);
  const workers = lanes.filter((lane) => !last.has(lane.id));
  const workerEnds = workers.filter((lane) => !hasNext.has(lane.id)).map((lane) => missionNodeId(lane.id));
  for (const lane of lanes) {
    const id = missionNodeId(lane.id);
    const folded = collapsed.has(lane.id);
    const steps = lane.graph.nodes.filter((node) => node.lastRun);
    nodes.push({ id, kind: 'mission', tone: lane.tone, status: lane.status, mission: { id: lane.id, title: lane.title, collapsed: folded, branch: lane.branch, steps } });
    const before = lane.after ? [missionNodeId(lane.after)] : lane.integration && workerEnds.length > 0 ? workerEnds : ['request'];
    for (const from of before) between(from, id, lane.state === 'pending');
    if (folded) continue;
    nodes.push(...lane.graph.nodes);
    edges.push(...lane.graph.edges);
  }
  nodes.push({ id: 'result', kind: 'result', tone: OUTCOME_TONE[outcome.state], status: FLOW_OUTCOME_TEXT[outcome.state] });
  const ends = last.size > 0 ? lanes.filter((lane) => last.has(lane.id) && !hasNext.has(lane.id)).map((lane) => missionNodeId(lane.id)) : workerEnds;
  for (const from of ends.length > 0 ? ends : ['request']) between(from, 'result', !VOYAGE_OVER.has(voyage.status));
  return { nodes, edges, outcome };
}

/** The ids of the integration missions and of those that follow them. A lane always comes after the one it follows. */
export function lanesAtEnd(lanes: readonly VoyageLane[]): Set<string> {
  const ids = new Set<string>();
  for (const lane of lanes) if (lane.integration || (lane.after && ids.has(lane.after))) ids.add(lane.id);
  return ids;
}

/** The numbers of a voyage. What was not recorded stays null; missions that the answer left out count in the total only. */
export function voyageStats(voyage: VoyageFlow, lanes: readonly VoyageLane[], now: number): VoyageStats {
  const count = (test: (lane: VoyageLane) => boolean) => lanes.filter(test).length;
  const open = !VOYAGE_OVER.has(voyage.status);
  const flow = voyageAsFlow(voyage);
  const timeline = flowTimeline(flow, now);
  const stats = flowStats(flow, timeline);
  const start = Date.parse(voyage.createdUtc);
  const completed = voyage.completedUtc ? Date.parse(voyage.completedUtc) : NaN;
  const end = open ? now : Number.isNaN(completed) ? timeline.end : completed;
  const elapsedMs = Math.max(0, end - (Number.isNaN(start) ? timeline.start : start));
  return {
    total: voyage.missionCount,
    done: count(laneDone),
    running: count(laneActive),
    failed: count((lane) => lane.state === 'failed'),
    waiting: count((lane) => lane.state === 'waiting' || lane.state === 'pullRequest' || lane.state === 'pending'),
    cancelled: count((lane) => lane.state === 'cancelled'),
    flow: {
      ...stats,
      elapsedMs,
      waitingMs: stats.workingMs === null ? null : Math.max(0, elapsedMs - stats.workingMs),
      // Every mission has rounds of its own.
      reworkRounds: lanes.reduce((sum, lane) => sum + Math.max(0, ...lane.flow.stages.map((stage) => stage.reworkRound)), 0),
      // A diff is that of a whole branch and missions can share one, so several do not add up to the size of the change.
      diff: lanes.length === 1 ? stats.diff : null,
    },
    open,
  };
}
