import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import { AccessibilityInfo, StyleSheet } from 'react-native';
import { buildFlowGraph } from '@dashboard/lib/missionFlow';
import { eightStages, missionOf, reworkLoop, singleStage, stage, flow as journey } from '@dashboard/test/missionFlowFixtures';
import { appPathFromLink } from '../navigation/deepLinks';
import { missionDetailTab } from '../screens/operations/MissionDetail';
import { MissionFlowTab } from '../screens/operations/mission/flow/MissionFlowTab';
import { flowItems, flowSideColumn, sectionMarkdown, splitFlowItems } from '../screens/operations/mission/flow/flowItems';
import { FLOW_LOG_LINES } from '../screens/operations/mission/flow/FlowStepSheet';
import { PaneWidthContext } from '../components/ui';
import { expectAccessible } from '../test/a11y';
import { renderScreen } from '../test/screen';
import { MIN_TOUCH } from '../theme/typography';

jest.mock('armada-ai-client', () => ({
  ...require('../test/operationsClient').operationsClientMockFactory(),
  getMissionFlow: jest.fn(),
  getMission: jest.fn(),
  listMissionSubmissions: jest.fn(),
  listHandoffArtifacts: jest.fn(),
  getMissionWaits: jest.fn(),
  enumerateArtifacts: jest.fn(),
  getMissionLog: jest.fn(),
  getMissionInstructions: jest.fn(),
  getMissionDiff: jest.fn(),
}));
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());
const mockCopy = jest.fn(async (_text: string) => undefined);
jest.mock('../platform/shareText', () => ({ copyText: (text: string) => mockCopy(text), shareText: jest.fn() }));

const mockWindow = { width: 390, height: 844 };
jest.mock('react-native/Libraries/Utilities/useWindowDimensions', () => ({
  __esModule: true,
  default: () => ({ width: mockWindow.width, height: mockWindow.height, scale: 2, fontScale: 1 }),
}));

const api = client as jest.Mocked<typeof client>;
const page = (objects: unknown[]) => ({ objects, totalRecords: objects.length }) as never;
const SUMMARY = 'Fixed the **off by one** in `export.ts`.\n\n- added a test';

function singleWithMarkdown() {
  const one = singleStage();
  one.stages[0].submissionSummary = SUMMARY;
  return one;
}

async function show(data = reworkLoop(), viewedId = 'judge') {
  api.getMissionFlow.mockResolvedValue(data);
  const viewed = data.stages.find((candidate) => candidate.missionId === viewedId)!;
  const onOpen = jest.fn();
  await renderScreen(<MissionFlowTab mission={missionOf(viewed)} onOpen={onOpen} />);
  await screen.findByTestId('flow-numbers');
  return { onOpen };
}

const card = (id: string) => screen.getByTestId(`flow-card-${id}`);
const indentOf = (id: string) => (StyleSheet.flatten(card(id).props.style) as { marginLeft?: number }).marginLeft ?? 0;

async function openStep(id: string) {
  await act(async () => { fireEvent.press(card(id)); });
  return screen.findByTestId('flow-step-sheet');
}

beforeEach(() => {
  jest.clearAllMocks();
  mockWindow.width = 390;
  mockWindow.height = 844;
  api.getMission.mockImplementation(async (id: string) => missionOf(stage(id), { description: `# Brief of ${id}\n\nKeep **every** row.` }));
  api.listMissionSubmissions.mockResolvedValue([]);
  api.listHandoffArtifacts.mockResolvedValue(page([]));
  api.getMissionWaits.mockResolvedValue(page([]));
  api.enumerateArtifacts.mockResolvedValue(page([]));
  api.getMissionInstructions.mockResolvedValue({ fileName: 'CLAUDE.md', content: 'Read this first.' } as never);
  api.getMissionDiff.mockResolvedValue({ diff: '' } as never);
  api.getMissionLog.mockResolvedValue({ log: 'step 1\nstep 2 done', lines: 2, totalLines: 2 } as never);
});

describe('flow items', () => {
  it('keeps the order of the work, moves a rework in and says where a handover came from', () => {
    const graph = buildFlowGraph(reworkLoop());
    const items = flowItems(graph);
    expect(items.map((item) => item.node.id)).toEqual(['request', 'run:build:1', 'run:judge:1', 'run:build1:1', 'run:judge1:1', 'result']);
    expect(items.map((item) => item.step)).toEqual([0, 1, 2, 3, 4, 0]);
    const rework = items.find((item) => item.node.id === 'run:build1:1')!;
    expect(rework.incoming?.kind).toBe('rework');
    expect(rework.indent).toBeGreaterThan(0);
    expect(items[0].incoming).toBeNull();
  });

  it('puts linked missions beside the chain on a tablet and on a wide phone pane only', () => {
    expect(flowSideColumn(390, false)).toBe(false);
    expect(flowSideColumn(590, false)).toBe(false);
    expect(flowSideColumn(434, true)).toBe(true);
    expect(flowSideColumn(390, true)).toBe(false);
  });

  it('splits the main chain from the linked missions without losing the order', () => {
    const { main, linked } = splitFlowItems(flowItems(buildFlowGraph(eightStages())));
    expect(main.map((item) => item.node.kind)).toEqual(['request', 'run', 'run', 'run', 'run', 'run', 'run', 'run', 'run', 'result']);
    expect(linked.map((item) => item.node.id)).toEqual(['link:p1', 'link:c1']);
    expect(main[0].incoming).toBeNull();
    expect(linked[1].from?.id).toBe('result');
  });

  it('copies prose as written and facts as label and value', () => {
    expect(sectionMarkdown('Output', [{ kind: 'prose', label: 'Summary', text: SUMMARY }, { kind: 'fact', label: 'Commit', value: 'abcdef123456' }]))
      .toBe(`## Output\n\n### Summary\n\n${SUMMARY}\n\nCommit: abcdef123456`);
  });

  it('opens the Flow tab from a route parameter', () => {
    expect(missionDetailTab('flow')).toBe('flow');
  });

  it('opens the Flow tab from the dashboard address of a mission flow', () => {
    expect(appPathFromLink('https://admiral.example.com/dashboard/missions/msn_1#flow')).toBe('/missions/msn_1?tab=flow');
    expect(appPathFromLink('/missions/msn_1?step=result#flow')).toBe('/missions/msn_1?step=result&tab=flow');
    expect(appPathFromLink('/missions/msn_1?tab=log#flow')).toBe('/missions/msn_1?tab=log');
    expect(appPathFromLink('/voyages/vyg_1#flow')).toBe('/voyages/vyg_1');
  });
});

describe('MissionFlowTab on a phone', () => {
  it('lists every step in order as one column, marks the stage being viewed and the rework', async () => {
    await show();
    expect(screen.getByTestId('mission-flow-list')).toBeTruthy();
    expect(screen.queryByTestId('mission-flow-grid')).toBeNull();
    for (const id of ['request', 'run:build:1', 'run:judge:1', 'run:build1:1', 'run:judge1:1', 'result']) expect(card(id)).toBeTruthy();
    expect(card('run:judge:1').props.accessibilityState).toEqual({ selected: true });
    expect(card('run:judge:1').props.accessibilityLabel).toMatch(/^Step 2 · Judge\. This stage\. Reviewer\. Sent back\. Ada, opus\. Time: /);
    expect(within(card('run:judge:1')).getByText('This stage')).toBeTruthy();
    expect(within(screen.getByTestId('flow-handover-run:build1:1')).getByText(/Sent back/)).toBeTruthy();
    expect(within(screen.getByTestId('flow-handover-run:judge:1')).getByText(/Commit, 0bcdef1/)).toBeTruthy();
    expect(indentOf('run:build1:1')).toBeGreaterThan(indentOf('run:build:1'));
  });

  it('gives every card and control a name and a role and a target of at least 44 points', async () => {
    await show(eightStages(), 's2');
    expectAccessible(screen.root);
    for (const id of ['request', 'run:s0:1', 'run:s4:1', 'result', 'link:p1', 'link:c1']) {
      const style = StyleSheet.flatten(card(id).props.style) as { minHeight?: number };
      expect(style.minHeight).toBeGreaterThanOrEqual(44);
      expect(card(id).props.accessibilityLabel).toBeTruthy();
    }
    expect(card('run:s0:1').props.accessibilityRole).toBe('button');
    expect(card('link:c1').props.accessibilityRole).toBe('link');
    expect(MIN_TOUCH).toBeGreaterThanOrEqual(44);
  });

  it('opens a linked mission at its own flow', async () => {
    const { onOpen } = await show(eightStages(), 's2');
    await act(async () => { fireEvent.press(card('link:c1')); });
    expect(onOpen).toHaveBeenCalledWith('/missions/c1?tab=flow');
    expect(screen.queryByTestId('flow-step-sheet')).toBeNull();
  });

  it('shows the one stage it knows when the journey cannot be read', async () => {
    api.getMissionFlow.mockRejectedValue(new Error('offline'));
    await renderScreen(<MissionFlowTab mission={missionOf(stage('build', { employeeName: 'Backend Engineer', duty: 'Build', status: 'InProgress' }))} onOpen={jest.fn()} />);
    expect(await screen.findByTestId('mission-flow-notice')).toBeTruthy();
    expect(screen.getByText(/Only this stage is shown/)).toBeTruthy();
    expect(card('run:build:1')).toBeTruthy();
    expect(screen.getByTestId('mission-flow-retry')).toBeTruthy();
  });
});

describe('MissionFlowTab on a tablet', () => {
  const ids = (testID: string) => within(screen.getByTestId(testID)).queryAllByTestId(/^flow-card-/).map((element) => String(element.props.testID).slice('flow-card-'.length));

  it('keeps the main chain in one column and the linked missions beside it on an iPad 13', async () => {
    mockWindow.width = 1032;
    mockWindow.height = 1376;
    await show(eightStages(), 's2');
    expect(screen.queryByTestId('mission-flow-list')).toBeNull();
    expect(ids('mission-flow-main')).toEqual(['request', 'run:s0:1', 'run:s1:1', 'run:s2:1', 'run:s3:1', 'run:s4:1', 'run:s5:1', 'run:s6:1', 'run:s7:1', 'result']);
    expect(ids('mission-flow-linked')).toEqual(['link:p1', 'link:c1']);
    expect(within(screen.getByTestId('mission-flow-linked')).getByText('Linked missions')).toBeTruthy();
    // A linked card says which step it hangs off; the request shows no handover from the parent.
    expect(within(screen.getByTestId('flow-handover-link:c1')).getByText(/^From Result: Linked/)).toBeTruthy();
    expect(screen.queryByTestId('flow-handover-request')).toBeNull();
    expect(within(screen.getByTestId('flow-handover-run:s1:1')).getByText(/Plan/)).toBeTruthy();
  });

  it('keeps a rework in the main column with its amber label on an Android tablet', async () => {
    mockWindow.width = 1280;
    mockWindow.height = 800;
    const journey = reworkLoop();
    journey.links = eightStages().links.map((linkOf) => ({ ...linkOf, stageMissionId: 'build' }));
    await show(journey);
    expect(ids('mission-flow-main')).toEqual(['request', 'run:build:1', 'run:judge:1', 'run:build1:1', 'run:judge1:1', 'result']);
    expect(within(screen.getByTestId('flow-handover-run:build1:1')).getByText(/Sent back/)).toBeTruthy();
    expect(indentOf('run:build1:1')).toBeGreaterThan(indentOf('run:build:1'));
  });

  it('keeps the two columns beside the mission list on an Android tablet in portrait', async () => {
    mockWindow.width = 800;
    mockWindow.height = 1280;
    api.getMissionFlow.mockResolvedValue(eightStages());
    await renderScreen(<PaneWidthContext.Provider value={434}><MissionFlowTab mission={missionOf(eightStages().stages[2])} onOpen={jest.fn()} /></PaneWidthContext.Provider>);
    await screen.findByTestId('flow-numbers');
    expect(ids('mission-flow-linked')).toEqual(['link:p1', 'link:c1']);
  });

  it('shows one column without linked missions, and the phone keeps its list', async () => {
    mockWindow.width = 1366;
    mockWindow.height = 1024;
    await show();
    expect(screen.getByTestId('mission-flow-list')).toBeTruthy();
    expect(screen.queryByTestId('mission-flow-columns')).toBeNull();
  });

  it('opens a step in a large centered sheet with its sections side by side', async () => {
    mockWindow.width = 1366;
    mockWindow.height = 1024;
    await show(singleWithMarkdown(), 'build');
    const sheet = await openStep('run:build:1');
    const style = StyleSheet.flatten(sheet.props.style) as { width?: number; height?: string };
    expect(style.width).toBeGreaterThan(1000);
    expect(style.height).toBe('92%');
    expect(StyleSheet.flatten(screen.getByTestId('flow-section-inputs').props.style)).toMatchObject({ flexBasis: '48%' });
  });
});

describe('the step sheet', () => {
  it('has Inputs, Output, Telemetry and Result, with the brief and the summary drawn as markdown', async () => {
    await show(singleWithMarkdown(), 'build');
    const sheet = await openStep('run:build:1');
    expect(StyleSheet.flatten(sheet.props.style)).toMatchObject({ flex: 1 });
    expect(screen.getByTestId('flow-step-title').props.children).toBe('Backend Engineer');
    for (const name of ['inputs', 'output', 'telemetry', 'result']) expect(screen.getByTestId(`flow-section-${name}`)).toBeTruthy();
    await waitFor(() => expect(within(screen.getByTestId('flow-section-inputs')).getByText('Brief of build')).toBeTruthy());
    const output = within(screen.getByTestId('flow-section-output'));
    expect(output.getByText('off by one')).toBeTruthy();
    expect(output.queryByText(/\*\*/)).toBeNull();
    expect(within(screen.getByTestId('flow-section-telemetry')).getByText('Ada')).toBeTruthy();
    expect(api.getMission).toHaveBeenCalledWith('build');
    expectAccessible(screen.root);
  });

  it('copies a section with its markdown as written', async () => {
    await show(singleWithMarkdown(), 'build');
    await openStep('run:build:1');
    await waitFor(() => expect(within(screen.getByTestId('flow-section-inputs')).getByText('Brief of build')).toBeTruthy());
    expect(screen.getByTestId('flow-copy-output').props.accessibilityLabel).toBe('Copy Output');
    await act(async () => { fireEvent.press(screen.getByTestId('flow-copy-output')); });
    expect(mockCopy).toHaveBeenCalledTimes(1);
    const copied = mockCopy.mock.calls[0][0];
    expect(copied).toContain('## Output');
    expect(copied).toContain(SUMMARY);
    expect(copied).toContain('Commit: abcdef123456');
    await act(async () => { fireEvent.press(screen.getByTestId('flow-copy-inputs')); });
    expect(mockCopy.mock.calls[1][0]).toContain('# Brief of build\n\nKeep **every** row.');
  });

  it('opens the run log from Telemetry, scrollable, with its own copy and a way back', async () => {
    await show(singleWithMarkdown(), 'build');
    await openStep('run:build:1');
    await act(async () => { fireEvent.press(screen.getByTestId('flow-open-log')); });
    expect(api.getMissionLog).toHaveBeenCalledWith('build', FLOW_LOG_LINES);
    expect(await screen.findByTestId('flow-page-scroll-log')).toBeTruthy();
    expect(screen.getByTestId('flow-page-text-log').props.children).toBe('step 1\nstep 2 done');
    expect(screen.getByTestId('flow-step-title').props.children).toBe('Log: Backend Engineer');
    await act(async () => { fireEvent.press(screen.getByTestId('flow-page-copy-log')); });
    expect(mockCopy).toHaveBeenCalledWith('step 1\nstep 2 done');
    await act(async () => { fireEvent.press(screen.getByTestId('flow-page-back')); });
    expect(screen.queryByTestId('flow-page-log')).toBeNull();
    expect(screen.getByTestId('flow-section-telemetry')).toBeTruthy();
  });

  it('fades in instead of sliding under Reduce Motion', async () => {
    (AccessibilityInfo as jest.Mocked<typeof AccessibilityInfo>).isReduceMotionEnabled.mockResolvedValue(true);
    await show(singleWithMarkdown(), 'build');
    await openStep('run:build:1');
    await waitFor(() => expect(StyleSheet.flatten(screen.getByTestId('modal-content-layer').props.style).transform).toBeUndefined());
    (AccessibilityInfo as jest.Mocked<typeof AccessibilityInfo>).isReduceMotionEnabled.mockResolvedValue(false);
  });

  it('closes with the X in its header', async () => {
    await show(singleWithMarkdown(), 'build');
    await openStep('run:build:1');
    const close = screen.getByTestId('flow-step-close');
    expect(close.props.accessibilityLabel).toBe('Close');
    expect(close.props.accessibilityRole).toBe('button');
    await act(async () => { fireEvent.press(close); });
    expect(screen.queryByTestId('flow-step-sheet')).toBeNull();
    expect(card('run:build:1')).toBeTruthy();
  });

  it('shows who asked and the brief for the request, and how it ended for the result', async () => {
    await show(journey([stage('build', { employeeName: 'Backend Engineer', duty: 'Build', status: 'Failed', failureReason: 'The tests still fail.' })]), 'build');
    await openStep('request');
    expect(within(screen.getByTestId('flow-section-inputs')).getByText('Grace Hopper')).toBeTruthy();
    // The brief on the card is cut, so the sheet reads the whole one from the first stage.
    await waitFor(() => expect(within(screen.getByTestId('flow-section-output')).getByText('Brief of build')).toBeTruthy());
    expect(within(card('request')).getByText(/The export drops the last row/)).toBeTruthy();
    await act(async () => { fireEvent.press(screen.getByTestId('flow-step-close')); });
    await openStep('result');
    expect(within(screen.getByTestId('flow-section-result')).getByText('Failed')).toBeTruthy();
    expect(within(screen.getByTestId('flow-section-result')).getByText('The tests still fail.')).toBeTruthy();
  });
});
