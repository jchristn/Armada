import { describe, expect, it } from 'vitest';
import type { VoyageFlow } from 'armada-ai-client/types/models';
import type { FlowDirection, FlowPoint } from './missionFlowLayout';
import { flowKeyTarget } from './missionFlowLayout';
import { buildVoyageGraph, missionNodeId, voyageAsFlow, voyageLanes, voyageStats } from './voyageFlow';
import { layoutVoyage } from './voyageFlowLayout';
import { START, minute, stage } from '../test/missionFlowFixtures';
import { buildAndReview, chain, large, mission, notStarted, oneMission, parallel, planAndSlices, voyageFlow, withFailure, withIntegration, withRescue, withRework } from '../test/voyageFlowFixtures';

const NOW = START + 100 * 60000;
const show = (voyage: VoyageFlow, collapsed: string[] = []) => {
  const lanes = voyageLanes(voyage);
  return { lanes, graph: buildVoyageGraph(voyage, lanes, new Set(collapsed)) };
};
const between = (voyage: VoyageFlow) => show(voyage).graph.edges.filter((edge) => edge.between).map((edge) => edge.id.replace(/mission:/g, ''));
const states = (voyage: VoyageFlow) => Object.fromEntries(voyageLanes(voyage).map((lane) => [lane.id, lane.state]));
const laneIds = (voyage: VoyageFlow) => voyageLanes(voyage).map((lane) => lane.id);

/** a and b wait for each other. */
const parentCycle = () => voyageFlow([mission('a', buildAndReview('a'), { parentMissionId: 'b' }), mission('b', buildAndReview('b'), { parentMissionId: 'a' }), mission('c', buildAndReview('c'), { parentMissionId: 'c' })]);
const onlyIntegration = () => voyageFlow([mission('z', buildAndReview('z', 'pending'), { waitForVoyageWorkers: true })]);
const twoIntegrations = () => voyageFlow([...withIntegration().missions, mission('y', buildAndReview('y', 'pending'), { waitForVoyageWorkers: true }), mission('y2', buildAndReview('y2', 'pending', 'y-judge'))]);

describe('voyageLanes', () => {
  it('keeps the runs of one mission and nothing around them', () => {
    const [lane] = voyageLanes(oneMission());
    expect(lane).toMatchObject({ id: 'a', state: 'landed', tone: 'done', status: 'Landed', after: null, branch: null, integration: false });
    expect(lane.graph.nodes.map((node) => node.id)).toEqual(['run:a:1', 'run:a-judge:1']);
    expect(lane.graph.edges).toEqual([expect.objectContaining({ id: 'run:a:1>run:a-judge:1', kind: 'forward', cargo: 'commit', count: 3 })]);
  });

  it('tells missions side by side apart by their state', () => {
    expect(states(parallel())).toEqual({ a: 'landed', b: 'running', c: 'pending' });
    const [, running, waiting] = voyageLanes(parallel());
    expect(running.tone).toBe('running');
    expect(waiting.graph.nodes[0]).toMatchObject({ tone: 'waiting', status: 'Waiting for a captain' });
  });

  it('follows a chain through any stage of the mission before, and says how each one branches', () => {
    const lanes = voyageLanes(chain());
    expect(lanes.map((lane) => [lane.id, lane.after, lane.branch])).toEqual([['a', null, null], ['b', 'a', 'continues parent'], ['c', 'b', 'forks from parent']]);
    expect(lanes[2].graph.nodes[0]).toMatchObject({ tone: 'pending', status: 'Not started' });
  });

  it('lets the next mission wait for a captain once the work before it is handed on, landed or not', () => {
    const voyage = voyageFlow([mission('a', [stage('a', { status: 'WorkProduced' })]), mission('b', buildAndReview('b', 'pending', 'a'))]);
    const [a, b] = voyageLanes(voyage);
    expect(a).toMatchObject({ state: 'waiting', reason: 'The work is done and has not landed.' });
    expect(b.graph.nodes[0].status).toBe('Waiting for a captain');
  });

  it('puts the missions of a plan after it, depth first', () => {
    expect(laneIds(planAndSlices())).toEqual(['plan', 'a', 'a2', 'b', 'c']);
    expect(between(planAndSlices())).toEqual(['request>plan', 'plan>a', 'a>a2', 'plan>b', 'plan>c', 'a2>result', 'b>result', 'c>result']);
  });

  it('waits between two stages, when no captain works on it', () => {
    const [build, judge] = buildAndReview('a');
    const lanes = voyageLanes(voyageFlow([mission('a', [build, { ...judge, status: 'Pending', startedUtc: null, completedUtc: null, runs: [] }])]));
    expect(lanes[0]).toMatchObject({ state: 'waiting', status: 'Waiting', tone: 'waiting' });
  });

  it('does not wait for a landing that a complete voyage never makes, unless a person holds it', () => {
    const produced = (landingHeld: boolean, status: string) => voyageFlow([mission('a', [stage('a', { status: 'WorkProduced', commitHash: 'abcdef1', landingHeld })])], { status });
    expect(states(produced(false, 'Complete'))).toEqual({ a: 'complete' });
    expect(states(produced(true, 'Complete'))).toEqual({ a: 'waiting' });
    expect(states(produced(false, 'InProgress'))).toEqual({ a: 'waiting' });
  });

  it('runs while a captain is starting, on the first stage or a later one', () => {
    const [build, judge] = buildAndReview('a');
    const starting = { status: 'Assigned', startedUtc: null, completedUtc: null, runs: [] };
    const voyage = voyageFlow([mission('a', [build, { ...judge, ...starting }]), mission('b', [stage('b', starting)])]);
    expect(voyageLanes(voyage).map((lane) => [lane.state, lane.tone])).toEqual([['running', 'running'], ['running', 'running']]);
    expect(voyageStats(voyage, voyageLanes(voyage), NOW)).toMatchObject({ running: 2, waiting: 0 });
  });

  it('draws a rework, a stronger captain and a rescue as the flow of the mission does', () => {
    const rework = voyageLanes(withRework())[0];
    expect(rework.graph.edges.find((edge) => edge.kind === 'rework')).toMatchObject({ from: 'run:a-judge:1', to: 'run:a-build1:1', again: 'run:a:1' });
    const rescue = voyageLanes(withRescue())[0];
    expect(rescue.graph.edges.map((edge) => edge.kind)).toEqual(['tierUp', 'rescue']);
    expect(rescue.state).toBe('running');
  });

  it('calls a mission failed when a failed stage had the rest of it cancelled', () => {
    expect(states(withFailure())).toEqual({ a: 'failed', b: 'cancelled', c: 'landed' });
    expect(voyageLanes(withFailure())[0].reason).toBe('The tests still fail.');
  });

  it('puts integration last, after every mission that nothing follows', () => {
    expect(laneIds(withIntegration())).toEqual(['a', 'a2', 'b', 'z']);
    expect(between(withIntegration())).toEqual(['request>a', 'a>a2', 'request>b', 'a2>z', 'b>z', 'z>result']);
    const integration = voyageLanes(withIntegration())[3];
    expect(integration).toMatchObject({ integration: true, branch: 'integration', after: null });
    expect(integration.graph.nodes[0].status).toBe('Not started');
    expect(between(onlyIntegration())).toEqual(['request>z', 'z>result']);
    expect(laneIds(twoIntegrations())).toEqual(['a', 'a2', 'b', 'z', 'y', 'y2']);
  });

  it('breaks a circle of parents and ignores a mission that names itself', () => {
    expect(voyageLanes(parentCycle()).map((lane) => [lane.id, lane.after])).toEqual([['b', null], ['a', 'b'], ['c', null]]);
  });

  it('takes a mission whose parent is not in the answer as a first one', () => {
    expect(voyageLanes(voyageFlow([mission('b', buildAndReview('b', 'pending', 'gone'), { parentMissionId: 'gone' })]))[0].after).toBeNull();
  });
});

describe('buildVoyageGraph', () => {
  it('has the request, each heading with its runs, and the result', () => {
    const { graph } = show(oneMission());
    expect(graph.nodes.map((node) => node.id)).toEqual(['request', 'mission:a', 'run:a:1', 'run:a-judge:1', 'result']);
    expect(graph.outcome).toMatchObject({ state: 'landed', missions: { done: 1, total: 1 } });
  });

  it('shows a collapsed mission as one card that still has a status per step', () => {
    const { graph } = show(withRescue(), ['a']);
    expect(graph.nodes.map((node) => node.id)).toEqual(['request', 'mission:a', 'mission:b', 'run:b:1', 'run:b-judge:1', 'result']);
    expect(graph.nodes[1].mission).toMatchObject({ collapsed: true, title: 'Mission a' });
    expect(graph.nodes[1].mission?.steps.map((step) => [step.id, step.tone])).toEqual([['run:a:2', 'failed'], ['run:a-rescue:1', 'running']]);
    const ids = new Set(graph.nodes.map((node) => node.id));
    expect(graph.edges.every((edge) => ids.has(edge.from) && ids.has(edge.to))).toBe(true);
  });

  it('marks the way to a mission that has not started as open', () => {
    const pending = show(chain()).graph.edges.filter((edge) => edge.between && edge.pending).map((edge) => edge.to);
    expect(pending).toEqual(['mission:c', 'result']);
  });

  it.each([
    [oneMission(), 'landed'], [parallel(), 'running'], [withFailure(), 'failed'], [notStarted(), 'pending'], [voyageFlow([], { status: 'Open' }), 'pending'],
    [voyageFlow([mission('a', [stage('a', { status: 'Review' })])]), 'waiting'], [{ ...oneMission(), status: 'InProgress' }, 'running'], [{ ...parallel(), status: 'Cancelled' }, 'cancelled'],
    [voyageFlow([mission('a', [stage('a', { status: 'Complete' })])], { status: 'Complete' }), 'complete'],
  ] as const)('knows what became of the voyage (%#)', (voyage, state) => {
    expect(show(voyage).graph.outcome.state).toBe(state);
  });

  it('leads from the request to the result when there is no mission', () => {
    const { graph } = show(voyageFlow([]));
    expect(graph.edges).toEqual([expect.objectContaining({ id: 'request>result', pending: true })]);
  });
});

describe('voyageAsFlow', () => {
  it('stands for the voyage, with its description as the brief', () => {
    const flow = voyageAsFlow(planAndSlices(), 'Do it all.');
    expect(flow).toMatchObject({ missionId: 'vyg_1', voyageId: null, links: [], request: { brief: 'Do it all.', briefLength: 10, userName: 'Grace Hopper' } });
    expect(flow.stages.map((one) => one.missionId).slice(0, 4)).toEqual(['plan', 'a', 'a-judge', 'a2']);
  });

  it('falls back to the brief of the request and then to the title', () => {
    expect(voyageAsFlow(oneMission()).request.briefLength).toBe(68);
    const bare = oneMission();
    expect(voyageAsFlow({ ...bare, request: { ...bare.request, brief: null, briefLength: 0 } }, '').request).toMatchObject({ brief: 'Improve every export', briefLength: 20 });
  });
});

describe('voyageStats', () => {
  const stats = (voyage: VoyageFlow) => voyageStats(voyage, voyageLanes(voyage), NOW);

  it('counts every mission once and adds up what was recorded', () => {
    expect(stats(parallel())).toMatchObject({ total: 3, done: 1, running: 1, failed: 0, waiting: 1, cancelled: 0, open: true, flow: { elapsedMs: 100 * 60000, inputTokens: 1500, outputTokens: 150, cost: 1.5, diff: null } });
    expect(stats(withFailure())).toMatchObject({ total: 3, done: 1, failed: 1, cancelled: 1, open: false, flow: { elapsedMs: 30 * 60000 } });
    expect(stats(oneMission()).flow.diff).toEqual({ files: 3, added: 40, removed: 6 });
  });

  it('leaves what was not recorded out instead of calling it zero', () => {
    for (const voyage of [notStarted(), voyageFlow([])]) expect(stats(voyage).flow).toMatchObject({ workingMs: null, waitingMs: null, inputTokens: null, outputTokens: null, cost: null, diff: null });
  });

  it('keeps the full count when missions were left out', () => {
    const voyage = { ...parallel(), missionCount: 80, truncated: true };
    expect(stats(voyage)).toMatchObject({ total: 80, done: 1, running: 1, waiting: 1 });
    expect(show(voyage).graph.outcome.missions).toEqual({ done: 1, total: 80 });
    expect(show({ ...oneMission(), missionCount: 2, truncated: true }).graph.outcome.state).toBe('complete');
  });

  it('counts the rework rounds of every mission', () => {
    const voyage = withRework(2);
    expect(stats(voyage).flow.reworkRounds).toBe(2);
  });

  it('ends a voyage without a recorded end at its last stage', () => {
    expect(stats({ ...oneMission(), completedUtc: null }).flow.elapsedMs).toBe(Date.parse(minute(18)) - START);
  });
});

// ==================== Layout ====================

interface Rect { id: string; x: number; y: number; width: number; height: number }
const apart = (a: Rect, b: Rect) => a.x + a.width <= b.x || b.x + b.width <= a.x || a.y + a.height <= b.y || b.y + b.height <= a.y;
const holds = (frame: Rect, x: number, y: number) => x >= frame.x && x <= frame.x + frame.width && y >= frame.y && y <= frame.y + frame.height;
/** Whether a straight line goes through the inside of a rectangle. */
const crosses = (from: FlowPoint, to: FlowPoint, rect: Rect) =>
  Math.max(from.x, to.x) > rect.x && Math.min(from.x, to.x) < rect.x + rect.width && Math.max(from.y, to.y) > rect.y && Math.min(from.y, to.y) < rect.y + rect.height;

const VOYAGES: Record<string, VoyageFlow> = {
  oneMission: oneMission(), parallel: parallel(), chain: chain(), withRework: withRework(3), withRescue: withRescue(), withFailure: withFailure(), notStarted: notStarted(), withIntegration: withIntegration(),
  planAndSlices: planAndSlices(), parentCycle: parentCycle(), onlyIntegration: onlyIntegration(), twoIntegrations: twoIntegrations(), large: large(60), manySteps: withRework(6), empty: voyageFlow([]),
  withoutStages: voyageFlow([mission('a', []), mission('b', buildAndReview('b'))]),
};
const DIRECTIONS: FlowDirection[] = ['across', 'down'];
const CASES = Object.keys(VOYAGES).flatMap((name) => DIRECTIONS.flatMap((direction) => (['open', 'collapsed', 'mixed'] as const).map((folded) => [name, direction, folded] as const)));

function laidOut(voyage: VoyageFlow, direction: FlowDirection, folded: 'open' | 'collapsed' | 'mixed' = 'open') {
  const lanes = voyageLanes(voyage);
  const collapsed = new Set(lanes.filter((_, index) => folded === 'collapsed' || (folded === 'mixed' && index % 2 === 0)).map((lane) => lane.id));
  const graph = buildVoyageGraph(voyage, lanes, collapsed);
  return { lanes, graph, layout: layoutVoyage(graph, lanes, direction) };
}

describe('layoutVoyage', () => {
  it.each(CASES)('keeps %s %s %s free of overlaps and crossed cards', (name, direction, folded) => {
    const { lanes, graph, layout } = laidOut(VOYAGES[name], direction, folded);
    const { boxes, routes, frames = [] } = layout;
    const problems: string[] = [];
    expect(boxes.map((box) => box.id)).toEqual(graph.nodes.map((node) => node.id));
    expect(routes.map((route) => route.id)).toEqual(graph.edges.map((edge) => edge.id));
    expect(frames.map((frame) => frame.id)).toEqual(lanes.map((lane) => missionNodeId(lane.id)));

    boxes.forEach((a, index) => boxes.slice(index + 1).forEach((b) => { if (!apart(a, b)) problems.push(`${a.id} on ${b.id}`); }));
    frames.forEach((a, index) => frames.slice(index + 1).forEach((b) => { if (!apart(a, b)) problems.push(`frame ${a.id} on ${b.id}`); }));
    const laneOf = new Map(lanes.flatMap((lane) => [missionNodeId(lane.id), ...lane.graph.nodes.map((node) => node.id)].map((id) => [id, missionNodeId(lane.id)] as const)));
    const frameOf = new Map(frames.map((frame) => [frame.id, frame]));
    for (const box of boxes) {
      const frame = frameOf.get(laneOf.get(box.id) ?? '');
      if (frame && !(holds(frame, box.x, box.y) && holds(frame, box.x + box.width, box.y + box.height))) problems.push(`${box.id} leaves its frame`);
      if (!frame) frames.forEach((other) => { if (!apart(box, other)) problems.push(`${box.id} on frame ${other.id}`); });
    }
    const edges = new Map(graph.edges.map((edge) => [edge.id, edge]));
    for (const route of routes) {
      const edge = edges.get(route.id);
      if (!edge) continue;
      for (const point of route.points) if (point.x < 0 || point.y < 0 || point.x > layout.width || point.y > layout.height) problems.push(`${route.id} leaves the picture`);
      if (!edge.between) {
        const frame = frameOf.get(laneOf.get(edge.from) ?? '');
        if (!frame || !route.points.every((point) => holds(frame, point.x, point.y)) || !holds(frame, route.label.x - 90, route.label.y) || !holds(frame, route.label.x + 90, route.label.y)) problems.push(`${route.id} leaves its frame`);
        continue;
      }
      route.points.slice(1).forEach((to, index) => {
        const from = route.points[index];
        if (from.x !== to.x && from.y !== to.y) problems.push(`${route.id} is slanted`);
        for (const box of boxes) if (crosses(from, to, box)) problems.push(`${route.id} crosses ${box.id}`);
        for (const frame of frames) if (frame.id !== edge.from && frame.id !== edge.to && crosses(from, to, frame)) problems.push(`${route.id} crosses frame ${frame.id}`);
      });
    }
    for (const rect of [...boxes, ...frames]) if (rect.x < 0 || rect.y < 0 || rect.x + rect.width > layout.width || rect.y + rect.height > layout.height) problems.push(`${rect.id} is outside`);
    expect(problems).toEqual([]);
  });

  it('draws a chain as one straight line and stands parallel missions in one column', () => {
    const line = laidOut(chain(), 'across');
    for (const edge of line.graph.edges.filter((one) => one.between)) expect(line.layout.routes.find((route) => route.id === edge.id)?.points).toHaveLength(2);
    const [a, b, c] = laidOut(parallel(), 'across').layout.frames ?? [];
    expect([b.x, c.x]).toEqual([a.x, a.x]);
    expect(b.y).toBeGreaterThan(a.y + a.height);
  });

  it('has a frame that is the card itself for a collapsed mission', () => {
    const { layout } = laidOut(parallel(), 'across', 'collapsed');
    const box = layout.boxes.find((one) => one.id === 'mission:a');
    expect(layout.frames?.[0]).toEqual({ id: 'mission:a', x: box?.x, y: box?.y, width: 300, height: 116 });
  });

  it('makes a collapsed mission as tall as its rows of steps', () => {
    const heights = (count: number) => DIRECTIONS.map((direction) => {
      const steps = Array.from({ length: count }, (_, index) => stage(`s${index}`, { status: 'Complete', dependsOnMissionId: index ? `s${index - 1}` : null }));
      return laidOut(voyageFlow([mission('s0', steps), mission('b', buildAndReview('b'))]), direction, 'collapsed').layout.frames?.[0].height;
    });
    expect(heights(4)).toEqual([116, 116]);
    expect(heights(5)).toEqual([116, 140]);
    expect(heights(6)).toEqual([140, 140]);
    expect(heights(11)).toEqual([164, 164]);
  });

  it('fits a phone', () => {
    for (const voyage of [parallel(), chain(), planAndSlices(), withIntegration(), withRescue()]) expect(laidOut(voyage, 'down').layout.width).toBeLessThanOrEqual(390);
  });

  it('lays out a large voyage quickly', () => {
    const voyage = large(60);
    const from = performance.now();
    for (const direction of DIRECTIONS) laidOut(voyage, direction);
    expect(performance.now() - from).toBeLessThan(1000);
  });
});

describe('arrow keys', () => {
  const press = (voyage: VoyageFlow, id: string, key: string, folded: 'open' | 'collapsed' | 'mixed' = 'open') => flowKeyTarget(laidOut(voyage, 'across', folded).layout, id, key);

  it('go from the request through the missions to the result', () => {
    expect(press(chain(), 'request', 'ArrowRight')).toBe('mission:a');
    expect(press(chain(), 'request', 'ArrowRight', 'mixed')).toBe('mission:a');
    expect(press(chain(), 'mission:a', 'ArrowRight')).toBe('mission:b');
    expect(press(chain(), 'run:a:1', 'ArrowRight')).toBe('run:a-judge:1');
    expect(press(chain(), 'run:a-judge:1', 'ArrowRight')).toBe('run:b:1');
    expect(press(chain(), 'mission:c', 'ArrowRight')).toBe('result');
    expect(press(chain(), 'result', 'ArrowLeft', 'collapsed')).toBe('mission:c');
  });

  it('go down from a heading to its first step and on to the next mission, and back', () => {
    expect(press(parallel(), 'mission:a', 'ArrowDown')).toBe('run:a:1');
    expect(press(parallel(), 'run:a:1', 'ArrowDown')).toBe('mission:b');
    expect(press(parallel(), 'mission:b', 'ArrowUp')).toBe('run:a:1');
    expect(press(parallel(), 'mission:a', 'ArrowDown', 'mixed')).toBe('mission:b');
    // The first step of a mission that was reworked is not at the edge of its frame.
    expect(press(withRework(), 'mission:a', 'ArrowDown')).toBe('run:a:1');
  });

  it('go one by one on a phone', () => {
    const { layout } = laidOut(parallel(), 'down');
    expect(flowKeyTarget(layout, 'run:a-judge:1', 'ArrowDown')).toBe('mission:b');
    expect(flowKeyTarget(layout, 'request', 'End')).toBe('result');
  });
});
