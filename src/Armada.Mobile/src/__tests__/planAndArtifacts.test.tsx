/** AG-6.26: the slices of a plan where a person approves them, artifacts in a viewer, and missions without a repository. */
import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { Artifact, InboxItem, Mission, PlanFitReport, SliceFit } from 'armada-ai-client/types/models';
import { ApprovalCard } from '../components/approvals/ApprovalCard';
import { FIRST_SLICES, PlanSlices } from '../components/plan/PlanSlices';
import { ArtifactScreen } from '../screens/artifacts/ArtifactScreen';
import { MissionDetail } from '../screens/operations/MissionDetail';
import { shareDownload } from '../platform/files';
import { page } from '../test/operationsClient';
import { setMockParams } from '../test/routerMock';
import { renderScreen } from '../test/screen';

jest.mock('armada-ai-client', () => ({
  ...require('../test/operationsClient').operationsClientMockFactory(),
  listCheckRuns: jest.fn(async () => ({ objects: [], totalRecords: 0 })),
  listDeployments: jest.fn(async () => ({ objects: [], totalRecords: 0 })),
  getPlanFit: jest.fn(), enumerateArtifacts: jest.fn(), getArtifact: jest.fn(), downloadArtifact: jest.fn(), getRuntimeLogin: jest.fn(),
}));
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());
jest.mock('../platform/files', () => ({ ...jest.requireActual('../platform/files'), shareDownload: jest.fn(async () => undefined) }));

const api = client as jest.Mocked<typeof client>;

function slice(number: number, over: Partial<SliceFit> = {}): SliceFit {
  return {
    slice: number, title: `Part ${number}`, duty: 'Build', employeeId: 'emp_1', employeeName: 'Ada', chosenBy: 'Planner', captainTarget: null, tier: 'Standard', estimate: { files: 2, steps: 8, contextTokens: 12000 }, verifier: 'Grace',
    limit: { maxFiles: 5, maxSteps: 20, maxContextTokens: 60000 }, result: 'Fits', reasons: [], candidateCaptainIds: [], ...over,
  } as unknown as SliceFit;
}

const report = (slices: SliceFit[], over: Partial<PlanFitReport> = {}): PlanFitReport => ({ planId: 'msn_1', contractVersion: 1, fits: slices.every((s) => s.result === 'Fits'), result: 'Fits', slices, findings: [], contractErrors: [], summary: '', ...over });

const artifact = (over: Partial<Artifact> = {}): Artifact => ({
  id: 'art_1', tenantId: 'ten_1', userId: null, employeeId: null, name: 'answer.md', mediaType: 'text/markdown', sizeBytes: 2048, sha256: 'x', origin: 'Mission', runId: null, missionId: 'msn_1', retentionDays: null, expiresUtc: null,
  writtenByAgent: true, createdUtc: '2026-12-01T10:00:00Z', ...over,
});

const mission = (over: Partial<Mission> = {}): Mission => ({ id: 'msn_1', title: 'Work', description: 'Do it', status: 'InProgress', priority: 100, mode: 'Implementation', duty: 'Build', vesselId: 'vsl_1', workspaceKind: 'Dock', branchName: 'armada/x', createdUtc: '2026-12-01T10:00:00Z', lastUpdateUtc: '2026-12-01T10:00:00Z', ...over } as Mission);

const PLAN_ITEM = { kind: 'review', severity: 'Warning', title: 'Review: Plan', detail: 'd', entityType: 'mission', entityId: 'msn_1', entityName: 'Plan the work', href: '/missions/msn_1' } as InboxItem;

/** React Native's FileReader, which Node does not have. */
class TestReader {
  result: string | null = null;
  error: Error | null = null;
  onload: (() => void) | null = null;
  onerror: (() => void) | null = null;
  readAsText(blob: Blob): void { void blob.text().then((text) => { this.result = text; this.onload?.(); }); }
  readAsDataURL(blob: Blob): void { void blob.arrayBuffer().then((bytes) => { this.result = `data:;base64,${Buffer.from(bytes).toString('base64')}`; this.onload?.(); }); }
}
(globalThis as unknown as { FileReader: unknown }).FileReader = TestReader;

const missing = () => new client.ApiError('Not found', 404, null);

beforeEach(() => {
  jest.clearAllMocks();
  setMockParams({});
  api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'api' }] as never));
  api.listCaptains.mockResolvedValue(page([{ id: 'cpt_1', name: 'Swift' }] as never));
  api.listUsers.mockResolvedValue(page([]) as never);
  api.getMissionLandingPreview.mockResolvedValue(null as never);
  api.enumerateArtifacts.mockResolvedValue(page([]) as never);
});

describe('the slices of a plan', () => {
  it('say who does each, its size and fit, and explain one that does not fit without a tap', async () => {
    api.getPlanFit.mockResolvedValue(report([
      slice(1, { captainTarget: { kind: 'Captain', captainId: 'cpt_1' } as never }),
      slice(2, { result: 'TooLarge', estimate: { files: 9, steps: 8, contextTokens: 12000 } as never }),
    ]));
    await renderScreen(<PlanSlices missionId="msn_1" />);
    expect(await screen.findByText('1 of 2 slices does not fit')).toBeTruthy();
    expect(await screen.findByText(/Ada \(Build\) \u00b7 .*Swift.* \u00b7 Standard/)).toBeTruthy();
    expect(screen.getAllByText('2 files, 8 steps, 12,000 tokens of context').length).toBe(1);
    expect(screen.getByTestId('slice-2-why')).toHaveTextContent(/It is expected to take 9 files, .* and the limit is 5 files.*Split it/);
    expect(screen.queryByTestId('slice-1-why')).toBeNull();
    const row = screen.getByTestId('slice-1-toggle');
    expect(row.props.accessibilityLabel).toContain('1. Part 1, Fits, Ada (Build)');
    await fireEvent.press(row);
    expect(screen.getByTestId('slice-1-why')).toHaveTextContent(/inside what Ada does reliably/);
    expect(screen.getByTestId('slice-1-more')).toHaveTextContent(/Checked by Grace.*The plan named them/);
  });

  it('keep a long plan short, but never hide a slice that does not fit or a problem', async () => {
    const many = Array.from({ length: 20 }, (_v, i) => slice(i + 1, i === 18 ? { result: 'NoCandidate' } : {}));
    api.getPlanFit.mockResolvedValue(report(many, { findings: [{ slice: 3, field: 'verifier', code: 'VerifierIsAuthor', message: 'Ada cannot check her own work.' }] as never }));
    await renderScreen(<PlanSlices missionId="msn_1" />);
    expect(await screen.findByTestId(`slice-${FIRST_SLICES}`)).toBeTruthy();
    expect(screen.queryByTestId(`slice-${FIRST_SLICES + 1}`)).toBeNull();
    expect(screen.getByTestId('slice-19')).toBeTruthy();
    expect(screen.getByTestId('plan-findings')).toHaveTextContent('Slice 3: Ada cannot check her own work.');
    await fireEvent.press(screen.getByTestId('plan-slices-all'));
    expect(screen.getByTestId('slice-20')).toBeTruthy();
  });

  it('are on the review card of a plan only, with a retry when they cannot be read', async () => {
    api.getMission.mockResolvedValue(mission({ duty: 'Plan' }));
    api.getPlanFit.mockRejectedValueOnce(new client.ApiError('Broken', 500, null)).mockResolvedValue(report([slice(1)]));
    await renderScreen(<ApprovalCard item={PLAN_ITEM} onChanged={jest.fn()} />);
    await fireEvent.press(await screen.findByTestId('plan-slices-retry'));
    expect(await screen.findByText('The slice fits')).toBeTruthy();
  });

  it('are not asked for on the review of other work', async () => {
    api.getMission.mockResolvedValue(mission({ duty: 'Judge' }));
    await renderScreen(<ApprovalCard item={PLAN_ITEM} onChanged={jest.fn()} />);
    await waitFor(() => expect(api.getMission).toHaveBeenCalled());
    await act(async () => undefined);
    expect(api.getPlanFit).not.toHaveBeenCalled();
  });

  it('show nothing while a plan stage has no plan', async () => {
    api.getPlanFit.mockRejectedValue(new client.ApiError('No plan yet', 409, null));
    await renderScreen(<PlanSlices missionId="msn_1" />);
    await waitFor(() => expect(api.getPlanFit).toHaveBeenCalled());
    await waitFor(() => expect(screen.queryByText('Reading who does what...')).toBeNull());
    expect(screen.queryByTestId('plan-slices')).toBeNull();
  });
});

describe('a mission without a repository', () => {
  it('has no repository fields, and its answer is an artifact', async () => {
    api.getMission.mockResolvedValue(mission({ vesselId: null, workspaceKind: 'Scratch', branchName: null, status: 'Complete' }));
    api.enumerateArtifacts.mockResolvedValue(page([artifact()]) as never);
    await renderScreen(<MissionDetail id="msn_1" />);
    expect(await screen.findByTestId('artifact-row-art_1')).toBeTruthy();
    expect(screen.getByText('Files, no repository')).toBeTruthy();
    for (const label of ['Vessel', 'Branch Name', 'Dock', 'PR URL', 'Commit Hash', 'Linked Checks', 'Diff']) expect(screen.queryByText(label)).toBeNull();
    expect(api.getMissionLandingPreview).not.toHaveBeenCalled();
    expect(api.enumerateArtifacts).toHaveBeenCalledWith({ missionId: 'msn_1', maxResults: 10 });
  });

  it('says so when it has no artifact yet, while repository work keeps its fields and no empty list', async () => {
    api.getMission.mockResolvedValue(mission({ vesselId: null, workspaceKind: 'None', branchName: null, agentOutput: 'It is **42**.\n[ARMADA:RESULT] COMPLETE' }));
    await renderScreen(<MissionDetail id="msn_1" />);
    expect(await screen.findByTestId('artifacts-empty')).toHaveTextContent(/No artifacts yet/);
    expect(screen.getByTestId('mission-answer')).toHaveTextContent('It is 42.');
    await screen.unmount();
    api.enumerateArtifacts.mockRejectedValue(missing());
    api.getMission.mockResolvedValue(mission());
    await renderScreen(<MissionDetail id="msn_1" />);
    expect(await screen.findByText('Branch Name')).toBeTruthy();
    expect(screen.getByTestId('mission-tab-diff')).toBeTruthy();
    expect(screen.queryByText('Artifacts')).toBeNull();
    expect(screen.queryByTestId('artifacts-retry')).toBeNull();
  });
});

describe('the artifact viewer', () => {
  const show = async (item: Artifact, body = '') => {
    api.getArtifact.mockResolvedValue(item);
    api.downloadArtifact.mockImplementation(async () => new Blob([body]));
    await renderScreen(<ArtifactScreen id={item.id} />);
    await screen.findByTestId('artifact-content');
  };

  it('shows Markdown, says an agent wrote it, and shares the file', async () => {
    await show(artifact(), '# The answer\n\nIt is 42.');
    expect(await screen.findByText(/It is 42/)).toBeTruthy();
    expect(screen.getByTestId('artifact-agent')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('artifact-share'));
    await waitFor(() => expect(shareDownload).toHaveBeenCalledWith(expect.anything(), 'answer.md', 'text/markdown'));
  });

  it('shows JSON laid out, a CSV file as rows that read with their headings, and the start of a long text', async () => {
    await show(artifact({ name: 'a.json', mediaType: 'application/json' }), '{"a":1}');
    expect(await screen.findByText(/"a": 1/)).toBeTruthy();
    await screen.unmount();
    await show(artifact({ name: 'a.csv', mediaType: 'text/csv' }), `name,count\n${'x,1\n'.repeat(250)}`);
    expect((await screen.findAllByLabelText('name: x, count: 1')).length).toBe(200);
    expect(screen.getByTestId('artifact-cut')).toHaveTextContent(/first 200 rows/);
    await screen.unmount();
    await show(artifact({ name: 'a.txt', mediaType: 'text/plain' }), 'y'.repeat(150_000));
    expect(await screen.findByTestId('artifact-cut')).toHaveTextContent(/start of a long file/);
  });

  it('downloads nothing it cannot show, and offers to share it', async () => {
    await show(artifact({ name: 'a.zip', mediaType: 'application/zip' }));
    expect(screen.getByText(/This kind of file cannot be shown here/)).toBeTruthy();
    await screen.unmount();
    await show(artifact({ sizeBytes: 50_000_000 }));
    expect(screen.getByText(/too large to show here/)).toBeTruthy();
    expect(api.downloadArtifact).not.toHaveBeenCalled();
  });

  it('shows a picture with its name, and a retry when the content cannot be read', async () => {
    await show(artifact({ name: 'shot.png', mediaType: 'image/png' }), 'png');
    expect((await screen.findByTestId('artifact-picture')).props.accessibilityLabel).toBe('shot.png');
    await screen.unmount();
    api.getArtifact.mockResolvedValue(artifact());
    api.downloadArtifact.mockRejectedValueOnce(new client.ApiError('Broken', 500, null)).mockImplementation(async () => new Blob(['fine now']));
    await renderScreen(<ArtifactScreen id="art_1" />);
    await fireEvent.press(await screen.findByTestId('artifact-retry'));
    expect(await screen.findByText('fine now')).toBeTruthy();
  });
});
