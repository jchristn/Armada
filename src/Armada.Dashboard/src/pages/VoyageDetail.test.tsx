import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useNavigate } from 'react-router-dom';
import VoyageDetail from './VoyageDetail';
import { cancelVoyage, getMission, getVoyage, getVoyageBlackBoxCascade, getVoyageBlockers, listCaptains, listMissions, listStageOutcomes, listVessels, restartMission, retryMissionLanding } from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import { LIVE_REFRESH_DEBOUNCE_MS } from '../lib/useLiveRefresh';
import { stage } from '../test/missionFlowFixtures';
import { mission as flowMission, voyageFlow } from '../test/voyageFlowFixtures';
import type { Mission, Voyage, WebSocketMessage } from 'armada-ai-client/types/models';

vi.mock('../components/feedback/FindingsCard', () => ({ default: () => null }));
vi.mock('armada-ai-client', () => ({
  getVoyage: vi.fn(),
  getVoyageFlow: vi.fn(() => Promise.resolve(voyageFlow([flowMission('msn_1', [stage('msn_1', { employeeName: 'Worker', duty: 'Build', status: 'InProgress' })])]))),
  getVoyageBlockers: vi.fn(() => Promise.reject(new Error('not served'))),
  restartMission: vi.fn(() => Promise.resolve({})),
  retryMissionLanding: vi.fn(() => Promise.resolve({})),
  approveMissionReview: vi.fn(() => Promise.resolve({})),
  transitionMission: vi.fn(() => Promise.resolve({})),
  getMissionBlackBox: vi.fn(() => Promise.reject(Object.assign(new Error('not found'), { status: 404, data: { code: 'BlackBoxNotFound' } }))),
  getVoyageBlackBox: vi.fn(() => Promise.reject(Object.assign(new Error('not found'), { status: 404, data: { code: 'BlackBoxNotFound' } }))),
  getBlackBox: vi.fn(),
  getBlackBoxBrief: vi.fn(() => Promise.resolve('# FIX THIS')),
  listMissionBlackBoxEntries: vi.fn(() => Promise.resolve({ objects: [] })),
  getMission: vi.fn(),
  purgeVoyage: vi.fn(),
  cancelVoyage: vi.fn(),
  listStageOutcomes: vi.fn(() => Promise.resolve({ objects: [], totalRecords: 0 })),
  listMissions: vi.fn(),
  getMissionDiff: vi.fn(),
  getMissionLog: vi.fn(),
  listVessels: vi.fn(),
  listCaptains: vi.fn(),
  getVoyageBlackBoxCascade: vi.fn(),
  getRuntimeLogin: vi.fn(async (id: string) => ({ id, name: 'Work', runtime: 'ClaudeCode', accountEmail: 'work@example.net', status: 'SignedIn', active: true })),
}));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: true, isTenantAdmin: true }) }));

const handlers = new Set<(message: WebSocketMessage) => void>();
vi.mock('../context/WebSocketContext', () => ({
  useWebSocket: () => ({
    connected: true,
    reconnectCount: 0,
    send: vi.fn(),
    subscribe: (handler: (message: WebSocketMessage) => void) => {
      handlers.add(handler);
      return () => { handlers.delete(handler); };
    },
  }),
}));

function voyage(status: string, landingMode: string | null = null): Voyage {
  return {
    id: 'vyg_1', tenantId: 'default', title: 'Gateway hardening', description: null, status,
    createdUtc: '2026-10-04T00:00:00Z', completedUtc: null, lastUpdateUtc: '2026-10-04T00:00:00Z',
    autoMergePullRequests: null, landingMode,
  };
}

function mission(status: string): Mission {
  return { id: 'msn_1', tenantId: 'default', voyageId: 'vyg_1', vesselId: 'vsl_1', captainId: null, title: 'Add request logging', status } as unknown as Mission;
}

/** The voyage detail as the server serves it now: counts only (missions come from the paged list). */
function detailOf(v: Voyage, missions: Mission[]) {
  const counts: Record<string, number> = {};
  for (const m of missions) counts[m.status] = (counts[m.status] ?? 0) + 1;
  return { voyage: v, totalMissions: missions.length, completedMissions: counts['Complete'] ?? 0, failedMissions: counts['Failed'] ?? 0, inProgressMissions: counts['InProgress'] ?? 0, missionCountsByStatus: counts, vesselId: missions[0]?.vesselId ?? null, vesselCount: missions.length ? 1 : 0 };
}

function missionsPage(missions: Mission[]) {
  return { success: true, totalRecords: missions.length, totalMs: 1, objects: missions };
}

/** Serve a voyage and its missions the way the server does. */
function serve(v: Voyage, missions: Mission[]) {
  vi.mocked(getVoyage).mockResolvedValue(detailOf(v, missions) as never);
  vi.mocked(listMissions).mockResolvedValue(missionsPage(missions) as never);
  vi.mocked(getMission).mockResolvedValue((missions[0] ?? null) as never);
}

describe('VoyageDetail live refresh', () => {
  beforeEach(() => {
    handlers.clear();
    vi.mocked(listVessels).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
    vi.mocked(listCaptains).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
  });

  it('reloads when a mission or voyage event arrives, without a manual refresh', async () => {
    vi.mocked(getVoyage)
      .mockResolvedValueOnce(detailOf(voyage('InProgress'), [mission('InProgress')]) as never)
      .mockResolvedValue(detailOf(voyage('Complete'), [mission('Complete')]) as never);
    vi.mocked(listMissions)
      .mockResolvedValueOnce(missionsPage([mission('InProgress')]) as never)
      .mockResolvedValue(missionsPage([mission('Complete')]) as never);
    vi.mocked(getMission).mockResolvedValue(mission('InProgress') as never);

    render(
      <MemoryRouter initialEntries={['/voyages/vyg_1']}>
        <Routes>
          <Route path="/voyages/:id" element={<VoyageDetail />} />
        </Routes>
      </MemoryRouter>,
    );

    await screen.findByText('0/1 complete, 0 failed');
    expect(handlers.size).toBeGreaterThan(0);

    // An unrelated event does not reload.
    act(() => { handlers.forEach((h) => h({ type: 'conversation.chunk', data: {} })); });
    await new Promise((r) => setTimeout(r, LIVE_REFRESH_DEBOUNCE_MS + 50));
    expect(vi.mocked(getVoyage)).toHaveBeenCalledTimes(1);

    act(() => { handlers.forEach((h) => h({ type: 'mission.changed', data: { id: 'msn_1', status: 'Complete' } })); });
    act(() => { handlers.forEach((h) => h({ type: 'voyage.completed', data: { id: 'vyg_1' } })); });

    await waitFor(() => expect(screen.getByText('1/1 complete, 0 failed')).toBeTruthy());
    expect(vi.mocked(getVoyage)).toHaveBeenCalledTimes(2);
  });
});

describe('VoyageDetail configuration', () => {
  beforeEach(() => {
    handlers.clear();
    vi.mocked(getVoyage).mockReset();
    vi.mocked(listVessels).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
    vi.mocked(listCaptains).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
  });

  function renderDetail() {
    render(
      <MemoryRouter initialEntries={['/voyages/vyg_1']}>
        <Routes>
          <Route path="/voyages/:id" element={<VoyageDetail />} />
        </Routes>
      </MemoryRouter>,
    );
  }

  it('shows the landing mode with its short label and not the legacy push and pull request flags', async () => {
    serve(voyage('InProgress', 'MergeAndPush'), []);
    renderDetail();
    expect(await screen.findByText('(local + push)')).toBeInTheDocument();
    expect(screen.getByText(/MergeAndPush/)).toBeInTheDocument();
    expect(screen.queryByText('Auto-Push')).toBeNull();
    expect(screen.queryByText('Auto-Create PRs')).toBeNull();
  });

  it('shows Default when the voyage inherits its landing mode', async () => {
    serve(voyage('InProgress'), []);
    renderDetail();
    expect(await screen.findByText('(vessel or global default)')).toBeInTheDocument();
  });

  it('shows 1.6.0 assignment rows with login, runtime, model, strategy and strict, and the voyage target', async () => {
    serve({
      ...voyage('InProgress'),
      captainAssignments: [
        { employeeName: 'Worker', loginId: 'rlg_work', strictCaptain: true },
        { employeeName: 'Judge', runtime: 'Codex', model: 'gpt-5', strategy: 'MostRemainingAllowance', strictCaptain: false, fallbackTier: 'Premium' },
      ],
      captainTarget: { kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true },
    }, []);
    renderDetail();
    expect(await screen.findByRole('link', { name: 'work@example.net' })).toHaveAttribute('href', '/captains/logins/rlg_work');
    expect(screen.getByText('Strict: waits for this match')).toBeInTheDocument();
    expect(screen.getByText('Lowest usage of Codex (gpt-5)')).toBeInTheDocument();
    expect(screen.getByText('fallback: Premium')).toBeInTheDocument();
    expect(screen.getByTestId('voyage-default-target')).toHaveTextContent('Lowest usage of Claude Code (strict)');
  });
});

describe('VoyageDetail missions table', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.mocked(listVessels).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
    vi.mocked(listCaptains).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
    serve(voyage('InProgress'), [mission('InProgress')]);
  });

  it('shows which tiers did the work, for the voyage and for each mission', async () => {
    serve(voyage('Complete'), [mission('Complete')]);
    vi.mocked(listStageOutcomes).mockResolvedValue({ totalRecords: 2, objects: [
      { missionId: 'msn_1', captainTier: 'Economy', disposition: 'TieredUp', endedUtc: '2026-10-04T01:00:00Z' }, { missionId: 'msn_1', captainTier: 'Premium', disposition: 'Completed', endedUtc: '2026-10-04T02:00:00Z' },
    ] } as never);
    render(<MemoryRouter initialEntries={['/voyages/vyg_1']}><Routes><Route path="/voyages/:id" element={<VoyageDetail />} /></Routes></MemoryRouter>);
    const card = await screen.findByTestId('voyage-tier-mix');
    expect(card).toHaveTextContent('Economy1 mission, 1 attempt');
    expect(card).toHaveTextContent('One attempt moved up to a higher tier.');
    expect(within(screen.getByText('Add request logging').closest('tr')!).getByText('Premium')).toBeInTheDocument();
    vi.mocked(listStageOutcomes).mockResolvedValue({ totalRecords: 0, objects: [] } as never);
  });

  it('names the missions that go on after a cancel', async () => {
    serve(voyage('InProgress'), [mission('InProgress')]);
    vi.mocked(cancelVoyage).mockResolvedValue({ cancelledMissions: 2, notCancelledMissions: 0, firstNotCancelledReason: null, continuingMissions: 2, continuing: [{ id: 'msn_1', title: 'Add request logging', status: 'InProgress' }] } as never);
    render(<MemoryRouter initialEntries={['/voyages/vyg_1']}><Routes><Route path="/voyages/:id" element={<VoyageDetail />} /></Routes></MemoryRouter>);
    fireEvent.click(await screen.findByRole('button', { name: 'Cancel Voyage' }));
    const ask = screen.getByRole('alertdialog', { name: 'Cancel Voyage' });
    expect(ask).toHaveTextContent('Missions that already run go on.');
    fireEvent.click(within(ask).getByRole('button', { name: /^(Confirm|Cancel Voyage|OK|Yes)$/ }));
    const left = await screen.findByRole('dialog', { name: 'Cancelled, but not everything stopped' });
    expect(left).toHaveTextContent('2 missions go on');
    expect(within(left).getByRole('link', { name: 'Add request logging' })).toHaveAttribute('href', '/missions/msn_1');
    expect(left).toHaveTextContent('And one more.');
  });

  it('starts the failed missions again instead of adding new ones to an ended voyage', async () => {
    const failed = mission('Failed');
    vi.mocked(getVoyage).mockResolvedValue(detailOf(voyage('Failed'), [failed]) as never);
    vi.mocked(listMissions).mockResolvedValue(missionsPage([failed]) as never);
    render(
      <MemoryRouter initialEntries={['/voyages/vyg_1']}>
        <Routes><Route path="/voyages/:id" element={<VoyageDetail />} /></Routes>
      </MemoryRouter>,
    );
    fireEvent.click(await screen.findByRole('button', { name: 'Retry Failed (1)' }));
    fireEvent.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Yes' }));
    await waitFor(() => expect(vi.mocked(restartMission)).toHaveBeenCalledWith(failed.id));
  });

  it('reads the missions one server page at a time and takes progress from the server counts', async () => {
    const v = voyage('InProgress');
    vi.mocked(getVoyage).mockResolvedValue({ ...detailOf(v, [mission('Complete')]), totalMissions: 120, missionCountsByStatus: { Complete: 60, Failed: 2, InProgress: 58 } } as never);
    vi.mocked(listMissions).mockResolvedValue({ ...missionsPage([mission('InProgress')]), continuationToken: 'page_2', totalRecords: 120 } as never);
    render(
      <MemoryRouter initialEntries={['/voyages/vyg_1']}>
        <Routes><Route path="/voyages/:id" element={<VoyageDetail />} /></Routes>
      </MemoryRouter>,
    );
    expect(await screen.findByText('60/120 complete, 2 failed')).toBeInTheDocument();
    expect(vi.mocked(listMissions)).toHaveBeenCalledWith({ maxResults: 50, filters: { voyageId: 'vyg_1', order: 'CreatedAscending' } });
  });

  it('locks Mission and ID in the column chooser and shows the ID in its own column, not under the title', async () => {
    render(
      <MemoryRouter initialEntries={['/voyages/vyg_1']}>
        <Routes><Route path="/voyages/:id" element={<VoyageDetail />} /></Routes>
      </MemoryRouter>,
    );
    const title = await screen.findByText('Add request logging');
    const missionCell = title.closest('td') as HTMLElement;
    expect(missionCell).toHaveAttribute('data-col', 'mission');
    expect(within(missionCell).queryByText('msn_1')).toBeNull();
    expect(within(missionCell.closest('tr') as HTMLElement).getByText('msn_1').closest('td')).toHaveAttribute('data-col', 'id');

    const wrap = document.querySelector('[data-table="voyage-detail-missions"]') as HTMLElement;
    await act(async () => { fireEvent.click(within(wrap).getByRole('button', { name: /^Columns/ })); });
    const menu = screen.getByRole('menu', { name: 'Choose visible columns' });
    expect(within(menu).getByRole('menuitemcheckbox', { name: /Mission/ })).toHaveAttribute('aria-disabled', 'true');
    // The row action buttons are a fixed column, not offered in the chooser.
    expect(within(menu).queryByRole('menuitemcheckbox', { name: /Actions/ })).toBeNull();
  });
});

interface Deferred<T> { promise: Promise<T>; resolve: (value: T) => void }

function deferred<T>(): Deferred<T> {
  let resolve: (value: T) => void = () => {};
  const promise = new Promise<T>((res) => { resolve = res; });
  return { promise, resolve };
}

describe('VoyageDetail route load order', () => {
  const voyages = new Map<string, Deferred<unknown>>();

  function gate(id: string): Deferred<unknown> {
    let entry = voyages.get(id);
    if (!entry) {
      entry = deferred<unknown>();
      voyages.set(id, entry);
    }
    return entry;
  }

  beforeEach(() => {
    voyages.clear();
    handlers.clear();
    vi.mocked(listVessels).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
    vi.mocked(listCaptains).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
    vi.mocked(getVoyage).mockImplementation((id: string) => gate(id).promise as never);
  });

  it('keeps the newer voyage when the older request finishes last', async () => {
    function Harness() {
      const navigate = useNavigate();
      return (
        <>
          <button type="button" onClick={() => navigate('/voyages/vyg_b')}>Open route B</button>
          <Routes>
            <Route path="/voyages/:id" element={<VoyageDetail />} />
          </Routes>
        </>
      );
    }

    render(
      <MemoryRouter initialEntries={['/voyages/vyg_a']}>
        <Harness />
      </MemoryRouter>,
    );
    fireEvent.click(screen.getByRole('button', { name: 'Open route B' }));

    await act(async () => {
      gate('vyg_b').resolve({ voyage: { ...voyage('InProgress'), id: 'vyg_b', title: 'Voyage Beta' }, missions: [] });
    });
    expect(await screen.findByRole('heading', { name: 'Voyage Beta' })).toBeInTheDocument();

    await act(async () => {
      gate('vyg_a').resolve({ voyage: { ...voyage('InProgress'), id: 'vyg_a', title: 'Voyage Alpha' }, missions: [] });
    });

    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Voyage Beta' })).toBeInTheDocument();
      expect(screen.queryByRole('heading', { name: 'Voyage Alpha' })).not.toBeInTheDocument();
    });
  });
});

describe('VoyageDetail black box insights', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    vi.mocked(listVessels).mockResolvedValue(missionsPage([]) as never);
    vi.mocked(listCaptains).mockResolvedValue(missionsPage([]) as never);
    vi.mocked(getVoyageBlackBoxCascade).mockResolvedValue({
      voyageId: 'vyg_1', voyageStatus: 'Failed', missionCount: 1, truncated: false, rootMissionId: 'msn_1',
      nodes: [{ missionId: 'msn_1', title: 'Add request logging', status: 'Failed', isRoot: true }], edges: [],
    });
  });

  function renderAt(state?: unknown) {
    render(
      <MemoryRouter initialEntries={[{ pathname: '/voyages/vyg_1', state }]}>
        <Routes>
          <Route path="/voyages/:id" element={<VoyageDetail />} />
        </Routes>
      </MemoryRouter>,
    );
  }

  it('shows the dispatch warnings passed from the create flow', async () => {
    serve(voyage('InProgress'), [mission('InProgress')]);
    renderAt({ dispatchWarnings: { overlapWarnings: [{ kind: 'Reservation', directory: 'src/api', message: 'src/api is reserved by msn_9' }], briefLintWarnings: [] } });
    const banner = await screen.findByTestId('dispatch-warnings-banner');
    expect(within(banner).getByText('src/api is reserved by msn_9')).toBeInTheDocument();
    expect(within(banner).getByText('Reserved directory')).toBeInTheDocument();
  });

  it('has no warnings banner or cascade card for a healthy voyage', async () => {
    serve(voyage('InProgress'), [mission('InProgress')]);
    renderAt();
    await screen.findByRole('heading', { name: /Gateway hardening/ });
    expect(screen.queryByTestId('dispatch-warnings-banner')).not.toBeInTheDocument();
    expect(screen.queryByTestId('voyage-cascade-card')).not.toBeInTheDocument();
    expect(getVoyageBlackBoxCascade).not.toHaveBeenCalled();
  });

  it('shows the cascade graph for a failed voyage', async () => {
    serve(voyage('Failed'), [mission('Failed')]);
    renderAt();
    const card = await screen.findByTestId('voyage-cascade-card');
    expect(await within(card).findByRole('img', { name: 'Cascade graph of 1 missions and 0 edges' })).toBeInTheDocument();
    expect(getVoyageBlackBoxCascade).toHaveBeenCalledWith('vyg_1');
  });
});

describe('VoyageDetail blockers (R17-6.4)', () => {
  beforeEach(() => {
    handlers.clear();
    vi.mocked(listVessels).mockResolvedValue({ success: true, totalRecords: 0, totalMs: 1, objects: [] });
    vi.mocked(listCaptains).mockResolvedValue({ success: true, totalRecords: 1, totalMs: 1, objects: [{ id: 'cpt_fast', name: 'fast-claude' }] as never });
  });

  function report(reason: string, actions: { kind: string; method: string; path: string; summary: string }[]) {
    return {
      voyageId: 'vyg_1', voyageStatus: 'InProgress', finished: false, summary: 'main', mainReason: reason, runningMissions: 0, blockerCount: 1,
      computedUtc: '2026-12-03T00:00:00Z',
      blockers: [{ reason, missionId: 'msn_1', missionTitle: 'Add request logging', employee: 'Worker', missionStatus: 'LandingFailed', detailCode: null,
        captainId: null, sinceUtc: '2026-12-03T00:00:00Z', estimatedClearUtc: null, summary: 'Stage "Add request logging" could not land: conflict.', actions }],
    };
  }

  function renderDetail() {
    render(
      <MemoryRouter initialEntries={['/voyages/vyg_1']}>
        <Routes>
          <Route path="/voyages/:id" element={<VoyageDetail />} />
        </Routes>
      </MemoryRouter>,
    );
  }

  it('shows the main blocker in a banner, a chip on the stage, and runs the suggested action', async () => {
    serve(voyage('InProgress'), [mission('LandingFailed')]);
    vi.mocked(getVoyageBlockers).mockResolvedValue(report('LandingFailed', [{ kind: 'RetryLanding', method: 'POST', path: '/api/v1/missions/msn_1/retry-landing', summary: 'Try to land the work again' }]) as never);
    renderDetail();

    const banner = await screen.findByTestId('voyage-blocker-banner');
    expect(within(banner).getByText('Stage "Add request logging" could not land: conflict.')).toBeTruthy();
    expect((await screen.findByTestId('voyage-blocker-chip')).textContent).toBe('Landing failed');
    fireEvent.click(within(banner).getByText('Retry landing'));
    await waitFor(() => expect(vi.mocked(retryMissionLanding)).toHaveBeenCalledWith('msn_1'));
  });

  it('extends the budget of a held stage through restart', async () => {
    serve(voyage('InProgress'), [mission('Blocked')]);
    vi.mocked(getVoyageBlockers).mockResolvedValue(report('OverBudget', [{ kind: 'ExtendBudget', method: 'POST', path: '/api/v1/missions/msn_1/restart', summary: 'longer budget' }]) as never);
    renderDetail();

    const banner = await screen.findByTestId('voyage-blocker-banner');
    fireEvent.click(within(banner).getByText('Extend budget'));
    fireEvent.change(within(banner).getByLabelText('Stage budget (minutes)'), { target: { value: '90' } });
    fireEvent.click(within(banner).getByText('Extend and restart'));
    await waitFor(() => expect(vi.mocked(restartMission)).toHaveBeenCalledWith('msn_1', { stageBudgetMinutes: 90 }));
  });

  it('offers the vessel\'s parallel voyages for a stage held by the vessel\'s voyage limit', async () => {
    serve(voyage('InProgress'), [mission('Pending')]);
    vi.mocked(getVoyageBlockers).mockResolvedValue(report('WaitingForCapacity', [
      { kind: 'EditVessel', method: 'PUT', path: '/api/v1/vessels/vsl_1', summary: 'Let the vessel run more voyages at once (MaxParallelVoyages)' },
      { kind: 'ChooseCaptain', method: 'POST', path: '/api/v1/missions/msn_1/restart', summary: 'captain' },
    ]) as never);
    renderDetail();

    const banner = await screen.findByTestId('voyage-blocker-banner');
    expect(within(banner).getByRole('link', { name: 'Change parallel voyages' }).getAttribute('href')).toBe('/vessels/vsl_1?edit=1');
    expect(within(banner).getByText('Choose captain')).toBeTruthy();
  });

  it('shows no banner for a finished voyage or when the read fails', async () => {
    serve(voyage('Complete'), [mission('Complete')]);
    vi.mocked(getVoyageBlockers).mockResolvedValue({ voyageId: 'vyg_1', voyageStatus: 'Complete', finished: true, summary: 'done', mainReason: null, runningMissions: 0, blockerCount: 0, computedUtc: '', blockers: [] } as never);
    renderDetail();
    await screen.findByText('1/1 complete, 0 failed');
    expect(screen.queryByTestId('voyage-blocker-banner')).toBeNull();
  });
});

describe('VoyageDetail flow', () => {
  it('starts with the flow of the voyage, before the detail cards, with the running missions against the limit of the vessel', async () => {
    serve(voyage('InProgress'), [mission('InProgress')]);
    vi.mocked(listVessels).mockResolvedValue({ success: true, totalRecords: 1, totalMs: 1, objects: [{ id: 'vsl_1', name: 'Gateway', maxParallelMissionsPerVoyage: 3 }] } as never);
    render(<MemoryRouter initialEntries={['/voyages/vyg_1']}><Routes><Route path="/voyages/:id" element={<VoyageDetail />} /></Routes></MemoryRouter>);
    const flow = await screen.findByTestId('voyage-flow');
    expect(await within(flow).findByText('1 / 3 running')).toBeInTheDocument();
    expect(flow.querySelector('[data-flow-node="run:msn_1:1"]')).toHaveTextContent('Worker');
    expect(flow.compareDocumentPosition(screen.getByRole('heading', { name: 'Details' })) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.queryByText('Mission Tree')).toBeNull();
    expect(screen.getByRole('heading', { name: 'Missions' })).toBeInTheDocument();
  });
});
