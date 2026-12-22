import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router-dom';
import type { MissionFlow, WebSocketMessage } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../../i18n/runtime';
import { eightStages, flow, link, missionOf, reworkLoop, singleStage, stage, tierUpAndRescue } from '../../../test/missionFlowFixtures';
import MissionFlowView from './MissionFlowView';
import { sectionText } from './FlowPanel';

const api = vi.hoisted(() => ({
  getMissionFlow: vi.fn(), getMission: vi.fn(), listMissionSubmissions: vi.fn(), listHandoffArtifacts: vi.fn(), getMissionWaits: vi.fn(), enumerateArtifacts: vi.fn(),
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

function Where() {
  const location = useLocation();
  return <div data-testid="where">{location.pathname}{location.search}{location.hash}</div>;
}

async function show(journey: MissionFlow, missionId = journey.missionId, search = '') {
  const viewed = journey.stages.find((candidate) => candidate.missionId === missionId)!;
  const view = render(<MemoryRouter initialEntries={[`/missions/${missionId}${search}#flow`]}><MissionFlowView mission={missionOf(viewed)} /><Where /></MemoryRouter>);
  await screen.findByTestId('flow-stats');
  return view;
}
const node = (id: string) => document.querySelector<HTMLElement>(`[data-flow-node="${id}"]`)!;
const section = (name: string) => document.querySelector<HTMLElement>(`[data-section="${name}"]`)!;

beforeEach(() => {
  vi.clearAllMocks();
  api.getMission.mockImplementation(async (id: string) => missionOf(stage(id), { playbookSnapshots: [{ fileName: 'STYLE.md', content: 'x', description: null, deliveryMode: 'InlineFullContent' }] as never }));
  api.listMissionSubmissions.mockResolvedValue([]);
  api.listHandoffArtifacts.mockResolvedValue(page([]));
  api.getMissionWaits.mockResolvedValue(page([]));
  api.enumerateArtifacts.mockResolvedValue(page([]));
  api.getMissionInstructions.mockResolvedValue({ fileName: 'CLAUDE.md', content: 'Read this first.' });
  api.getMissionDiff.mockResolvedValue({ diff: '' });
  api.getMissionLog.mockResolvedValue({ log: 'line', lines: 1, totalLines: 1 });
});

describe('MissionFlowView', () => {
  it('shows the whole journey from a middle stage and marks that stage', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    await show(reworkLoop(), 'judge');
    expect(api.getMissionFlow).toHaveBeenCalledWith('judge');
    for (const id of ['request', 'run:build:1', 'run:judge:1', 'run:build1:1', 'run:judge1:1', 'result']) expect(node(id)).toBeInTheDocument();
    expect(node('run:judge:1')).toHaveAttribute('aria-current', 'step');
    expect(document.querySelectorAll('[data-flow-node][aria-current]')).toHaveLength(1);
    expect(document.querySelector('[data-kind="rework"]')).toHaveClass('is-back');
    expect(document.querySelector('[data-flow-edge="run:build:1>run:judge:1"]')).toHaveClass('is-forward');
    expect(screen.getByRole('button', { name: /Sent back\s*2 findings/ })).toBeInTheDocument();
  });

  it('tells status in words and with an icon, and shows captain, time, tokens and cost', async () => {
    api.getMissionFlow.mockResolvedValue(singleStage());
    await show(singleStage());
    const card = within(node('run:build:1'));
    expect(card.getByText('Complete').querySelector('svg')).not.toBeNull();
    expect(card.getByText('Ada, opus')).toBeInTheDocument();
    expect(card.getByText(/129K, \$1\.25/)).toBeInTheDocument();
    expect(node('run:build:1')).toHaveAccessibleName(/Backend Engineer\. Build\. Complete\. Captain: Ada\. Model: opus\. Time: .*Tokens: 129K/);
    expect(node('result')).toHaveTextContent('Landed');
    expect(node('result')).toHaveTextContent('abcdef1');
  });

  it('numbers the runs of a stage and shows a missing record as such', async () => {
    api.getMissionFlow.mockResolvedValue(tierUpAndRescue());
    await show(tierUpAndRescue());
    expect(node('run:build:1')).toHaveTextContent('Run 1 of 2');
    expect(node('run:rescue:1')).toHaveTextContent('Not recorded');
    expect(document.querySelector('[data-stat="cost"]')).toHaveTextContent('Not recorded');
  });

  it('draws a pending stage without numbers and a stage without an employee', async () => {
    const journey = flow([stage('a', { status: 'InProgress' }), stage('b', { status: 'Pending', dependsOnMissionId: 'a', duty: 'Judge' })]);
    api.getMissionFlow.mockResolvedValue(journey);
    await show(journey);
    expect(node('run:a:1')).toHaveTextContent('Unassigned');
    expect(node('run:b:1')).toHaveAttribute('data-tone', 'pending');
    expect(node('run:b:1')).not.toHaveTextContent('Tokens');
  });

  it('links to parents and children', async () => {
    const journey = { ...singleStage(), links: [link('msn_p', 'Parent'), link('msn_c', 'Child')], linkCount: 2 };
    api.getMissionFlow.mockResolvedValue(journey);
    await show(journey);
    expect(node('link:msn_p')).toHaveAttribute('href', '/missions/msn_p#flow');
    expect(node('link:msn_c')).toHaveTextContent('Child mission');
  });

  it('opens a dialog with four sections and only then reads the details; the heavy ones wait for their button', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    api.listMissionSubmissions.mockResolvedValue([{ missionId: 'judge', kind: 'Verdict', submission: { kind: 'Verdict', verdict: { verdict: 'NEEDS_REVISION', summary: 'Add a test.', findings: [{ file: 'a.cs', line: 4, severity: 'Blocking', scenario: 'It throws.', requiredFix: null }] } } }]);
    await show(reworkLoop(), 'build');
    expect(api.getMission).not.toHaveBeenCalled();
    expect(api.listMissionSubmissions).not.toHaveBeenCalled();
    fireEvent.click(node('run:judge:1'));
    expect(await screen.findByText('Add a test.')).toBeInTheDocument();
    for (const name of ['inputs', 'output', 'telemetry', 'result']) expect(section(name)).toBeInTheDocument();
    expect(section('inputs')).toHaveTextContent('Full brief of judge');
    expect(section('inputs')).toHaveTextContent('STYLE.md');
    expect(section('result')).toHaveTextContent('NEEDS_REVISION');
    expect(section('result')).toHaveTextContent('a.cs:4 It throws.');
    expect(screen.getByRole('link', { name: 'Open the mission page of this stage' })).toHaveAttribute('href', '/missions/judge');
    expect(screen.getByTestId('where')).toHaveTextContent('/missions/build?step=run%3Ajudge%3A1#flow');
    for (const heavy of [api.getMissionInstructions, api.getMissionDiff, api.getMissionLog]) expect(heavy).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Instructions' }));
    await waitFor(() => expect(api.getMissionInstructions).toHaveBeenCalledWith('judge'));
    expect(await screen.findByText('Read this first.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Diff' }));
    fireEvent.click(screen.getByRole('button', { name: 'Log' }));
    await waitFor(() => expect(api.getMissionDiff).toHaveBeenCalledWith('judge'));
    expect(api.getMissionLog).toHaveBeenCalled();
    // The viewers open at the top of the page, not inside the step dialog, so they join the dialog stack and Escape closes only them.
    const overlay = await waitFor(() => { const found = document.querySelector('.viewer-overlay'); expect(found).not.toBeNull(); return found!; });
    expect(screen.getByRole('dialog', { name: 'Reviewer' }).contains(overlay)).toBe(false);
  });

  it('draws the brief and the summary as markdown, and copies each section with the markdown as written', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    api.getMission.mockImplementation(async (id: string) => missionOf(stage(id), { description: '# Plan\n\n- **Return 0** for an empty cart' }));
    await show(reworkLoop(), 'build', '?step=run%3Ajudge%3A1');
    const dialog = await screen.findByRole('dialog', { name: 'Reviewer' });
    await waitFor(() => expect(within(section('inputs')).getByRole('heading', { name: 'Plan' })).toBeInTheDocument());
    expect(within(section('inputs')).getByText('Return 0').tagName).toBe('STRONG');
    for (const name of ['inputs', 'output', 'telemetry', 'result']) expect(section(name).querySelector('.mflow-section-head .copy-btn')).not.toBeNull();
    const text = sectionText(section('inputs'));
    expect(text).toContain('# Plan\n\n- **Return 0** for an empty cart');
    expect(text).toMatch(/^Received from: /m);
    expect(text).not.toContain('Instructions');
    expect(within(dialog).getByRole('button', { name: 'Log' })).toBeInTheDocument();
  });

  it('opens a handover, the request and the result', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    await show(reworkLoop());
    fireEvent.click(screen.getByRole('button', { name: /Sent back\s*2 findings/ }));
    expect(screen.getByRole('heading', { name: 'Reviewer to Backend Engineer' })).toBeInTheDocument();
    for (const id of ['request', 'result']) {
      fireEvent.click(node(id));
      for (const name of ['inputs', 'output', 'telemetry', 'result']) expect(section(name)).toBeInTheDocument();
    }
    await act(async () => undefined);
  });

  it('opens the step in the address', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    await show(reworkLoop(), 'build', '?step=run%3Ajudge1%3A1');
    expect(await screen.findByRole('dialog', { name: 'Reviewer' })).toHaveTextContent('Inputs');
  });

  it('is walked with the arrow keys, one stop for Tab, and Escape closes the dialog and returns to the card', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    await show(reworkLoop());
    expect(document.querySelectorAll('[data-flow-node][tabindex="0"]')).toHaveLength(1);
    node('run:build:1').focus();
    fireEvent.keyDown(node('run:build:1'), { key: 'ArrowRight' });
    expect(node('run:judge:1')).toHaveFocus();
    expect(node('run:judge:1')).toHaveAttribute('tabindex', '0');
    fireEvent.click(node('run:judge:1'));
    const dialog = await screen.findByRole('dialog', { name: 'Reviewer' });
    expect(dialog).toHaveAttribute('aria-modal', 'true');
    expect(dialog.classList.contains('mflow-modal')).toBe(true);
    await waitFor(() => expect(dialog.contains(document.activeElement)).toBe(true));
    fireEvent.keyDown(document.activeElement ?? dialog, { key: 'Escape' });
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(node('run:judge:1')).toHaveFocus();
  });

  it('has the same steps and handovers as a list', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    await show(reworkLoop());
    const list = screen.getByText('Steps as a list').closest('details')!;
    expect(list.querySelectorAll('ol > li')).toHaveLength(6);
    expect(list).toHaveTextContent('To Backend Engineer: Sent back, NEEDS_REVISION, 2 findings');
  });

  it('shows a bar per stage and opens the stage from it', async () => {
    api.getMissionFlow.mockResolvedValue(eightStages());
    await show(eightStages());
    const time = within(screen.getByTestId('flow-time'));
    expect(time.getAllByRole('button')).toHaveLength(8);
    fireEvent.click(time.getByRole('button', { name: /Architect/ }));
    expect(node('run:s1:1')).toHaveAttribute('aria-pressed', 'true');
    await act(async () => undefined);
  });

  it('draws the one stage it knows when the journey cannot be read, and tries again', async () => {
    api.getMissionFlow.mockRejectedValueOnce(new Error('offline')).mockResolvedValue(reworkLoop());
    await show(reworkLoop(), 'judge');
    expect(screen.getByRole('status')).toHaveTextContent('Only this stage is shown, because the whole journey could not be read: offline');
    expect(node('run:judge:1')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Retry' }));
    await waitFor(() => expect(node('run:build1:1')).toBeInTheDocument());
    expect(screen.queryByText(/Only this stage/)).toBeNull();
  });

  it('keeps the graph and the other sections when one read of the panel fails', async () => {
    api.getMissionFlow.mockResolvedValue(reworkLoop());
    api.listMissionSubmissions.mockRejectedValue(new Error('no luck'));
    await show(reworkLoop());
    fireEvent.click(node('run:judge:1'));
    expect((await screen.findAllByText('Could not be read: no luck')).length).toBeGreaterThan(0);
    expect(section('inputs')).toHaveTextContent('Full brief of judge');
    expect(node('result')).toBeInTheDocument();
  });

  it('reads again on an event of this journey and keeps the selection, the zoom and the place', async () => {
    api.getMissionFlow.mockResolvedValue(eightStages());
    await show(eightStages(), 's2');
    fireEvent.click(node('run:s3:1'));
    fireEvent.click(screen.getByRole('button', { name: 'Zoom in' }));
    const canvas = document.querySelector<HTMLElement>('.mflow-canvas')!;
    const zoom = canvas.dataset.zoom;
    canvas.scrollLeft = 321;
    const event = (data: unknown) => ({ type: 'mission.changed', data } as WebSocketMessage);
    expect(live.include!(event({ id: 'other' }))).toBe(false);
    expect(live.include!(event({ missionId: 's4' }))).toBe(true);
    const next = eightStages();
    next.stages[4] = { ...next.stages[4], status: 'WorkProduced' };
    api.getMissionFlow.mockResolvedValue(next);
    await act(async () => live.refresh!());
    expect(node('run:s4:1')).toHaveAttribute('data-tone', 'done');
    expect(node('run:s3:1')).toHaveAttribute('aria-pressed', 'true');
    expect(canvas.dataset.zoom).toBe(zoom);
    expect(canvas.scrollLeft).toBe(321);
    api.getMissionFlow.mockRejectedValue(new Error('gone'));
    await act(async () => live.refresh!());
    expect(node('run:s7:1')).toBeInTheDocument();
    expect(screen.getByText(/may be out of date: gone/)).toBeInTheDocument();
  });
});
