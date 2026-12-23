import { fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { CaptainStageSpeed, StageDurationObservation, VoyageBlocker, VoyageBlockerReport } from 'armada-ai-client/types/models';
import { CaptainStageSpeedSection, StageSpeedBadge } from '../screens/captains/StageSpeed';
import { VoyageBlockerBadge, VoyageBlockerSection } from '../screens/operations/voyage/VoyageBlockerSection';
import { renderScreen } from '../test/screen';

jest.mock('armada-ai-client', () => require('../test/buildClientMock').buildClientMockFactory());
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());

const api = client as jest.Mocked<typeof client>;

function observation(employeeName: string, extra: Partial<StageDurationObservation> = {}): StageDurationObservation {
  return { captainId: 'cpt_1', employeeName, samples: 6, p50Ms: 90000, p95Ms: 300000, ranked: true, fleetMedianMs: 15000, slow: false, ...extra };
}

function blocker(missionId: string, reason: VoyageBlocker['reason'], actions: VoyageBlocker['actions'] = [], extra: Partial<VoyageBlocker> = {}): VoyageBlocker {
  return {
    reason, missionId, missionTitle: `Stage ${missionId}`, employeeName: 'Worker', missionStatus: 'WorkProduced', detailCode: null, captainId: null,
    sinceUtc: '2026-12-01T00:00:00Z', estimatedClearUtc: null, summary: `Summary of ${missionId}.`, actions, ...extra,
  };
}

function report(blockers: VoyageBlocker[], extra: Partial<VoyageBlockerReport> = {}): VoyageBlockerReport {
  return {
    voyageId: 'vyg_1', voyageStatus: 'InProgress', finished: false, summary: '', mainReason: blockers[0]?.reason ?? null, runningMissions: 2,
    blockers, blockerCount: blockers.length, computedUtc: '2026-12-01T00:00:00Z', ...extra,
  };
}

const RETRY = { kind: 'RetryLanding' as const, method: 'POST', path: '/api/v1/missions/msn_1/retry-landing', summary: 'Try the landing again.' };
const BUDGET = { kind: 'ExtendBudget' as const, method: 'POST', path: '/api/v1/missions/msn_2/restart', summary: 'Give the stage more time.' };
const CHOOSE = { kind: 'ChooseCaptain' as const, method: 'POST', path: '/api/v1/missions/msn_2/restart', summary: 'Run on another captain.' };

beforeEach(() => jest.clearAllMocks());

describe('stage speed', () => {
  it('shows each employee\'s p50 and p95 and marks a slow employee', async () => {
    const speed: CaptainStageSpeed = { captainId: 'cpt_1', window: 20, slow: true, computedUtc: '2026-12-01T00:00:00Z',
      employees: [observation('Worker', { slow: true }), observation('Judge', { p50Ms: 30000, p95Ms: 45000, samples: 3 })] };
    api.getCaptainStageSpeed.mockResolvedValue(speed);
    await renderScreen(<CaptainStageSpeedSection captainId="cpt_1" />);
    const worker = await screen.findByTestId('captain-stage-speed-Worker');
    expect(worker).toHaveTextContent(/Worker: p50 1\.5 min, p95 5 min \(6 stages\)/);
    expect(worker).toHaveTextContent(/slow/);
    expect(screen.getByTestId('captain-stage-speed-Judge')).toHaveTextContent(/Judge: p50 30 s, p95 45 s \(3 stages\)/);
    expect(screen.getByTestId('captain-stage-speed-Judge')).not.toHaveTextContent(/slow/);
    expect(api.getCaptainStageSpeed).toHaveBeenCalledWith('cpt_1');
  });

  it('says there are no completed stages when the read fails', async () => {
    api.getCaptainStageSpeed.mockRejectedValue(new Error('boom'));
    await renderScreen(<CaptainStageSpeedSection captainId="cpt_1" />);
    await waitFor(() => expect(api.getCaptainStageSpeed).toHaveBeenCalled());
    expect(await screen.findByTestId('captain-stage-speed')).toHaveTextContent(/No completed stages yet/);
  });

  it('speaks the slow detail and renders nothing for a captain that is not slow', async () => {
    await renderScreen(<>
      <StageSpeedBadge slow={[observation('Worker', { slow: true })]} testID="slow" />
      <StageSpeedBadge slow={[]} testID="fast" />
    </>);
    expect(screen.getByTestId('slow').props.accessibilityLabel).toMatch(/Worker: p50 1\.5 min vs\. fleet median 15 s/);
    expect(screen.queryByTestId('fast')).toBeNull();
  });
});

describe('voyage blockers', () => {
  it('shows the main blocker first, the rest on request, and runs a suggested action', async () => {
    api.retryMissionLanding.mockResolvedValue({});
    const onChanged = jest.fn();
    const r = report([
      blocker('msn_1', 'LandingFailed', [RETRY], { estimatedClearUtc: '2026-12-01T01:00:00Z' }),
      blocker('msn_2', 'WaitingForCapacity'),
      blocker('msn_3', 'HeldForReview'),
    ]);
    await renderScreen(<VoyageBlockerSection report={r} captains={[]} onChanged={onChanged} onError={jest.fn()} />);
    const section = screen.getByTestId('voyage-blocker-section');
    expect(section).toHaveTextContent(/Landing failed · Stage msn_1/);
    expect(section).toHaveTextContent(/Summary of msn_1\./);
    expect(section).toHaveTextContent(/expected to clear/);
    expect(screen.getAllByTestId('voyage-blocker')).toHaveLength(1);
    expect(screen.getByTestId('voyage-blocker-more')).toHaveTextContent('2 more blockers');
    await fireEvent.press(screen.getByTestId('voyage-blocker-more'));
    expect(screen.getAllByTestId('voyage-blocker')).toHaveLength(3);
    expect(screen.getByTestId('voyage-blocker-section')).toHaveTextContent(/Held for review · Stage msn_3/);

    await fireEvent.press(screen.getByTestId('voyage-blocker-action-msn_1-RetryLanding'));
    await waitFor(() => expect(onChanged).toHaveBeenCalled());
    expect(api.retryMissionLanding).toHaveBeenCalledWith('msn_1');
  });

  it('extends a stage budget only with a valid number of minutes', async () => {
    api.restartMission.mockResolvedValue({} as never);
    const onChanged = jest.fn();
    await renderScreen(<VoyageBlockerSection report={report([blocker('msn_2', 'OverBudget', [BUDGET])])} captains={[]} onChanged={onChanged} onError={jest.fn()} />);
    await fireEvent.press(screen.getByTestId('voyage-blocker-action-msn_2-ExtendBudget'));
    const submit = screen.getByTestId('voyage-blocker-action-msn_2-ExtendBudget-submit');
    await fireEvent.changeText(screen.getByTestId('voyage-blocker-action-msn_2-ExtendBudget-minutes'), '0');
    await fireEvent.press(submit);
    expect(api.restartMission).not.toHaveBeenCalled();
    await fireEvent.changeText(screen.getByTestId('voyage-blocker-action-msn_2-ExtendBudget-minutes'), '45');
    await fireEvent.press(screen.getByTestId('voyage-blocker-action-msn_2-ExtendBudget-submit'));
    await waitFor(() => expect(onChanged).toHaveBeenCalled());
    expect(api.restartMission).toHaveBeenCalledWith('msn_2', { stageBudgetMinutes: 45 });
  });

  it('reports a failed action instead of reloading, and opens and closes the captain choice', async () => {
    api.retryMissionLanding.mockRejectedValue(new Error('remote rejected'));
    const onError = jest.fn();
    const onChanged = jest.fn();
    await renderScreen(<VoyageBlockerSection report={report([blocker('msn_1', 'LandingFailed', [RETRY, { ...CHOOSE, path: '/api/v1/missions/msn_1/restart' }])])}
      captains={[{ id: 'cpt_1', name: 'Ada' } as never]} onChanged={onChanged} onError={onError} />);
    await fireEvent.press(screen.getByTestId('voyage-blocker-action-msn_1-RetryLanding'));
    await waitFor(() => expect(onError).toHaveBeenCalledWith('Retry landing failed: remote rejected'));
    expect(onChanged).not.toHaveBeenCalled();

    await fireEvent.press(screen.getByTestId('voyage-blocker-action-msn_1-ChooseCaptain'));
    expect(screen.getByTestId('voyage-blocker-action-msn_1-ChooseCaptain-submit')).toBeDisabled();
    await fireEvent.press(screen.getByTestId('voyage-blocker-action-msn_1-ChooseCaptain-cancel'));
    expect(screen.queryByTestId('voyage-blocker-action-msn_1-ChooseCaptain-submit')).toBeNull();
  });

  it('opens the vessel for a stage held by the vessel\'s voyage limit', async () => {
    const onOpen = jest.fn();
    const edit = { kind: 'EditVessel' as const, method: 'PUT', path: '/api/v1/vessels/vsl_1', summary: 'Let the vessel run more voyages at once (MaxParallelVoyages)' };
    await renderScreen(<VoyageBlockerSection report={report([blocker('msn_1', 'WaitingForCapacity', [edit, CHOOSE])])} captains={[]} onChanged={jest.fn()} onError={jest.fn()} onOpen={onOpen} />);
    expect(screen.getByTestId('voyage-blocker-action-msn_1-EditVessel')).toHaveTextContent('Change parallel voyages');
    await fireEvent.press(screen.getByTestId('voyage-blocker-action-msn_1-EditVessel'));
    expect(onOpen).toHaveBeenCalledWith('/vessels/vsl_1');
  });

  it('says nothing blocks a running voyage', async () => {
    await renderScreen(<VoyageBlockerSection report={report([], { runningMissions: 3 })} captains={[]} onChanged={jest.fn()} onError={jest.fn()} />);
    expect(screen.getByTestId('voyage-blocker-section')).toHaveTextContent(/Nothing blocks this voyage: 3 stages running\./);
  });

  it('hides the section for a finished voyage', async () => {
    await renderScreen(<VoyageBlockerSection report={report([blocker('msn_1', 'LandingFailed')], { finished: true })} captains={[]} onChanged={jest.fn()} onError={jest.fn()} />);
    expect(screen.queryByTestId('voyage-blocker-section')).toBeNull();
  });

  it('labels a mission row with its blocker reason', async () => {
    await renderScreen(<VoyageBlockerBadge blocker={blocker('msn_4', 'BackingOff')} />);
    expect(await screen.findByTestId('voyage-blocker-badge-msn_4')).toHaveTextContent('Backing off');
  });
});
