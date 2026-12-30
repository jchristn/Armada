import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router-dom';
import type { Voyage, VoyageFlow, WebSocketMessage } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../../i18n/runtime';
import { installDialogEnhancer } from '../../../lib/dialogA11y';
import { minute, missionOf, reworkLoop, stage, tierUpAndRescue, usage } from '../../../test/missionFlowFixtures';
import { mission, voyageFlow } from '../../../test/voyageFlowFixtures';
import VoyageFlowView from './VoyageFlowView';

const api = vi.hoisted(() => ({
  getVoyageFlow: vi.fn(), getMissionFlow: vi.fn(), getMission: vi.fn(), listMissionSubmissions: vi.fn(), listHandoffArtifacts: vi.fn(), getMissionWaits: vi.fn(), enumerateArtifacts: vi.fn(),
  getMissionInstructions: vi.fn(), getMissionDiff: vi.fn(), getMissionLog: vi.fn(),
}));
vi.mock('armada-ai-client', () => api);
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en', formatDateTime: (value: string) => value, formatRelativeTime: () => 'recently',
};
vi.mock('../../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const live = vi.hoisted(() => ({ refresh: null as null | (() => void), include: null as null | ((message: unknown) => boolean) }));
vi.mock('../../../lib/useLiveRefresh', () => ({ useLiveRefresh: (_types: string[], refresh: () => void, include: (message: unknown) => boolean) => { live.refresh = refresh; live.include = include; } }));

const page = (objects: unknown[]) => ({ objects, totalRecords: objects.length });
const voyage = (overrides: Partial<Voyage> = {}) => ({ id: 'vyg_1', title: 'Harden the gateway', description: 'Make it safe.', status: 'InProgress', createdUtc: minute(0), completedUtc: null, ...overrides }) as Voyage;

/** Build with a rework, then two that wait for it: one works, one has not started; and one on its own that failed. */
const journey = (): VoyageFlow => voyageFlow([
  mission('build', reworkLoop().stages, { title: 'Add the limiter' }),
  mission('docs', [stage('docs', { employeeName: 'Writer', duty: 'Build', status: 'InProgress', createdUtc: minute(1), startedUtc: minute(41) })], { title: 'Write the guide', parentMissionId: 'build', branchStrategy: 'ContinueParent' }),
  mission('ui', [stage('ui', { employeeName: 'Frontend Engineer', duty: 'Build', status: 'Pending' }), stage('uij', { employeeName: 'Reviewer', duty: 'Judge', status: 'Pending', dependsOnMissionId: 'ui' })], { title: 'Show the limit', parentMissionId: 'docs', branchStrategy: 'ForkFromParent' }),
  mission('lint', [stage('lint', { employeeName: 'Linter', duty: 'Build', status: 'Failed', failureReason: 'No config.', usage: usage(1000, 100) })], { title: 'Lint it' }),
]);
const large = (count: number) => voyageFlow(Array.from({ length: count }, (_, index) => mission(`m${index}`, [stage(`m${index}`, { employeeName: 'Worker', duty: 'Build', status: 'Complete' })], { title: `Part ${index}` })));

function Where() {
  const location = useLocation();
  return <div data-testid="where">{location.pathname}{location.search}{location.hash}</div>;
}
async function show(search = '', props: Partial<Parameters<typeof VoyageFlowView>[0]> = {}) {
  const view = render(<MemoryRouter initialEntries={[`/voyages/vyg_1${search}`]}><VoyageFlowView voyage={voyage()} {...props} /><Where /></MemoryRouter>);
  await screen.findByTestId('flow-stats');
  return view;
}
const node = (id: string) => document.querySelector<HTMLElement>(`[data-flow-node="${id}"]`)!;
const stat = (key: string) => document.querySelector<HTMLElement>(`[data-stat="${key}"]`)!;
const section = (name: string) => document.querySelector<HTMLElement>(`[data-section="${name}"]`)!;

beforeEach(() => {
  vi.clearAllMocks();
  api.getVoyageFlow.mockReset().mockResolvedValue(journey());
  api.getMission.mockImplementation(async (id: string) => missionOf(stage(id)));
  api.listMissionSubmissions.mockResolvedValue([]);
  api.listHandoffArtifacts.mockResolvedValue(page([]));
  api.getMissionWaits.mockResolvedValue(page([]));
  api.enumerateArtifacts.mockResolvedValue(page([]));
  api.getMissionLog.mockResolvedValue({ log: 'the log line', lines: 1, totalLines: 1 });
});

describe('VoyageFlowView', () => {
  it('draws who asked, every mission with every step, the order between them and the result, in one read', async () => {
    await show();
    for (const id of ['request', 'mission:build', 'run:build:1', 'run:judge:1', 'run:build1:1', 'run:judge1:1', 'mission:docs', 'run:docs:1', 'mission:ui', 'run:ui:1', 'run:uij:1', 'mission:lint', 'run:lint:1', 'result']) expect(node(id)).toBeInTheDocument();
    for (const [from, to] of [['request', 'mission:build'], ['mission:build', 'mission:docs'], ['mission:docs', 'mission:ui'], ['request', 'mission:lint']]) expect(document.querySelector(`[data-flow-edge="${from}>${to}"]`)).toHaveClass('is-between');
    expect(document.querySelector('[data-flow-edge="mission:build>mission:lint"]')).toBeNull();
    expect(document.querySelector('[data-kind="rework"]')).toHaveClass('is-back');
    expect(node('run:ui:1')).toHaveTextContent('Not started');
    expect(node('mission:docs')).toHaveTextContent('continues parent');
    expect(node('mission:ui')).toHaveTextContent('forks from parent');
    expect(node('request')).toHaveTextContent('Make it safe.');
    expect(node('result')).toHaveTextContent('1 of 4 missions done');
    expect(document.querySelectorAll('[data-flow-frame]')).toHaveLength(4);
    expect(api.getVoyageFlow).toHaveBeenCalledTimes(1);
    expect(api.getMissionFlow).not.toHaveBeenCalled();
    expect(api.getMission).not.toHaveBeenCalled();
  });

  it('counts the missions, adds up what was recorded and shows the running ones against the limit', async () => {
    await show('', { missionLimit: 4 });
    expect(stat('done')).toHaveTextContent('1 of 4');
    expect(stat('running')).toHaveTextContent('1');
    expect(stat('failed')).toHaveTextContent('1');
    expect(stat('waiting')).toHaveTextContent('1');
    expect(stat('tokensIn')).toHaveTextContent('301K');
    expect(stat('cost')).toHaveTextContent('$3.00');
    expect(screen.getByText('1 / 4 running')).toBeInTheDocument();
  });

  it('never shows what was not recorded as zero', async () => {
    api.getVoyageFlow.mockResolvedValue(voyageFlow([mission('a', [stage('a', { status: 'Pending' })])]));
    await show('', { missionLimit: 0 });
    for (const key of ['tokensIn', 'tokensOut', 'cost']) expect(stat(key)).toHaveTextContent('Not recorded');
    expect(screen.getByText('0 running (no limit)')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Collapse all' })).toBeNull();
  });

  it('draws a tier-up and a rescue in the mission they belong to', async () => {
    api.getVoyageFlow.mockResolvedValue(voyageFlow([mission('build', tierUpAndRescue().stages)]));
    await show();
    expect(document.querySelector('[data-kind="tierUp"]')).toBeInTheDocument();
    expect(document.querySelector('[data-kind="rescue"]')).toBeInTheDocument();
    expect(document.querySelectorAll('[data-flow-frame]')).toHaveLength(1);
  });

  it('opens a step in the same dialog, keeps it in the address, and Escape closes only the top dialog', async () => {
    const uninstall = installDialogEnhancer();
    onTestFinished(() => uninstall());
    await show('#flow');
    node('run:judge:1').focus();
    fireEvent.click(node('run:judge:1'));
    const dialog = await screen.findByRole('dialog', { name: 'Reviewer' });
    expect(dialog).toHaveClass('mflow-modal');
    expect(screen.getByTestId('where')).toHaveTextContent('/voyages/vyg_1?step=run%3Ajudge%3A1#flow');
    for (const name of ['inputs', 'output', 'telemetry', 'result']) expect(section(name)).toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Log' }));
    expect(await screen.findByText('the log line')).toBeInTheDocument();
    fireEvent.keyDown(document.activeElement ?? document.body, { key: 'Escape' });
    await waitFor(() => expect(screen.queryByText('the log line')).toBeNull());
    expect(screen.getByRole('dialog', { name: 'Reviewer' })).toBeInTheDocument();
    fireEvent.keyDown(dialog, { key: 'Escape' });
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(screen.getByTestId('where')).toHaveTextContent('/voyages/vyg_1#flow');
    expect(node('run:judge:1')).toHaveFocus();
  });

  it('opens the step in the address, a handover, the request and the result', async () => {
    await show('?step=run%3Aui%3A1');
    expect(await screen.findByRole('dialog', { name: 'Frontend Engineer' })).toBeInTheDocument();
    fireEvent.click(document.querySelector('[data-flow-edge="run:judge:1>run:build1:1"] .mflow-edge-hit')!);
    expect(await screen.findByRole('dialog', { name: 'Reviewer to Backend Engineer' })).toBeInTheDocument();
    fireEvent.click(node('request'));
    expect(within(await screen.findByRole('dialog', { name: 'Request' })).getByRole('link', { name: 'Show the limit' })).toHaveAttribute('href', '/missions/ui#flow');
    fireEvent.click(node('result'));
    const result = await screen.findByRole('dialog', { name: 'Result' });
    expect(within(result).getByText('1 of 4 missions done')).toBeInTheDocument();
    expect(within(result).getByText('No config.')).toBeInTheDocument();
    await act(async () => undefined);
  });

  it('leads from a heading to the flow of that mission, and an arrow between missions opens nothing', async () => {
    await show();
    expect(node('mission:docs')).toHaveAttribute('href', '/missions/docs#flow');
    expect(node('mission:docs')).toHaveAccessibleName('Write the guide. In progress. continues parent');
    fireEvent.click(document.querySelector('[data-flow-edge="mission:build>mission:docs"] .mflow-edge-hit')!);
    expect(screen.queryByRole('dialog')).toBeNull();
  });

  it('collapses a mission to one card with a status per step, and all of them', async () => {
    await show();
    const toggle = screen.getByRole('button', { name: 'Collapse Add the limiter' });
    expect(toggle).toHaveAttribute('aria-expanded', 'true');
    fireEvent.click(toggle);
    expect(node('run:build:1')).toBeNull();
    expect(node('mission:build').querySelectorAll('.mflow-step')).toHaveLength(4);
    expect(node('mission:build')).toHaveAccessibleName(/Backend Engineer: Work produced.*Reviewer: Sent back/);
    expect(screen.getByRole('button', { name: 'Expand Add the limiter' })).toHaveAttribute('aria-expanded', 'false');
    fireEvent.click(screen.getByRole('button', { name: 'Collapse all' }));
    expect(document.querySelectorAll('[data-flow-node^="run:"]')).toHaveLength(0);
    fireEvent.click(screen.getByRole('button', { name: 'Expand all' }));
    expect(node('run:build:1')).toBeInTheDocument();
  });

  it('shows the status of every step of a long collapsed mission', async () => {
    const steps = Array.from({ length: 12 }, (_, index) => stage(`s${index}`, { employeeName: `Step ${index}`, duty: 'Build', status: index === 5 ? 'Failed' : index > 5 ? 'Pending' : 'Complete', dependsOnMissionId: index ? `s${index - 1}` : null }));
    for (const count of [6, 12]) {
      api.getVoyageFlow.mockResolvedValue(voyageFlow([mission('s0', steps.slice(0, count), { title: 'Long one' }), mission('b', [stage('b')])]));
      const view = await show();
      fireEvent.click(screen.getByRole('button', { name: 'Collapse Long one' }));
      const shown = [...node('mission:s0').querySelectorAll<HTMLElement>('.mflow-step')];
      expect(shown).toHaveLength(count);
      expect(shown.map((one) => one.dataset.tone).slice(0, 6)).toEqual(['done', 'done', 'done', 'done', 'done', 'failed']);
      expect(shown[5]).toHaveAttribute('title', 'Step 5: Failed');
      expect(node('mission:s0').querySelector('.mflow-steps')).not.toHaveTextContent('+');
      view.unmount();
    }
  });

  it('opens a step of a collapsed mission from the list and returns to its card', async () => {
    await show();
    fireEvent.click(screen.getByRole('button', { name: 'Collapse Write the guide' }));
    const list = screen.getByText('Missions and steps as a list').closest('details')!;
    expect(list).toHaveTextContent('Starts after Add the limiter');
    fireEvent.click(within(list).getByRole('button', { name: /^Writer/, hidden: true }));
    const dialog = await screen.findByRole('dialog', { name: 'Writer' });
    expect(node('mission:docs')).toHaveClass('is-selected');
    fireEvent.keyDown(dialog, { key: 'Escape' });
    await waitFor(() => expect(node('mission:docs')).toHaveFocus());
  });

  it('starts a large voyage collapsed, except the mission of a linked step, and says what is left out', async () => {
    api.getVoyageFlow.mockResolvedValue({ ...large(12), missionCount: 40, truncated: true });
    await show('?step=run%3Am3%3A1');
    expect(document.querySelectorAll('[data-flow-node^="mission:"]')).toHaveLength(12);
    expect(document.querySelectorAll('[data-flow-node^="run:"]')).toHaveLength(1);
    expect(node('run:m3:1')).toBeInTheDocument();
    expect(screen.getByText(/^12 of 40 missions are shown/)).toBeInTheDocument();
    expect(stat('done')).toHaveTextContent('12 of 40');
    await act(async () => undefined);
  });

  it('is walked with the arrow keys and has one stop for Tab, with the button of the heading after it', async () => {
    await show();
    expect(document.querySelectorAll('[data-flow-node][tabindex="0"]')).toHaveLength(1);
    node('request').focus();
    fireEvent.keyDown(node('request'), { key: 'ArrowRight' });
    expect(node('mission:build')).toHaveFocus();
    expect(document.querySelectorAll('[data-flow-toggle][tabindex="0"]')).toHaveLength(1);
    expect(screen.getByRole('button', { name: 'Collapse Add the limiter' })).toHaveAttribute('tabindex', '0');
    fireEvent.keyDown(node('mission:build'), { key: 'ArrowDown' });
    expect(node('run:build:1')).toHaveFocus();
  });

  it('reads again on an event of this voyage and keeps the selection, the zoom, the place and what is collapsed', async () => {
    await show();
    fireEvent.click(screen.getByRole('button', { name: 'Collapse Lint it' }));
    fireEvent.click(node('run:docs:1'));
    fireEvent.click(screen.getByRole('button', { name: 'Zoom in' }));
    const canvas = document.querySelector<HTMLElement>('.mflow-canvas')!;
    const zoom = canvas.dataset.zoom;
    canvas.scrollLeft = 321;
    const event = (data: unknown) => ({ type: 'mission.changed', data } as WebSocketMessage);
    expect(live.include!(event({ id: 'other', voyageId: 'vyg_2' }))).toBe(false);
    expect(live.include!(event({ id: 'new', voyageId: 'vyg_1' }))).toBe(true);
    expect(live.include!(event({ missionId: 'judge1' }))).toBe(true);
    const next = journey();
    next.missions[1].stages[0] = { ...next.missions[1].stages[0], status: 'Complete' };
    next.missions.push(...large(9).missions);
    api.getVoyageFlow.mockResolvedValue({ ...next, missionCount: next.missions.length });
    await act(async () => live.refresh!());
    expect(node('run:docs:1')).toHaveAttribute('data-tone', 'done');
    expect(node('run:docs:1')).toHaveAttribute('aria-pressed', 'true');
    expect(node('run:lint:1')).toBeNull();
    expect(node('run:build:1')).toBeInTheDocument();
    expect(node('run:m8:1')).toBeInTheDocument();
    expect(canvas.dataset.zoom).toBe(zoom);
    expect(canvas.scrollLeft).toBe(321);
    api.getVoyageFlow.mockRejectedValue(new Error('gone'));
    await act(async () => live.refresh!());
    expect(node('run:docs:1')).toBeInTheDocument();
    expect(screen.getByText(/may be out of date: gone/)).toBeInTheDocument();
  });

  it('reads once more, not once per event, when events come while it reads', async () => {
    await show();
    let finish: (value: VoyageFlow) => void = () => undefined;
    api.getVoyageFlow.mockImplementationOnce(() => new Promise((resolve) => { finish = resolve; }));
    await act(async () => { live.refresh!(); live.refresh!(); live.refresh!(); });
    expect(api.getVoyageFlow).toHaveBeenCalledTimes(2);
    await act(async () => finish(journey()));
    expect(api.getVoyageFlow).toHaveBeenCalledTimes(3);
  });

  it('says that it could not be read and tries again', async () => {
    api.getVoyageFlow.mockRejectedValueOnce(new Error('offline'));
    render(<MemoryRouter><VoyageFlowView voyage={voyage()} /></MemoryRouter>);
    expect(await screen.findByText('The voyage could not be read: offline')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByTestId('flow-stats')).toBeInTheDocument();
    expect(screen.queryByText(/could not be read/)).toBeNull();
  });

  it('says that a voyage has no missions', async () => {
    api.getVoyageFlow.mockResolvedValue(voyageFlow([]));
    render(<MemoryRouter><VoyageFlowView voyage={voyage()} /></MemoryRouter>);
    expect(await screen.findByText('No missions in this voyage.')).toBeInTheDocument();
    expect(document.querySelector('.mflow-canvas')).toBeNull();
  });
});
