import type { Mission, MissionFlow, MissionFlowLink, MissionFlowRun, MissionFlowStage, UsageCost } from 'armada-ai-client/types/models';
import { baseTitle } from './missionTree';

/**
 * The journey of a mission (GET /api/v1/missions/{id}/flow) as a picture: nodes for who asked, every run of every stage
 * and the result, edges for what was handed over, and the numbers above it. No React and no DOM. Texts are English
 * catalog keys that the view translates. What the server did not record stays null here, never zero.
 */

/** How a node looks. Every tone also has an icon and words, so none is told apart by color alone. */
export type FlowTone = 'done' | 'running' | 'waiting' | 'pending' | 'returned' | 'failed' | 'cancelled' | 'neutral';

/** What an edge carries from one node to the next. */
export type FlowCargo = 'brief' | 'plan' | 'commit' | 'verdict' | 'findings' | 'artifacts' | 'report' | 'result' | 'handoff';

/** Why an edge exists. Everything but forward and link is work that came back or ran again. */
export type FlowEdgeKind = 'forward' | 'rework' | 'retry' | 'tierUp' | 'rescue' | 'link';

/** One mission of a voyage as its heading, or as its only card when it is collapsed. */
export interface FlowMission {
  /** The first stage, which stands for the whole mission. */
  id: string;
  title: string;
  collapsed: boolean;
  /** Catalog key of how it branches from its parent, or that it is the integration mission. */
  branch: string | null;
  /** The latest run of every stage, in order. */
  steps: FlowNode[];
}

export interface FlowNode {
  id: string;
  kind: 'parent' | 'request' | 'run' | 'result' | 'link' | 'more' | 'mission';
  tone: FlowTone;
  /** Catalog key of the status in words. */
  status: string;
  stage?: MissionFlowStage;
  run?: MissionFlowRun;
  /** The last run of its stage carries what the stage handed over. */
  lastRun?: boolean;
  /** Which time the same work was done after a review sent it back: 1 for the first rework. */
  round?: number;
  link?: MissionFlowLink;
  /** Linked missions that a "more" node stands for. */
  moreCount?: number;
  moreKind?: MissionFlowLink['kind'];
  /** Set on a heading in the flow of a voyage. */
  mission?: FlowMission;
}

export interface FlowEdge {
  id: string;
  from: string;
  to: string;
  kind: FlowEdgeKind;
  /** What was handed over, or null when nothing has been yet or the kind of edge says it all. */
  cargo: FlowCargo | null;
  /** How many of it: slices, files, findings or artifacts. Null when the data has none. */
  count: number | null;
  /** A short fact as written: a verdict or a commit. */
  detail: string | null;
  /** The work has not come this far yet. */
  pending: boolean;
  /** For a rework, the run that is done again. */
  again?: string;
  /** From one mission of a voyage to the next: it shows the order, and nothing opens from it. */
  between?: boolean;
}

export interface FlowGraph {
  nodes: FlowNode[];
  edges: FlowEdge[];
  outcome: FlowOutcome;
}

export type FlowOutcomeState = 'landed' | 'complete' | 'pullRequest' | 'waiting' | 'failed' | 'cancelled' | 'running' | 'pending';

/** What became of the work. */
export interface FlowOutcome {
  state: FlowOutcomeState;
  stage: MissionFlowStage | null;
  commit: string | null;
  prUrl: string | null;
  reason: string | null;
  /** In the flow of a voyage: how many of its missions are done. */
  missions?: { done: number; total: number };
}

/** Linked missions of one kind shown one by one before the rest becomes a single node. */
export const MAX_LINK_NODES = 4;

export const FLOW_CARGO_TEXT: Record<FlowCargo, string> = {
  brief: 'Brief', plan: 'Plan|work', commit: 'Commit', verdict: 'Verdict', findings: 'Findings', artifacts: 'Artifacts', report: 'Report', result: 'Result', handoff: 'Handoff',
};

/** Catalog keys for a count, by cargo. */
export const FLOW_COUNT_TEXT: Partial<Record<FlowCargo, string>> = {
  plan: '{count, plural, one {# slice} other {# slices}}',
  commit: '{count, plural, one {# file} other {# files}}',
  verdict: '{count, plural, one {# finding} other {# findings}}',
  findings: '{count, plural, one {# finding} other {# findings}}',
  artifacts: '{count, plural, one {# artifact} other {# artifacts}}',
};

export const FLOW_EDGE_TEXT: Record<Exclude<FlowEdgeKind, 'forward'>, string> = {
  rework: 'Sent back', retry: 'Run again', tierUp: 'Stronger captain', rescue: 'Rescue', link: 'Linked',
};

export const FLOW_OUTCOME_TEXT: Record<FlowOutcomeState, string> = {
  landed: 'Landed', complete: 'Finished', pullRequest: 'Pull request open', waiting: 'Waiting', failed: 'Failed', cancelled: 'Cancelled', running: 'In progress', pending: 'Not started',
};

export const OUTCOME_TONE: Record<FlowOutcomeState, FlowTone> = {
  landed: 'done', complete: 'done', pullRequest: 'waiting', waiting: 'waiting', failed: 'failed', cancelled: 'cancelled', running: 'pending', pending: 'pending',
};

const RUNNING = new Set(['InProgress', 'Verifying', 'Testing']);
/** Statuses in which a mission waits for a person, a captain or another mission. */
const WAITING = new Set(['Pending', 'Assigned', 'Review', 'Blocked', 'WaitingForApproval', 'AwaitingAnswer', 'AwaitingAmendment']);
const ENDED = new Set(['Complete', 'WorkProduced', 'PullRequestOpen', 'Failed', 'LandingFailed', 'Cancelled']);

/** Catalog keys of the mission statuses, where the status itself is not the word. */
export const STATUS_WORDS: Record<string, string> = {
  InProgress: 'Working', WorkProduced: 'Work produced', PullRequestOpen: 'Pull request open', Complete: 'Complete', LandingFailed: 'Landing failed',
  Assigned: 'Starting', WaitingForApproval: 'Waiting for approval', AwaitingAnswer: 'Waiting for an answer', AwaitingAmendment: 'Waiting for a new plan', Review: 'Waiting for review',
};

/** Catalog keys of how a run ended. */
export const DISPOSITION_WORDS: Record<string, string> = {
  TieredUp: 'Handed to a stronger captain', Relaunched: 'Started again', OutputRepair: 'Output sent back', Interrupted: 'Interrupted', Failed: 'Failed', Cancelled: 'Cancelled', Completed: 'Complete', Pending: 'Ended',
};

/** The id of a run's node. Run numbers never change, so a selection survives a reload. */
export const runNodeId = (missionId: string, attempt: number): string => `run:${missionId}:${attempt}`;

export const isBuildLike = (stage: MissionFlowStage): boolean => stage.duty === 'Build' || (!stage.duty && !stage.employeeName);

function upstreamOf(stage: MissionFlowStage, byId: Map<string, MissionFlowStage>): MissionFlowStage | undefined {
  return (stage.rescueOfMissionId && byId.get(stage.rescueOfMissionId)) || (stage.dependsOnMissionId ? byId.get(stage.dependsOnMissionId) : undefined);
}

/** Whether a stage has ended; one that is not there does not hold anything back. */
export const stageEnded = (stage: MissionFlowStage | undefined): boolean => !stage || ENDED.has(stage.status);

/** The stage that a rework does again: the nearest earlier build stage before the review that sent it back. */
function redone(stage: MissionFlowStage, byId: Map<string, MissionFlowStage>): MissionFlowStage | undefined {
  const seen = new Set<string>([stage.missionId]);
  let current = upstreamOf(stage, byId);
  let fallback: MissionFlowStage | undefined;
  while (current && !seen.has(current.missionId)) {
    seen.add(current.missionId);
    if (current.duty === stage.duty && (current.employeeName === stage.employeeName || isBuildLike(stage))) return current;
    fallback = current;
    current = upstreamOf(current, byId);
  }
  return fallback;
}

/** The rework round each stage belongs to: its own, else that of the stage before it. */
function rounds(stages: readonly MissionFlowStage[], byId: Map<string, MissionFlowStage>): Map<string, number> {
  const result = new Map<string, number>();
  for (const stage of stages) {
    const upstream = upstreamOf(stage, byId);
    result.set(stage.missionId, stage.reworkRound || (upstream ? result.get(upstream.missionId) ?? 0 : 0));
  }
  return result;
}

function stageLook(stage: MissionFlowStage, upstream: MissionFlowStage | undefined, sentBack: boolean): { tone: FlowTone; status: string } {
  if (sentBack) return { tone: 'returned', status: 'Sent back' };
  if (stage.status === 'Pending' && !stageEnded(upstream)) return { tone: 'pending', status: 'Not started' };
  if (stage.status === 'Pending') return { tone: 'waiting', status: 'Waiting for a captain' };
  const status = STATUS_WORDS[stage.status] ?? stage.status;
  if (RUNNING.has(stage.status)) return { tone: 'running', status };
  if (WAITING.has(stage.status)) return { tone: 'waiting', status };
  if (stage.status === 'Failed' || stage.status === 'LandingFailed') return { tone: 'failed', status };
  if (stage.status === 'Cancelled') return { tone: 'cancelled', status };
  return { tone: 'done', status };
}

function runLook(run: MissionFlowRun): { tone: FlowTone; status: string } {
  const disposition = run.disposition ?? 'Pending';
  const tone: FlowTone = disposition === 'Failed' ? 'failed' : disposition === 'Cancelled' ? 'cancelled' : disposition === 'Completed' ? 'done' : 'returned';
  return { tone, status: DISPOSITION_WORDS[disposition] ?? disposition };
}

type Cargo = Pick<FlowEdge, 'cargo' | 'count' | 'detail' | 'pending'>;
const NOTHING_YET: Cargo = { cargo: null, count: null, detail: null, pending: true };

/** What a stage handed to the next one, by its duty and what it left behind. */
export function handedOver(stage: MissionFlowStage): Cargo {
  if (!ENDED.has(stage.status)) return NOTHING_YET;
  const of = (cargo: FlowCargo, count: number | null = null, detail: string | null = null): Cargo => ({ cargo, count, detail, pending: false });
  if (stage.duty === 'Plan') return of('plan', stage.planMissionCount);
  if (stage.duty === 'Judge' || stage.verdict) return of('verdict', stage.findingCount, stage.verdict);
  if (stage.status === 'Cancelled' || stage.status === 'Failed') return { ...NOTHING_YET, pending: false };
  if (stage.commitHash) return of('commit', stage.diff?.files ?? null, stage.commitHash.slice(0, 7));
  if (stage.artifactCount > 0) return of('artifacts', stage.artifactCount);
  if (stage.submissionKind === 'Report') return of('report');
  return stage.submissionKind ? of('result') : of('handoff');
}

/** The stage whose end is the end of the work: the last rescue, else the end of the chain. */
export function finalStage(stages: readonly MissionFlowStage[]): MissionFlowStage | null {
  const rescues = stages.filter((stage) => stage.rescueOfMissionId);
  if (rescues.length > 0) return rescues[rescues.length - 1];
  let current = stages[0];
  const seen = new Set<string>();
  while (current && !seen.has(current.missionId)) {
    seen.add(current.missionId);
    const next = stages.find((stage) => stage.dependsOnMissionId === current.missionId && !seen.has(stage.missionId));
    if (!next) break;
    current = next;
  }
  return current ?? null;
}

export function flowOutcome(flow: MissionFlow): FlowOutcome {
  const stage = finalStage(flow.stages);
  const withCommit = [...flow.stages].reverse().find((candidate) => candidate.commitHash);
  const commit = stage?.commitHash ?? withCommit?.commitHash ?? null;
  const prUrl = stage?.prUrl ?? [...flow.stages].reverse().find((candidate) => candidate.prUrl)?.prUrl ?? null;
  const outcome = (state: FlowOutcomeState, reason: string | null = null): FlowOutcome => ({ state, stage, commit, prUrl, reason });
  if (!stage) return outcome('pending');
  switch (stage.status) {
    case 'Complete': return outcome(flow.vesselId && commit ? 'landed' : 'complete');
    case 'PullRequestOpen': return outcome('pullRequest');
    case 'Failed': case 'LandingFailed': return outcome('failed', stage.failureReason);
    case 'Cancelled': return outcome('cancelled', stage.failureReason);
    case 'WorkProduced': return outcome('waiting', stage.landingHeld ? 'The landing waits for a person.' : 'The work is done and has not landed.');
    case 'Pending': case 'Assigned': return outcome(flow.stages.some((other) => other.startedUtc || other.runs.some((run) => run.startedUtc)) ? 'running' : 'pending');
    default: return outcome(WAITING.has(stage.status) ? 'waiting' : 'running');
  }
}

/** The whole picture of a journey. Nodes are in the order the work took, which is also the order of the list. */
export function buildFlowGraph(flow: MissionFlow): FlowGraph {
  const nodes: FlowNode[] = [];
  const edges: FlowEdge[] = [];
  const byId = new Map(flow.stages.map((stage) => [stage.missionId, stage]));
  const round = rounds(flow.stages, byId);
  const outcome = flowOutcome(flow);
  const edge = (from: string, to: string, kind: FlowEdgeKind, cargo: Partial<Cargo> = {}, again?: string) => {
    edges.push({ id: `${from}>${to}`, from, to, kind, cargo: null, count: null, detail: null, pending: false, ...cargo, ...(again ? { again } : {}) });
  };
  const lastRunId = (stage: MissionFlowStage) => {
    const run = stage.runs[stage.runs.length - 1];
    return runNodeId(stage.missionId, run ? run.attempt : 1);
  };

  for (const link of flow.links.filter((candidate) => candidate.kind === 'Parent')) {
    const id = `link:${link.missionId}`;
    nodes.push({ id, kind: 'parent', link, ...linkLook(link) });
    edge(id, 'request', 'link');
  }
  nodes.push({ id: 'request', kind: 'request', tone: 'neutral', status: 'Asked for' });

  // The main chain first, then the rescues, so that the result follows the run that decided it.
  const ordered = [...flow.stages.filter((stage) => !stage.rescueOfMissionId), ...flow.stages.filter((stage) => stage.rescueOfMissionId)];
  const lastRescue = new Map<string, string>();
  for (const stage of ordered) {
    const upstream = upstreamOf(stage, byId);
    const reworked = flow.stages.some((other) => other.dependsOnMissionId === stage.missionId && other.reworkRound > (round.get(stage.missionId) ?? 0));
    const own = round.get(stage.missionId) ?? 0;
    // A recorder that runs once after a rework is in no round of its own; the reviewer that looks again is.
    const repeats = stage.reworkRound > 0 || flow.stages.some((other) => (round.get(other.missionId) ?? 0) < own && other.duty === stage.duty && other.employeeName === stage.employeeName);
    const runs = stage.runs.length > 0 ? stage.runs : [emptyRun(stage)];
    runs.forEach((run, index) => {
      const id = runNodeId(stage.missionId, run.attempt);
      const lastRun = index === runs.length - 1;
      const look = lastRun ? stageLook(stage, upstream, reworked) : runLook(run);
      nodes.push({ id, kind: 'run', stage, run, lastRun, round: (repeats && own) || undefined, ...look });
      if (index > 0) {
        const before = runs[index - 1];
        edge(runNodeId(stage.missionId, before.attempt), id, before.disposition === 'TieredUp' ? 'tierUp' : 'retry');
        return;
      }
      if (stage.rescueOfMissionId && upstream) {
        edge(lastRescue.get(upstream.missionId) ?? lastRunId(upstream), id, 'rescue');
      } else if (!upstream) {
        edge('request', id, 'forward', { cargo: 'brief' });
      } else if (stage.reworkRound > (round.get(upstream.missionId) ?? 0)) {
        const back = redone(stage, byId);
        edge(lastRunId(upstream), id, 'rework', { cargo: 'findings', count: upstream.findingCount, detail: upstream.verdict }, back ? lastRunId(back) : undefined);
      } else {
        edge(lastRunId(upstream), id, 'forward', handedOver(upstream));
      }
    });
    if (stage.rescueOfMissionId && upstream) lastRescue.set(upstream.missionId, lastRunId(stage));
  }

  nodes.push({ id: 'result', kind: 'result', tone: OUTCOME_TONE[outcome.state], status: FLOW_OUTCOME_TEXT[outcome.state] });
  if (outcome.stage) edge(lastRunId(outcome.stage), 'result', 'forward', handedOver(outcome.stage));
  else edge('request', 'result', 'forward', NOTHING_YET);

  for (const kind of ['Child', 'Slice'] as const) {
    const links = flow.links.filter((link) => link.kind === kind);
    const hidden = Math.max(0, flow.linkCount - flow.links.length);
    const total = links.length + (kind === 'Child' ? (flow.links.some((link) => link.kind === 'Slice') ? 0 : hidden) : hidden);
    const shown = total > MAX_LINK_NODES ? links.slice(0, MAX_LINK_NODES - 1) : links;
    const source = (link: MissionFlowLink) => {
      const stage = byId.get(link.stageMissionId);
      return kind === 'Slice' && stage && stage !== outcome.stage ? lastRunId(stage) : 'result';
    };
    for (const link of shown) {
      const id = `link:${link.missionId}`;
      nodes.push({ id, kind: 'link', link, ...linkLook(link) });
      edge(source(link), id, 'link');
    }
    if (total > shown.length && links.length > 0) {
      const id = `more:${kind}`;
      nodes.push({ id, kind: 'more', tone: 'neutral', status: 'Linked', moreCount: total - shown.length, moreKind: kind });
      edge(source(links[0]), id, 'link');
    }
  }
  return { nodes, edges, outcome };
}

function linkLook(link: MissionFlowLink): { tone: FlowTone; status: string } {
  const status = STATUS_WORDS[link.status] ?? link.status;
  if (RUNNING.has(link.status)) return { tone: 'running', status };
  if (WAITING.has(link.status)) return { tone: 'waiting', status };
  if (link.status === 'Failed' || link.status === 'LandingFailed') return { tone: 'failed', status };
  return { tone: link.status === 'Cancelled' ? 'cancelled' : 'done', status };
}

function emptyRun(stage: MissionFlowStage): MissionFlowRun {
  return {
    attempt: 1, captainId: null, captainName: null, runtime: null, model: null, disposition: null, verdict: null,
    failureReason: stage.failureReason, failureKind: stage.failureKind, startedUtc: stage.startedUtc, endedUtc: stage.completedUtc, usage: stage.usage,
  };
}

/** The stage whose work this one received: the one it waited for, or the one it rescues. */
export function upstreamStage(flow: MissionFlow, stage: MissionFlowStage): MissionFlowStage | null {
  return upstreamOf(stage, new Map(flow.stages.map((other) => [other.missionId, other]))) ?? null;
}

/** The node to highlight for the stage whose page this is: its latest run. */
export function viewedNodeId(graph: FlowGraph, missionId: string): string | null {
  return graph.nodes.find((node) => node.kind === 'run' && node.lastRun && node.stage?.missionId === missionId)?.id ?? null;
}

/**
 * The one stage that the mission page already has, for when the journey itself cannot be read. It knows the mission and
 * says nothing about the rest.
 */
export function flowOfMission(mission: Mission): MissionFlow {
  const stage: MissionFlowStage = {
    missionId: mission.id, title: mission.title, status: mission.status, employeeId: mission.employeeId ?? null, employeeName: mission.employeeName, duty: mission.duty ?? null,
    dependsOnMissionId: null, rescueOfMissionId: null, reworkRound: 0, reworkTieredUp: false, tierUpCount: mission.tierUpCount ?? 0, createdUtc: mission.createdUtc,
    startedUtc: mission.startedUtc, completedUtc: mission.completedUtc, branchName: mission.branchName, commitHash: mission.commitHash, prUrl: mission.prUrl, landingHeld: !!mission.landingHeld,
    failureReason: mission.failureReason, failureKind: mission.failureKind ?? null, blackBoxEntryId: mission.lastBlackBoxEntryId ?? null, runs: [], runCount: 1, usage: null, diff: null,
    submissionKind: null, submissionSummary: null, verdict: null, findingCount: null, planMissionCount: null, artifactCount: 0,
  };
  stage.runs = [{ ...emptyRun(stage), captainId: mission.captainId }];
  return {
    missionId: mission.id, title: baseTitle(mission.title), voyageId: mission.voyageId, voyageTitle: null, vesselId: mission.vesselId,
    request: { rootKind: null, employeeId: mission.requestedByEmployeeId ?? null, employeeName: null, userId: mission.userId ?? null, userName: null, lineageId: mission.lineageId ?? null, brief: mission.description, briefLength: mission.description?.length ?? 0, createdUtc: mission.createdUtc },
    stages: [stage], truncated: false, links: [], linkCount: 0, generatedUtc: new Date().toISOString(),
  };
}

// ==================== Time ====================

export interface FlowSegment {
  kind: 'work' | 'wait';
  from: number;
  to: number;
}

export interface FlowTimeRow {
  stage: MissionFlowStage;
  segments: FlowSegment[];
  /** Null when no run of the stage has recorded times. */
  workMs: number | null;
  waitMs: number;
}

export interface FlowTimeline {
  start: number;
  end: number;
  /** Something still works or waits, so the end is now. */
  open: boolean;
  rows: FlowTimeRow[];
}

type Span = { from: number; to: number };

/** Spans in order with the overlaps joined, so that no moment counts twice. */
export function joinSpans(spans: readonly Span[]): Span[] {
  const joined: Span[] = [];
  for (const span of [...spans].filter((s) => s.to > s.from).sort((a, b) => a.from - b.from)) {
    const last = joined[joined.length - 1];
    if (last && span.from <= last.to) last.to = Math.max(last.to, span.to);
    else joined.push({ ...span });
  }
  return joined;
}

const length = (spans: readonly Span[]) => spans.reduce((sum, span) => sum + span.to - span.from, 0);
const at = (utc: string | null | undefined): number | null => {
  const value = utc ? Date.parse(utc) : NaN;
  return Number.isNaN(value) ? null : value;
};

/** When a run worked, or null when it has not started or its times were not recorded. */
export function runSpan(stage: MissionFlowStage, run: MissionFlowRun, now: number): Span | null {
  const from = at(run.startedUtc);
  if (from === null) return null;
  const last = run === stage.runs[stage.runs.length - 1];
  const to = at(run.endedUtc) ?? (last && RUNNING.has(stage.status) ? now : null);
  return to === null ? null : { from, to: Math.max(from, to) };
}

/** Working and waiting per stage. A stage waits from the moment it could have started: when it was made and the one before it had ended. */
export function flowTimeline(flow: MissionFlow, now: number): FlowTimeline {
  const byId = new Map(flow.stages.map((stage) => [stage.missionId, stage]));
  const endOf = (stage: MissionFlowStage): number | null => {
    if (!ENDED.has(stage.status)) return null;
    const ends = [...stage.runs.map((run) => runSpan(stage, run, now)?.to ?? null), stage.runs.some((run) => run.endedUtc) ? null : at(stage.completedUtc)].filter((value): value is number => value !== null);
    return ends.length > 0 ? Math.max(...ends) : null;
  };
  const rows = flow.stages.map((stage): FlowTimeRow => {
    const work = joinSpans(stage.runs.map((run) => runSpan(stage, run, now)).filter((span): span is Span => span !== null));
    const upstream = upstreamOf(stage, byId);
    const created = at(stage.createdUtc);
    const before = upstream ? endOf(upstream) : created;
    const waits: Span[] = [];
    if (created !== null && before !== null) {
      let from = Math.max(created, before);
      for (const span of work) {
        if (span.from > from) waits.push({ from, to: span.from });
        from = Math.max(from, span.to);
      }
      if (WAITING.has(stage.status) && now > from) waits.push({ from, to: now });
    }
    const segments = [...work.map((span): FlowSegment => ({ kind: 'work', ...span })), ...waits.map((span): FlowSegment => ({ kind: 'wait', ...span }))].sort((a, b) => a.from - b.from);
    return { stage, segments, workMs: work.length > 0 ? length(work) : null, waitMs: length(waits) };
  });
  const open = flow.stages.some((stage) => RUNNING.has(stage.status) || WAITING.has(stage.status));
  const starts = flow.stages.map((stage) => at(stage.createdUtc)).filter((value): value is number => value !== null);
  const start = starts.length > 0 ? Math.min(...starts) : now;
  const ends = rows.flatMap((row) => [...row.segments.map((segment) => segment.to), at(row.stage.completedUtc) ?? start]);
  return { start, end: open ? Math.max(now, start) : Math.max(start, ...ends), open, rows };
}

// ==================== Numbers ====================

export interface FlowStats {
  elapsedMs: number;
  /** Null when nothing has recorded times. */
  workingMs: number | null;
  waitingMs: number | null;
  inputTokens: number | null;
  outputTokens: number | null;
  tokensEstimated: boolean;
  /** Stages that ended without a token record, so the totals are not the whole. */
  stagesWithoutTokens: number;
  cost: number | null;
  costEstimated: boolean;
  costPartial: boolean;
  /** Different employees that worked on it or will. Null when no stage names one. */
  employees: number | null;
  reworkRounds: number;
  diff: { files: number; added: number; removed: number } | null;
}

export function flowStats(flow: MissionFlow, timeline: FlowTimeline): FlowStats {
  const work = timeline.rows.flatMap((row) => row.segments.filter((segment) => segment.kind === 'work'));
  const elapsedMs = timeline.end - timeline.start;
  const workingMs = work.length > 0 ? length(joinSpans(work)) : null;
  const used = flow.stages.filter((stage) => stage.usage);
  const costs = used.map((stage) => stage.usage?.cost).filter((cost): cost is UsageCost => !!cost && cost.amount !== null && cost.amount !== undefined);
  const names = new Set(flow.stages.map((stage) => stage.employeeId || stage.employeeName).filter(Boolean));
  // Each stage's diff is that of the whole branch, so the newest one is the size of the change.
  const final = finalStage(flow.stages);
  const diff = final?.diff ?? [...flow.stages].reverse().find((stage) => stage.diff)?.diff ?? null;
  const sum = (values: number[]) => values.reduce((total, value) => total + value, 0);
  return {
    elapsedMs,
    workingMs,
    waitingMs: workingMs === null ? null : Math.max(0, elapsedMs - workingMs),
    inputTokens: used.length > 0 ? sum(used.map((stage) => stage.usage?.inputTokens ?? 0)) : null,
    outputTokens: used.length > 0 ? sum(used.map((stage) => stage.usage?.outputTokens ?? 0)) : null,
    tokensEstimated: used.some((stage) => stage.usage?.estimated),
    stagesWithoutTokens: flow.stages.filter((stage) => !stage.usage && ENDED.has(stage.status) && stage.runs.some((run) => run.startedUtc)).length,
    cost: costs.length > 0 ? sum(costs.map((cost) => cost.amount ?? 0)) : null,
    costEstimated: costs.some((cost) => cost.basis !== 'Reported'),
    costPartial: costs.some((cost) => cost.partial) || (costs.length > 0 && costs.length < used.length),
    employees: names.size > 0 ? names.size : null,
    reworkRounds: Math.max(0, ...flow.stages.map((stage) => stage.reworkRound)),
    diff,
  };
}
