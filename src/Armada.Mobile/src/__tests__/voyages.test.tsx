import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { Mission, PageParams, Voyage } from 'armada-ai-client/types/models';
import { VoyageCreateScreen } from '../screens/operations/VoyageCreateScreen';
import { VoyageDetail, prefillQuery } from '../screens/operations/VoyageDetail';
import { VoyagesList } from '../screens/operations/VoyagesList';
import { effectiveDefaultLandingMode, globalLandingModeFrom } from '../screens/operations/voyage/landingDefault';
import { sortVoyages } from '../screens/operations/voyage/voyageListFilters';
import { page } from '../test/operationsClient';
import { mockRouter } from '../test/routerMock';
import { renderScreen } from '../test/screen';

jest.mock('armada-ai-client', () => ({
  ...require('../test/operationsClient').operationsClientMockFactory(),
  listPlaybooks: jest.fn(async () => ({ success: true, totalRecords: 0, totalMs: 1, objects: [] })),
}));
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());

const api = client as jest.Mocked<typeof client>;

function voyage(id: string, title: string, patch: Partial<Voyage> = {}): Voyage {
  return {
    id, tenantId: 'default', title, description: null, status: 'InProgress',
    createdUtc: '2026-10-04T00:00:00Z', completedUtc: null, lastUpdateUtc: '2026-10-04T00:00:00Z',
    autoMergePullRequests: null, landingMode: null, ...patch,
  };
}

function mission(id: string, status: string, patch: Partial<Mission> = {}): Mission {
  return { id, tenantId: 'default', voyageId: 'vyg_1', vesselId: 'vsl_1', captainId: null, title: `Mission ${id}`, description: null, status, priority: 100, branchName: null, ...patch } as unknown as Mission;
}

beforeEach(() => {
  jest.clearAllMocks();
  api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'gateway', landingMode: null }]) as never);
  api.listCaptains.mockResolvedValue(page([]) as never);
  api.listPipelines.mockResolvedValue(page([{ id: 'ppl_1', name: 'Reviewed', stages: [{ employeeName: 'Worker' }, { employeeName: 'Judge' }] }]) as never);
  api.getSettings.mockResolvedValue({ landingMode: 'PullRequest' });
  api.listUsers.mockResolvedValue(page([]) as never);
});

describe('voyage list helpers', () => {
  it('sorts newest first by default', () => {
    const rows = [
      voyage('vyg_1', 'Alpha', { createdUtc: '2026-10-01T00:00:00Z', status: 'Complete' }),
      voyage('vyg_2', 'Beta', { createdUtc: '2026-10-03T00:00:00Z' }),
      voyage('vyg_3', 'Gamma', { createdUtc: '2026-10-02T00:00:00Z' }),
    ];
    expect(sortVoyages(rows, 'createdUtc:desc').map((v) => v.id)).toEqual(['vyg_2', 'vyg_3', 'vyg_1']);
  });

  it('resolves the default landing mode: vessel, then server setting, then Merge and Push', () => {
    expect(effectiveDefaultLandingMode('LocalMerge', 'PullRequest')).toBe('LocalMerge');
    expect(effectiveDefaultLandingMode(null, 'PullRequest')).toBe('PullRequest');
    expect(effectiveDefaultLandingMode(null, null)).toBe('MergeAndPush');
    expect(globalLandingModeFrom({ landingMode: 'None' })).toBe('None');
    expect(globalLandingModeFrom({ landingMode: 3 })).toBeNull();
    expect(globalLandingModeFrom(null)).toBeNull();
  });

  it('builds prefill query strings', () => {
    expect(prefillQuery({ vesselId: 'vsl_1', branchName: null, label: 'a b' })).toBe('?vesselId=vsl_1&label=a%20b');
    expect(prefillQuery({})).toBe('');
  });
});

describe('VoyagesList', () => {
  beforeEach(() => {
    api.listVoyages.mockResolvedValue(page([voyage('vyg_1', 'Gateway hardening', { landingMode: 'MergeAndPush' }), voyage('vyg_2', 'Docs sweep', { status: 'Complete' })]) as never);
  });

  it('lists voyages with their landing mode and opens one', async () => {
    const onSelect = jest.fn();
    await renderScreen(<VoyagesList onSelect={onSelect} />);
    expect(await screen.findByText('Gateway hardening')).toBeTruthy();
    expect(screen.getByText(/Landing Mode: MergeAndPush \(local \+ push\)/)).toBeTruthy();
    expect(screen.getByText(/Landing Mode: Default \(vessel or global default\)/)).toBeTruthy();
    await fireEvent.press(screen.getByTestId('voyage-row-vyg_2'));
    expect(onSelect).toHaveBeenCalledWith('vyg_2');
    await fireEvent.press(screen.getByTestId('voyages-create'));
    expect(mockRouter.push).toHaveBeenCalledWith('/voyages/create');
  });

  it('filters by status in the filter sheet and by search', async () => {
    await renderScreen(<VoyagesList onSelect={jest.fn()} />);
    await screen.findByText('Docs sweep');
    await fireEvent.press(screen.getByTestId('voyages-filters'));
    await fireEvent.press(screen.getByTestId('voyages-filter-status'));
    await fireEvent.press(screen.getByTestId('voyages-filter-status-option-Complete'));
    await waitFor(() => expect(api.listVoyages).toHaveBeenLastCalledWith({ maxResults: 25, filters: { status: 'Complete' } }));
    await fireEvent.press(screen.getByTestId('voyages-filters-clear'));
    await fireEvent.changeText(screen.getByTestId('voyages-search'), 'gate');
    await waitFor(() => expect(api.listVoyages).toHaveBeenLastCalledWith({ maxResults: 25, filters: { search: 'gate' } }));
  });

  it('cancels from the row menu after confirming, and bulk-cancels a long-press selection', async () => {
    api.cancelVoyage.mockResolvedValue({ voyage: voyage('vyg_1', 'G', { status: 'Cancelled' }), cancelledMissions: 0, notCancelledMissions: 0, firstNotCancelledReason: null, continuingMissions: 0, continuing: [] });
    await renderScreen(<VoyagesList onSelect={jest.fn()} />);
    await screen.findByText('Gateway hardening');
    await fireEvent.press(screen.getByTestId('voyage-row-menu-vyg_1'));
    await fireEvent.press(screen.getByTestId('voyage-row-actions-cancel'));
    expect(api.cancelVoyage).not.toHaveBeenCalled();
    await fireEvent.press(screen.getByTestId('voyages-confirm-confirm'));
    expect(api.cancelVoyage).toHaveBeenCalledWith('vyg_1');

    await fireEvent(screen.getByTestId('voyage-row-vyg_1'), 'longPress');
    await fireEvent.press(screen.getByTestId('voyage-row-vyg_2'));
    await fireEvent.press(screen.getByTestId('voyages-bulk-cancel'));
    await fireEvent.press(screen.getByTestId('voyages-confirm-confirm'));
    expect(api.cancelVoyage).toHaveBeenCalledWith('vyg_2');
    expect(api.cancelVoyage).toHaveBeenCalledTimes(3);
  });

  it('names the missions that go on after a bulk cancel, in a dialog with one button', async () => {
    const answer = (id: string, title: string) => ({ voyage: voyage(id, 'G', { status: 'Cancelled' }), cancelledMissions: 0, notCancelledMissions: 0, firstNotCancelledReason: null, continuingMissions: 1, continuing: [{ id: `msn_${id}`, title, status: 'InProgress' }] });
    api.cancelVoyage.mockImplementation(async (id) => answer(id, id === 'vyg_1' ? 'Wire the gate' : 'Sweep the docs') as never);
    await renderScreen(<VoyagesList onSelect={jest.fn()} />);
    await screen.findByText('Gateway hardening');
    await fireEvent(screen.getByTestId('voyage-row-vyg_1'), 'longPress');
    await fireEvent.press(screen.getByTestId('voyage-row-vyg_2'));
    await fireEvent.press(screen.getByTestId('voyages-bulk-cancel'));
    expect(screen.getByText(/Missions that already run go on\./)).toBeTruthy();
    await fireEvent.press(screen.getByTestId('voyages-confirm-confirm'));
    expect(await screen.findByText(/^2 missions go on[\s\S]*- Wire the gate\s- Sweep the docs$/)).toBeTruthy();
    expect(screen.queryByTestId('voyages-confirm-cancel')).toBeNull();
    await fireEvent.press(screen.getByTestId('voyages-confirm-confirm'));
    expect(screen.queryByText('Cancelled, but not everything stopped')).toBeNull();
  });

  it('deletes multiple voyages after confirmation and retains failed selections', async () => {
    api.purgeVoyage.mockImplementation(async (id) => { if (id === 'vyg_1') throw new Error('Active voyage'); });
    await renderScreen(<VoyagesList onSelect={jest.fn()} />);
    await screen.findByText('Docs sweep');
    await fireEvent(screen.getByTestId('voyage-row-vyg_1'), 'longPress');
    await fireEvent.press(screen.getByTestId('voyage-row-vyg_2'));
    await fireEvent.press(screen.getByTestId('voyages-bulk-delete'));
    expect(api.purgeVoyage).not.toHaveBeenCalled();
    await fireEvent.press(screen.getByTestId('voyages-confirm-confirm'));
    await waitFor(() => expect(api.purgeVoyage).toHaveBeenCalledTimes(2));
    expect(screen.getByTestId('voyages-error')).toHaveTextContent('Voyages deleted: 1. Failed: 1.');
    expect(screen.getByTestId('voyages-bulk-delete')).toHaveTextContent('Delete Multiple (1)');
  });

  it('purges after confirming and shows the status JSON', async () => {
    api.purgeVoyage.mockResolvedValue(undefined);
    api.getVoyageStatus.mockResolvedValue({ voyageId: 'vyg_2', complete: 1 });
    await renderScreen(<VoyagesList onSelect={jest.fn()} />);
    await screen.findByText('Docs sweep');
    await fireEvent.press(screen.getByTestId('voyage-row-menu-vyg_2'));
    await fireEvent.press(screen.getByTestId('voyage-row-actions-purge'));
    await fireEvent.press(screen.getByTestId('voyages-confirm-confirm'));
    expect(api.purgeVoyage).toHaveBeenCalledWith('vyg_2');
    await fireEvent.press(screen.getByTestId('voyage-row-menu-vyg_2'));
    await fireEvent.press(screen.getByTestId('voyage-row-actions-status'));
    expect(await screen.findByText(/"complete": 1/)).toBeTruthy();
  });

  it('reloads on voyage and mission events', async () => {
    const { socket } = await renderScreen(<VoyagesList onSelect={jest.fn()} />);
    await screen.findByText('Docs sweep');
    expect(api.listVoyages).toHaveBeenCalledTimes(1);
    await act(async () => { socket.message({ type: 'captain.changed', data: {} }); });
    await act(async () => { socket.message({ type: 'voyage.changed', data: { id: 'vyg_1' } }); });
    await waitFor(() => expect(api.listVoyages).toHaveBeenCalledTimes(2));
  });
});

describe('VoyageCreateScreen', () => {
  async function fill() {
    await renderScreen(<VoyageCreateScreen />);
    await waitFor(() => expect(api.getSettings).toHaveBeenCalled());
    await fireEvent.changeText(screen.getByTestId('voyage-title'), 'Docs sweep');
    await fireEvent.press(screen.getByTestId('voyage-vessel'));
    await fireEvent.press(await screen.findByTestId('voyage-vessel-option-vsl_1'));
    await fireEvent.changeText(screen.getByTestId('voyage-mission-title-0'), 'Update README');
  }

  it('validates like the dashboard', async () => {
    await renderScreen(<VoyageCreateScreen />);
    // Create Voyage stays in the screen's footer, reachable without scrolling the long form.
    expect(within(screen.getByTestId('voyage-create-footer')).getByTestId('voyage-create-submit')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('voyage-create-submit'));
    expect(await screen.findByText('Voyage title is required.')).toBeTruthy();
    await fireEvent.changeText(screen.getByTestId('voyage-title'), 'Docs sweep');
    await fireEvent.press(screen.getByTestId('voyage-create-submit'));
    expect(await screen.findByText('Please select a vessel.')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('voyage-vessel'));
    await fireEvent.press(await screen.findByTestId('voyage-vessel-option-vsl_1'));
    await fireEvent.press(screen.getByTestId('voyage-create-submit'));
    expect(await screen.findByText('At least one mission with a title is required.')).toBeTruthy();
    expect(api.createVoyage).not.toHaveBeenCalled();
  });

  it('defaults to inheriting the landing mode, names the server default, and sends no landingMode', async () => {
    api.createVoyage.mockResolvedValue({ id: 'vyg_9' } as Voyage);
    await fill();
    expect(screen.getByLabelText(/Landing Mode, Default \(use vessel or global setting\)/)).toBeTruthy();
    expect(await screen.findByText(/Currently: Pull Request -- push and open a PR/)).toBeTruthy();
    await fireEvent.press(screen.getByTestId('voyage-create-submit'));
    expect(api.createVoyage).toHaveBeenCalledTimes(1);
    const payload = api.createVoyage.mock.calls[0][0];
    expect(payload).not.toHaveProperty('landingMode');
    expect(payload).toEqual({
      title: 'Docs sweep',
      description: undefined,
      vesselId: 'vsl_1',
      missions: [{ title: 'Update README', description: 'Update README', vesselId: 'vsl_1', priority: 100 }],
    });
    expect(mockRouter.replace).toHaveBeenCalledWith('/voyages/vyg_9');
  });

  it.each(['LocalMerge', 'PullRequest', 'MergeQueue', 'None', 'MergeAndPush'])('sends landingMode %s when chosen', async (mode) => {
    api.createVoyage.mockResolvedValue({ id: 'vyg_9' } as Voyage);
    await fill();
    await fireEvent.press(screen.getByTestId('voyage-landing-mode'));
    await fireEvent.press(await screen.findByTestId(`voyage-landing-mode-option-${mode}`));
    await fireEvent.press(screen.getByTestId('voyage-create-submit'));
    expect(api.createVoyage.mock.calls[0][0].landingMode).toBe(mode);
  });

  it('adds and removes missions, picks a pipeline, and reports server errors', async () => {
    api.createVoyage.mockRejectedValue(new Error('Vessel is archived'));
    await fill();
    await fireEvent.press(screen.getByTestId('voyage-add-mission'));
    await fireEvent.changeText(screen.getByTestId('voyage-mission-title-1'), 'Second');
    await fireEvent.changeText(screen.getByTestId('voyage-mission-description-1'), 'Do the second thing');
    await fireEvent.changeText(screen.getByTestId('voyage-mission-priority-1'), '7');
    await fireEvent.press(screen.getByTestId('voyage-add-mission'));
    await fireEvent.press(screen.getByTestId('voyage-mission-remove-2'));
    await fireEvent.press(screen.getByTestId('voyage-pipeline'));
    await fireEvent.press(await screen.findByTestId('voyage-pipeline-option-Reviewed'));
    await fireEvent.press(screen.getByTestId('voyage-create-submit'));
    const payload = api.createVoyage.mock.calls[0][0];
    expect(payload.pipeline).toBe('Reviewed');
    expect(payload.missions).toEqual([
      { title: 'Update README', description: 'Update README', vesselId: 'vsl_1', priority: 100 },
      { title: 'Second', description: 'Do the second thing', vesselId: 'vsl_1', priority: 7 },
    ]);
    expect(await screen.findByText('Vessel is archived')).toBeTruthy();
    expect(mockRouter.replace).not.toHaveBeenCalled();
  });
});

/** Serve a voyage the way the server does now: counts on the detail, missions through the paged list. */
function serveVoyage(v: Voyage, missions: Mission[]) {
  const counts: Record<string, number> = {};
  for (const m of missions) counts[m.status] = (counts[m.status] ?? 0) + 1;
  api.getVoyage.mockResolvedValue({
    voyage: v, totalMissions: missions.length, completedMissions: counts['Complete'] ?? 0, failedMissions: counts['Failed'] ?? 0,
    inProgressMissions: counts['InProgress'] ?? 0, missionCountsByStatus: counts, vesselId: missions[0]?.vesselId ?? null, vesselCount: missions.length ? 1 : 0,
  } as never);
  api.listMissions.mockImplementation(async (params?: PageParams & { filters?: Record<string, string> }) => {
    const matching = params?.filters?.status ? missions.filter((m) => m.status === params.filters!.status) : missions;
    const size = params?.maxResults ?? 25;
    const number = params?.continuationToken ? Number(params.continuationToken.replace('page_', '')) : 1;
    return { ...page(matching.slice((number - 1) * size, number * size), matching.length, size), continuationToken: number * size < matching.length ? `page_${number + 1}` : null } as never;
  });
  api.getMission.mockImplementation(async (missionId: string) => (missions.find((m) => m.id === missionId) ?? missions[0]) as never);
}

describe('VoyageDetail', () => {
  it('shows a connection error, not "not found", when the voyage cannot be loaded offline', async () => {
    api.getVoyage.mockRejectedValue(new client.NetworkError('Network request failed', null));
    await renderScreen(<VoyageDetail id="vyg_1" />);
    expect(await screen.findByText('Cannot reach the server')).toBeTruthy();
    expect(screen.queryByText('Voyage not found.')).toBeNull();
  });

  it('shows the voyage, progress, landing mode, and missions, and links to them', async () => {
    serveVoyage(voyage('vyg_1', 'Gateway hardening', { landingMode: 'PullRequest', captainAssignments: [{ employeeName: 'Judge', fallbackTier: 'Premium' }] }), [mission('msn_1', 'Complete'), mission('msn_2', 'Failed')]);
    await renderScreen(<VoyageDetail id="vyg_1" />);
    expect(await screen.findByTestId('voyage-detail-title')).toHaveTextContent('Gateway hardening');
    expect(screen.getByTestId('voyage-progress-text')).toHaveTextContent('1/2 complete, 1 failed');
    expect(screen.getByText('PullRequest (opens a PR)')).toBeTruthy();
    expect(screen.getByText('Judge')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('voyage-mission-row-msn_1'));
    expect(mockRouter.push).toHaveBeenCalledWith('/missions/msn_1');
    expect(screen.getByTestId('voyage-cancel')).toBeTruthy();
    expect(screen.queryByTestId('voyage-delete')).toBeNull();
  });

  it('names the employee that does each slice first, with the captain that runs it', async () => {
    api.listCaptains.mockResolvedValue(page([{ id: 'cpt_1', name: 'claude-1' }]) as never);
    serveVoyage(voyage('vyg_1', 'Gateway hardening'), [mission('msn_1', 'InProgress', { employeeName: 'Backend Engineer', captainId: 'cpt_1' }), mission('msn_2', 'Pending', { employeeName: null })]);
    await renderScreen(<VoyageDetail id="vyg_1" />);
    const row = await screen.findByTestId('voyage-mission-row-msn_1');
    // The employee and the captain are the two lines a row shows, before the vessel and the ID.
    await waitFor(() => expect(row).toHaveTextContent(/Employee: Backend Engineer\s+Captain: claude-1\s+Vessel: gateway\s+msn_1/));
    expect(screen.getByTestId('voyage-mission-row-msn_2')).not.toHaveTextContent(/Employee:/);
  });

  it('says why the voyage is not finished and marks the blocking mission', async () => {
    serveVoyage(voyage('vyg_1', 'Gateway hardening'), [mission('msn_1', 'WorkProduced'), mission('msn_2', 'InProgress')]);
    api.getVoyageBlockers.mockResolvedValue({ voyageId: 'vyg_1', voyageStatus: 'InProgress', finished: false, summary: '', mainReason: 'LandingFailed',
      runningMissions: 1, blockerCount: 1, computedUtc: '2026-10-04T00:00:00Z', blockers: [{ reason: 'LandingFailed', missionId: 'msn_1', missionTitle: 'Mission msn_1',
        employeeName: 'Worker', missionStatus: 'WorkProduced', detailCode: null, captainId: null, sinceUtc: '2026-10-04T00:00:00Z', estimatedClearUtc: null,
        summary: 'The push was refused.', actions: [] }] });
    await renderScreen(<VoyageDetail id="vyg_1" />);
    expect(await screen.findByTestId('voyage-blocker-section')).toHaveTextContent(/Landing failed · Mission msn_1/);
    expect(screen.getByTestId('voyage-blocker-badge-msn_1')).toHaveTextContent('Landing failed');
    expect(screen.queryByTestId('voyage-blocker-badge-msn_2')).toBeNull();
    expect(api.getVoyageBlockers).toHaveBeenCalledWith('vyg_1');
  });

  it('loads missions separately when getVoyage returns the bare voyage', async () => {
    api.getVoyage.mockResolvedValue(voyage('vyg_1', 'Bare', { status: 'Complete' }) as never);
    api.listMissions.mockResolvedValue(page([mission('msn_5', 'Complete')]) as never);
    await renderScreen(<VoyageDetail id="vyg_1" />);
    expect(await screen.findByText('Mission msn_5')).toBeTruthy();
    expect(api.listMissions).toHaveBeenCalledWith({ maxResults: 50, filters: { voyageId: 'vyg_1', order: 'CreatedAscending' } });
    expect(screen.getByTestId('voyage-delete')).toBeTruthy();
  });

  it('cancels, retries failed missions, and deletes after confirming', async () => {
    serveVoyage(voyage('vyg_1', 'G'), [mission('msn_2', 'Failed', { title: 'Broken', priority: 5 })]);
    api.cancelVoyage.mockResolvedValue({ voyage: voyage('vyg_1', 'G', { status: 'Cancelled' }), cancelledMissions: 0, notCancelledMissions: 0, firstNotCancelledReason: null, continuingMissions: 0, continuing: [] });
    api.restartMission.mockResolvedValue({ id: 'msn_2' } as Mission);
    const { socket } = await renderScreen(<VoyageDetail id="vyg_1" />);
    await screen.findByTestId('voyage-detail-title');
    await fireEvent.press(screen.getByTestId('voyage-cancel'));
    await fireEvent.press(screen.getByTestId('voyage-confirm-confirm'));
    expect(api.cancelVoyage).toHaveBeenCalledWith('vyg_1');
    await fireEvent.press(screen.getByTestId('voyage-retry-failed'));
    await fireEvent.press(screen.getByTestId('voyage-confirm-confirm'));
    await waitFor(() => expect(api.restartMission).toHaveBeenCalledWith('msn_2'));

    serveVoyage(voyage('vyg_1', 'G', { status: 'Cancelled' }), []);
    api.purgeVoyage.mockResolvedValue(undefined);
    await act(async () => { socket.message({ type: 'voyage.changed', data: { id: 'vyg_1', status: 'Cancelled' } }); });
    await waitFor(() => expect(screen.getByTestId('voyage-delete')).toBeTruthy());
    expect(screen.queryByTestId('voyage-cancel')).toBeNull();
    await fireEvent.press(screen.getByTestId('voyage-delete'));
    await fireEvent.press(screen.getByTestId('voyage-confirm-confirm'));
    expect(api.purgeVoyage).toHaveBeenCalledWith('vyg_1');
    expect(mockRouter.back).toHaveBeenCalled();
  });

  it('shows a deleted notice in the split pane instead of navigating', async () => {
    serveVoyage(voyage('vyg_1', 'Old', { status: 'Complete' }), []);
    api.purgeVoyage.mockResolvedValue(undefined);
    await renderScreen(<VoyageDetail id="vyg_1" embedded />);
    await fireEvent.press(await screen.findByTestId('voyage-delete'));
    await fireEvent.press(screen.getByTestId('voyage-confirm-confirm'));
    expect(screen.getByText('Voyage "Old" deleted.')).toBeTruthy();
    expect(mockRouter.back).not.toHaveBeenCalled();
  });

  it('follows mission and voyage events live', async () => {
    serveVoyage(voyage('vyg_1', 'Live'), [mission('msn_1', 'InProgress')]);
    const { socket } = await renderScreen(<VoyageDetail id="vyg_1" />);
    await screen.findByTestId('voyage-detail-title');
    serveVoyage(voyage('vyg_1', 'Live'), [mission('msn_1', 'Complete')]);
    await act(async () => { socket.message({ type: 'mission.changed', data: { id: 'msn_1', status: 'Complete' } }); });
    await waitFor(() => expect(screen.getByTestId('voyage-progress-text')).toHaveTextContent('1/1 complete, 0 failed'));
    expect(api.getVoyage).toHaveBeenCalledTimes(2);
  });

  it('pages the missions instead of loading them all, with the total from the server', async () => {
    const many = Array.from({ length: 120 }, (_, i) => mission(`msn_${i}`, i === 0 ? 'Failed' : 'Complete'));
    serveVoyage(voyage('vyg_1', 'Big'), many);
    await renderScreen(<VoyageDetail id="vyg_1" />);
    expect(await screen.findByTestId('voyage-mission-row-msn_49')).toBeTruthy();
    expect(screen.queryByTestId('voyage-mission-row-msn_50')).toBeNull();
    expect(screen.getByTestId('voyage-progress-text')).toHaveTextContent('119/120 complete, 1 failed');
    await fireEvent.press(screen.getByTestId('voyage-missions-load-more'));
    expect(await screen.findByTestId('voyage-mission-row-msn_99')).toBeTruthy();
    expect(screen.queryByTestId('voyage-mission-row-msn_100')).toBeNull();
  });

  it('opens a mission diff from the row menu', async () => {
    serveVoyage(voyage('vyg_1', 'G'), [mission('msn_1', 'Complete')]);
    api.getMissionDiff.mockResolvedValue({ diff: 'No changes' } as never);
    await renderScreen(<VoyageDetail id="vyg_1" />);
    await fireEvent.press(await screen.findByTestId('voyage-mission-menu-msn_1'));
    await fireEvent.press(screen.getByTestId('voyage-mission-actions-diff'));
    expect(api.getMissionDiff).toHaveBeenCalledWith('msn_1');
    expect(await screen.findByText('No changes')).toBeTruthy();
  });
});
