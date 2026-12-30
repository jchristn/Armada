import { buildFlowGraph, flowOfMission, flowStats, flowTimeline, joinSpans, MAX_LINK_NODES, viewedNodeId, type FlowGraph } from './missionFlow';
import { flowWords } from './missionFlowWords';
import { flowKeyTarget, layoutFlow, placeNodes, roundedPath, type FlowDirection } from './missionFlowLayout';
import { eightStages, flow, link, minute, missionOf, reworkLoop, run, singleStage, stage, START, tierUpAndRescue, usage } from '../test/missionFlowFixtures';

const NOW = START + 100 * 60000;
const MIN = 60000;
const kinds = (graph: FlowGraph) => graph.nodes.map((node) => node.kind);
const edgeOf = (graph: FlowGraph, from: string, to: string) => graph.edges.find((edge) => edge.from === from && edge.to === to);

describe('flowWords', () => {
  it('says nothing about a count that the server left out, instead of zero', () => {
    const words = flowWords((text) => text, 'en', NOW);
    const journey = reworkLoop();
    // The server leaves a null out of its answer.
    delete (journey.stages[1] as { findingCount?: number | null }).findingCount;
    const edge = buildFlowGraph(journey).edges.find((candidate) => candidate.kind === 'rework')!;
    expect(words.count(edge)).toBeNull();
    expect(words.count({ ...edge, count: 0 })).toBe('{count, plural, one {# finding} other {# findings}}');
  });
});

describe('buildFlowGraph', () => {
  it('draws one stage as request, run and result', () => {
    const graph = buildFlowGraph(singleStage());
    expect(graph.nodes.map((node) => node.id)).toEqual(['request', 'run:build:1', 'result']);
    expect(edgeOf(graph, 'request', 'run:build:1')).toMatchObject({ kind: 'forward', cargo: 'brief' });
    expect(edgeOf(graph, 'run:build:1', 'result')).toMatchObject({ cargo: 'commit', count: 3, detail: 'abcdef1' });
    expect(graph.outcome).toMatchObject({ state: 'landed', commit: 'abcdef1234567' });
  });

  it('draws a pipeline in order, with the stages that have not started as pending', () => {
    const graph = buildFlowGraph(eightStages());
    const runs = graph.nodes.filter((node) => node.kind === 'run');
    expect(runs.map((node) => node.tone)).toEqual(['done', 'done', 'done', 'done', 'running', 'pending', 'pending', 'pending']);
    expect(runs[5].status).toBe('Not started');
    expect(edgeOf(graph, 'run:s0:1', 'run:s1:1')).toMatchObject({ cargo: 'plan', count: 2, pending: false });
    expect(edgeOf(graph, 'run:s5:1', 'run:s6:1')).toMatchObject({ cargo: null, pending: true });
    expect(graph.outcome.state).toBe('running');
  });

  it('draws a rework as an edge back to a new node, not as the same one', () => {
    const graph = buildFlowGraph(reworkLoop());
    expect(graph.nodes.filter((node) => node.kind === 'run')).toHaveLength(4);
    expect(edgeOf(graph, 'run:judge:1', 'run:build1:1')).toMatchObject({ kind: 'rework', cargo: 'findings', count: 2, detail: 'NEEDS_REVISION', again: 'run:build:1' });
    expect(graph.nodes.find((node) => node.id === 'run:judge:1')).toMatchObject({ tone: 'returned', status: 'Sent back' });
    expect(graph.nodes.find((node) => node.id === 'run:judge1:1')).toMatchObject({ tone: 'done', round: 1 });
    expect(edgeOf(graph, 'run:judge1:1', 'result')).toMatchObject({ cargo: 'verdict', detail: 'PASS', count: 0 });
  });

  it('draws a tier-up and a rescue as branches of their own', () => {
    const graph = buildFlowGraph(tierUpAndRescue());
    expect(edgeOf(graph, 'run:build:1', 'run:build:2')?.kind).toBe('tierUp');
    expect(edgeOf(graph, 'run:build:2', 'run:rescue:1')?.kind).toBe('rescue');
    expect(edgeOf(graph, 'run:rescue:1', 'result')?.pending).toBe(true);
  });

  it('puts parents before the request, children after the result and the rest in one node', () => {
    const links = [link('p', 'Parent'), ...Array.from({ length: 6 }, (_, index) => link(`c${index}`, 'Child'))];
    const graph = buildFlowGraph({ ...singleStage(), links, linkCount: links.length });
    expect(kinds(graph)).toEqual(['parent', 'request', 'run', 'result', 'link', 'link', 'link', 'more']);
    expect(graph.nodes.find((node) => node.kind === 'more')?.moreCount).toBe(6 - (MAX_LINK_NODES - 1));
    expect(edgeOf(graph, 'link:p', 'request')?.kind).toBe('link');
  });

  it.each([
    ['Failed', 'failed', 'failed'], ['LandingFailed', 'failed', 'failed'], ['Cancelled', 'cancelled', 'cancelled'], ['PullRequestOpen', 'pullRequest', 'waiting'], ['WorkProduced', 'waiting', 'waiting'],
  ])('says that a %s journey is %s', (status, state, tone) => {
    const graph = buildFlowGraph(flow([stage('build', { status, failureReason: 'Because.' })]));
    expect(graph.outcome.state).toBe(state);
    expect(graph.nodes.find((node) => node.kind === 'result')?.tone).toBe(tone);
  });

  it('draws a stage without an employee, a duty or a run', () => {
    const graph = buildFlowGraph(flow([stage('bare', { runs: [], status: 'Cancelled' })]));
    expect(graph.nodes[1]).toMatchObject({ kind: 'run', tone: 'cancelled' });
    expect(graph.nodes[1].run?.usage).toBeNull();
  });

  it('highlights the last run of the stage being viewed', () => {
    expect(viewedNodeId(buildFlowGraph(tierUpAndRescue()), 'build')).toBe('run:build:2');
    expect(viewedNodeId(buildFlowGraph(singleStage()), 'other')).toBeNull();
  });

  it('draws the one stage it knows when the journey cannot be read, with the minimum recorded', () => {
    const only = flowOfMission(missionOf(stage('build', { status: 'InProgress' })));
    expect(kinds(buildFlowGraph(only))).toEqual(['request', 'run', 'result']);
    expect(flowStats(only, flowTimeline(only, NOW))).toMatchObject({ inputTokens: null, cost: null, employees: null, diff: null });
  });
});

describe('flowTimeline and flowStats', () => {
  it('joins overlapping spans', () => {
    expect(joinSpans([{ from: 5, to: 9 }, { from: 0, to: 6 }, { from: 20, to: 21 }, { from: 3, to: 3 }])).toEqual([{ from: 0, to: 9 }, { from: 20, to: 21 }]);
  });

  it('counts stages that overlap once', () => {
    const journey = flow([
      stage('a', { status: 'Complete', startedUtc: minute(0), completedUtc: minute(10) }),
      stage('b', { status: 'Complete', startedUtc: minute(5), completedUtc: minute(15) }),
    ]);
    const stats = flowStats(journey, flowTimeline(journey, NOW));
    expect(stats).toMatchObject({ elapsedMs: 15 * MIN, workingMs: 15 * MIN, waitingMs: 0 });
  });

  it('tells working from waiting per stage, and a stage waits only after the one before it ended', () => {
    const timeline = flowTimeline(reworkLoop(), NOW);
    expect(timeline.rows.map((row) => [row.workMs, row.waitMs])).toEqual([[8 * MIN, MIN], [6 * MIN, 3 * MIN], [8 * MIN, MIN], [6 * MIN, 3 * MIN]]);
    expect(timeline.open).toBe(false);
    expect(flowStats(reworkLoop(), timeline)).toMatchObject({ elapsedMs: 38 * MIN, workingMs: 28 * MIN, waitingMs: 10 * MIN, employees: 2, reworkRounds: 1, cost: 3, inputTokens: 300000, diff: { files: 4 } });
  });

  it('counts a running stage up to now', () => {
    const timeline = flowTimeline(eightStages(), NOW);
    expect(timeline.open).toBe(true);
    expect(timeline.end).toBe(NOW);
    expect(timeline.rows[4].workMs).toBe(16 * MIN);
    expect(timeline.rows[5]).toMatchObject({ workMs: null, waitMs: 0 });
  });

  it('keeps what was not recorded null, never zero, and says when a total is partial', () => {
    const none = flow([stage('a', { status: 'Complete', startedUtc: null, completedUtc: null })]);
    expect(flowStats(none, flowTimeline(none, NOW))).toMatchObject({ workingMs: null, waitingMs: null, inputTokens: null, outputTokens: null, cost: null, employees: null, diff: null });
    const some = flow([stage('a', { status: 'Complete', usage: usage(10, 1, 2) }), stage('b', { status: 'Complete', dependsOnMissionId: 'a', runs: [run({ startedUtc: minute(6), endedUtc: minute(7) })] })]);
    expect(flowStats(some, flowTimeline(some, NOW))).toMatchObject({ inputTokens: 10, stagesWithoutTokens: 1 });
  });
});

describe('layoutFlow', () => {
  const journeys = { one: singleStage(), eight: eightStages(), rework: reworkLoop(), long: reworkLoop(9), rescue: tierUpAndRescue(), linked: { ...reworkLoop(), links: ['a', 'b', 'c'].map((id) => link(id, 'Child')), linkCount: 9 } };
  const cases = Object.keys(journeys).flatMap((name) => (['across', 'down'] as FlowDirection[]).map((direction) => [name, direction] as const));

  it.each(cases)('has no overlapping cards and every edge has a route: %s %s', (name, direction) => {
    const graph = buildFlowGraph(journeys[name as keyof typeof journeys]);
    const layout = layoutFlow(graph, direction);
    expect(layout.boxes).toHaveLength(graph.nodes.length);
    expect(layout.routes).toHaveLength(graph.edges.length);
    for (const [index, a] of layout.boxes.entries()) {
      expect(a.x + a.width).toBeLessThanOrEqual(layout.width);
      expect(a.y + a.height).toBeLessThanOrEqual(layout.height);
      for (const b of layout.boxes.slice(index + 1)) {
        expect(a.x + a.width <= b.x || b.x + b.width <= a.x || a.y + a.height <= b.y || b.y + b.height <= a.y, `${a.id} and ${b.id}`).toBe(true);
      }
    }
  });

  it('starts a rework in the column of the stage it does again, on a lane of its own', () => {
    const cells = placeNodes(buildFlowGraph(reworkLoop()));
    expect(cells.get('run:build1:1')?.column).toBe(cells.get('run:build:1')?.column);
    expect(cells.get('run:build1:1')?.lane).toBeGreaterThan(cells.get('run:build:1')!.lane);
  });

  it('is narrow enough for a phone from top to bottom', () => {
    expect(layoutFlow(buildFlowGraph(eightStages()), 'down').width).toBeLessThanOrEqual(328);
  });

  it('moves between cards with the arrow keys', () => {
    const layout = layoutFlow(buildFlowGraph(reworkLoop()), 'across');
    expect(flowKeyTarget(layout, 'request', 'ArrowRight')).toBe('run:build:1');
    expect(flowKeyTarget(layout, 'run:build:1', 'ArrowDown')).toBe('run:build1:1');
    expect(flowKeyTarget(layout, 'request', 'ArrowLeft')).toBeNull();
    expect(flowKeyTarget(layout, 'request', 'End')).toBe('result');
    expect(flowKeyTarget(layout, 'request', 'a')).toBeNull();
  });

  it('rounds the corners of a path', () => {
    expect(roundedPath([])).toBe('');
    expect(roundedPath([{ x: 0, y: 0 }, { x: 20, y: 0 }, { x: 20, y: 20 }])).toBe('M0 0L10 0Q20 0 20 10L20 20');
  });
});
