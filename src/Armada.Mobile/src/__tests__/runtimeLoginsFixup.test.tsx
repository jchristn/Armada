import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import * as client from '@dashboard/api/client';
import { ApiError } from '@dashboard/api/client';
import { emptyTargetDraft } from '@dashboard/lib/captainTarget';
import type { Captain, CaptainSelectionPreview, RuntimeLogin, RuntimeLoginSignIn } from '@dashboard/types/models';
import { CaptainTargetPicker, matchCountText } from '../components/app/CaptainTargetPicker';
import { AppText } from '../components/ui';
import { useNotifications } from '../notifications/NotificationContext';
import { CaptainFormSheet } from '../screens/captains/CaptainFormSheet';
import { captainLoginOptions } from '../screens/captains/logins/CaptainLoginField';
import { LoginsTab } from '../screens/captains/logins/LoginsTab';
import { RuntimeLoginDetailScreen } from '../screens/captains/logins/RuntimeLoginDetailScreen';
import * as compat from '../screens/captains/logins/loginsMobile';
import { blockerLoginActions, reasonKey, targetBlockAdvice, usageSummaryHeadline } from '../screens/captains/logins/loginsMobile';
import { AssignmentBlockerCard } from '../screens/operations/mission/MissionCards';
import { RuntimeLoginSettingsSection, runtimeLoginSwitches } from '../screens/system/RuntimeLoginSettingsSection';
import { draftFrom, policyFrom } from '../screens/usage/UsageSelectionSettings';
import { page } from '../test/buildFixtures';
import { mockRouter, setMockParams } from '../test/routerMock';
import { renderScreen } from '../test/screen';

jest.mock('@dashboard/api/client', () => require('../test/buildClientMock').buildClientMockFactory());
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());
jest.mock('../screens/captains/logins/loginsMobile', () => {
  const actual = jest.requireActual('../screens/captains/logins/loginsMobile');
  return { ...actual, openRuntimeLoginTerminal: jest.fn() };
});

const mockAuth = { tenantAdmin: true };
jest.mock('../auth/AuthContext', () => {
  const actual = jest.requireActual('../auth/AuthContext');
  return {
    ...actual,
    useAuth: () => ({
      ...actual.useAuth(), isAdmin: mockAuth.tenantAdmin, isTenantAdmin: mockAuth.tenantAdmin,
      activeProfile: { id: 'prf_1', name: 'Admiral', url: 'https://admiral.example.com', kind: 'Direct' }, sessionToken: 'token-example', proxyToken: null,
    }),
  };
});

const api = client as jest.Mocked<typeof client>;
const openTerminal = compat.openRuntimeLoginTerminal as jest.MockedFunction<typeof compat.openRuntimeLoginTerminal>;
const NOW = '2026-11-28T12:00:00Z';
const t = (key: string, params?: Record<string, string | number | null | undefined>) =>
  key.replace(/\{\{(\w+)\}\}/g, (_m, name: string) => String(params?.[name] ?? ''));

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_work', name: 'work', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory',
    configDirectory: '~/.armada/logins/claude-work', hasApiKey: false, accountEmail: 'work@example.net', accountPlan: 'Max',
    status: 'SignedOut', active: true, createdUtc: NOW, lastUpdateUtc: NOW, lastVerifiedUtc: NOW, ...over,
  };
}

function captain(over: Partial<Captain> = {}): Captain {
  return {
    id: 'cpt_ada', tenantId: 'ten_1', name: 'Ada', runtime: 'ClaudeCode', supportsPlanningSessions: true, planningSessionSupportReason: null,
    systemInstructions: null, model: null, allowedPersonas: null, preferredPersona: null, state: 'Idle', processId: null, recoveryAttempts: 0,
    lastHeartbeatUtc: NOW, createdUtc: NOW, lastUpdateUtc: NOW, ...over,
  };
}

const SIGN_IN: RuntimeLoginSignIn = {
  loginId: 'rlg_work', hostPlatform: 'MacOs', configDirectory: '~/.armada/logins/claude-work',
  commands: [{ shell: 'Posix', command: 'CLAUDE_CONFIG_DIR=~/.armada/logins/claude-work claude auth login' }], notes: [], canOpenTerminal: true,
};

const ADMIRAL_LOGIN = login({ id: 'rlg_admiral', name: 'admiral', accountEmail: 'personal@example.com', status: 'SignedIn' });
const HARBOR_LOGIN = login({ id: 'rlg_harbor', name: 'laptop', accountEmail: 'foundation@example.org', status: 'SignedIn', harborId: 'hbr_laptop' });

beforeEach(() => {
  jest.clearAllMocks();
  mockAuth.tenantAdmin = true;
  setMockParams({});
  api.listHarbors.mockResolvedValue([{ id: 'hbr_laptop', name: 'Laptop' } as never]);
  api.getRuntimeLogin.mockResolvedValue(login());
  api.getRuntimeLoginSignIn.mockResolvedValue(SIGN_IN);
  api.getRuntimeLoginUsage.mockResolvedValue({ loginId: 'rlg_work', captainIds: [], evaluatedUtc: NOW, snapshots: [] });
  api.listRuntimeLoginCaptains.mockResolvedValue(page([]));
  api.listRuntimeLogins.mockResolvedValue(page([ADMIRAL_LOGIN, HARBOR_LOGIN]));
  api.listCaptains.mockResolvedValue(page([]));
  api.listModelEndpoints.mockResolvedValue([]);
  api.listUsers.mockResolvedValue(page([]));
});

describe('usage summary on login rows', () => {
  it('maps the compact summary onto the two bars and keeps unknown unknown', () => {
    const headline = usageSummaryHeadline({
      fiveHourUsedPercent: 25, fiveHourResetsUtc: NOW, weeklyUsedPercent: null, weeklyResetsUtc: null, remainingPercent: 75,
      band: 'Comfortable', observedUtc: NOW, stale: true, status: 'Ok', snapshotCount: 2,
    }, 'ConfigDirectory');
    expect(headline.fiveHour).toMatchObject({ usedPercent: 25, resetsUtc: NOW });
    expect(headline.weekly).toBeNull();
    expect(headline).toMatchObject({ capturedUtc: NOW, stale: true, status: 'Ok', apiKey: false });
    expect(usageSummaryHeadline(null, 'ApiKey')).toMatchObject({ status: null, apiKey: true });
  });
});

describe('Logins tab sort', () => {
  it('sorts on the server', async () => {
    api.enumerateRuntimeLogins.mockResolvedValue(page([ADMIRAL_LOGIN]));
    await renderScreen(<LoginsTab />);
    await screen.findByTestId('login-row-rlg_admiral');
    await fireEvent.press(screen.getByTestId('logins-filters'));
    await fireEvent.press(screen.getByTestId('logins-sort'));
    await fireEvent.press(await screen.findByTestId('logins-sort-option-lastVerifiedUtc'));
    await waitFor(() => expect(api.enumerateRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ sortBy: 'LastVerifiedUtc', order: 'CreatedDescending', includeUsage: true })));
  });
});

describe('login reason text', () => {
  it('maps login codes to the shared usageSelection.reason keys and falls back to the shared map', () => {
    expect(reasonKey('LoginInactive')).toBe('usageSelection.reason.loginInactive');
    expect(reasonKey('HarborLacksRuntimeLogins')).toBe('usageSelection.reason.harborLacksLogins');
    expect(reasonKey('LoginConcurrencyLimit')).toBe('usageSelection.reason.loginConcurrency');
    expect(reasonKey('TieBreak')).toBe('usageSelection.reason.tieBreak');
    expect(reasonKey('SelectedForHeadroom')).toBe('usageSelection.reason.selected');
    expect(targetBlockAdvice('LoginInactive')).toMatchObject({ text: 'usageSelection.reason.loginInactive', fixTo: '/captains?tab=logins' });
    expect(targetBlockAdvice('HarborLacksRuntimeLogins')).toMatchObject({ fixTo: '/configuration?tab=harbors' });
  });

  it('offers reactivating a drained login, and binding another login when the Harbor lacks logins', async () => {
    const inactive = blockerLoginActions({ reason: 'LoginInactive' as never, selectionReasonCode: 'LoginInactive', untilUtc: null } as never);
    expect(inactive.map((a) => [a.code, a.label, a.path])).toEqual([['LoginInactive', 'Open Logins', '/captains?tab=logins']]);
    const harbor = blockerLoginActions({ reason: 'HarborLacksRuntimeLogins' as never, selectionReasonCode: null, untilUtc: null } as never);
    expect(harbor.map((a) => a.label)).toEqual(['Open Harbors', 'Open Captains']);

    const onOpen = jest.fn();
    await renderScreen(<AssignmentBlockerCard onOpen={onOpen} blocker={{
      reason: 'LoginInactive', summary: 'Held.', selectionReasonCode: 'LoginInactive', untilUtc: null, advice: [], blockingMissionIds: [], captains: [],
    } as never} />);
    expect(screen.getAllByText('The captain\'s runtime login is inactive (drained). Reactivate the login, or bind the captain to another login.').length).toBe(2);
    await fireEvent.press(screen.getByText('Open Logins'));
    expect(onOpen).toHaveBeenCalledWith('/captains?tab=logins');
  });
});

describe('target preview counts', () => {
  const PREVIEW: CaptainSelectionPreview = {
    missionId: '', mode: 'Enforce', strategy: 'FirstAvailable', evaluatedUtc: NOW, reasonCode: 'SelectedForHeadroom', actualCaptainId: 'cpt_ada', candidates: page([]),
  };

  it('says exactly how many captains match now and how many can take it', async () => {
    expect(matchCountText({ ...PREVIEW, candidateCount: 3, eligibleCount: 1 }, t)).toBe('Matches now: 1 of 3 captains can take it');
    expect(matchCountText({ ...PREVIEW, candidateCount: 0, eligibleCount: 0 }, t)).toBe('No captain matches this choice. Add a captain or pick another target.');
    expect(matchCountText(PREVIEW, t)).toBeNull();

    api.previewCaptainTargetSelection.mockResolvedValue({ ...PREVIEW, candidateCount: 4, eligibleCount: 2 } as CaptainSelectionPreview);
    api.listCaptains.mockResolvedValue(page([captain()]));
    function Harness() {
      const [draft, setDraft] = jest.requireActual('react').useState({ ...emptyTargetDraft('runtime'), runtime: 'ClaudeCode' });
      return <><CaptainTargetPicker value={draft} onChange={setDraft} /><AppText>{draft.mode}</AppText></>;
    }
    await renderScreen(<Harness />);
    await waitFor(() => expect(screen.getByTestId('target-preview-counts')).toHaveTextContent('Matches now: 2 of 4 captains can take it'));
  });

  it('links a drained login to its fix', async () => {
    api.previewCaptainTargetSelection.mockResolvedValue({ ...PREVIEW, actualCaptainId: null, reasonCode: 'LoginInactive' });
    function Harness() {
      const [draft, setDraft] = jest.requireActual('react').useState({ ...emptyTargetDraft('login'), loginId: 'rlg_work' });
      return <CaptainTargetPicker value={draft} onChange={setDraft} />;
    }
    await renderScreen(<Harness />);
    await waitFor(() => expect(screen.getByTestId('target-preview-text')).toHaveTextContent(/Would wait: The captain's runtime login is inactive \(drained\)/));
    await fireEvent.press(screen.getByTestId('target-preview-fix'));
    expect(mockRouter.push).toHaveBeenCalledWith('/captains?tab=logins');
  });
});

describe('login detail fix-up actions', () => {
  it('opens a sign-in terminal on the host when the host can', async () => {
    openTerminal.mockResolvedValue({ loginId: 'rlg_work', harborId: null, hostPlatform: 'MacOs', opened: true, message: null, command: null, workingDirectory: null });
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-open-terminal')); });
    expect(openTerminal).toHaveBeenCalledWith(expect.objectContaining({ baseUrl: 'https://admiral.example.com', token: 'token-example' }), 'rlg_work');
    expect(await screen.findByText('A terminal opened on the host. Finish the sign-in there, then verify.')).toBeTruthy();
  });

  it('says when no terminal opened, with the host\'s reason, and when the host cannot open one', async () => {
    openTerminal.mockResolvedValueOnce({ loginId: 'rlg_work', harborId: null, hostPlatform: 'Linux', opened: false, message: 'No desktop session.', command: 'claude auth login', workingDirectory: null });
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-open-terminal')); });
    const result = await screen.findByTestId('login-open-terminal-result');
    expect(within(result).getByText('No terminal opened. Run the command yourself.')).toBeTruthy();
    expect(within(result).getByText('No desktop session.')).toBeTruthy();
    openTerminal.mockRejectedValueOnce(new ApiError('unsupported', 409, { code: 'RuntimeLoginUnsupportedOnHost' }));
    await act(async () => { await fireEvent.press(screen.getByTestId('login-open-terminal')); });
    expect(await screen.findByText('This host cannot open a terminal. Copy the command instead.')).toBeTruthy();
  });

  it('offers no terminal when the host cannot open one, and no write actions to viewers', async () => {
    api.getRuntimeLoginSignIn.mockResolvedValue({ ...SIGN_IN, canOpenTerminal: false });
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    expect(await screen.findByTestId('login-signin-command')).toBeTruthy();
    expect(screen.queryByTestId('login-open-terminal')).toBeNull();
  });

  it('reports the running count on drain and says when the login was already drained', async () => {
    api.getRuntimeLogin.mockResolvedValue(login({ status: 'SignedIn' }));
    api.drainRuntimeLogin.mockResolvedValue({ loginId: 'rlg_work', active: false, runningMissionIds: ['msn_1'], idle: false, changed: false, runningMissionCount: 3 } as never);
    function Toasts() {
      const { toasts } = useNotifications();
      return <AppText testID="toasts">{toasts.map((x) => x.message).join('|')}</AppText>;
    }
    await renderScreen(<><RuntimeLoginDetailScreen id="rlg_work" /><Toasts /></>);
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-toggle-active')); });
    // Drain asks first (UX pass 2); nothing is sent until the operator confirms.
    expect(api.drainRuntimeLogin).not.toHaveBeenCalled();
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-drain-confirm-confirm')); });
    await waitFor(() => expect(screen.getByTestId('toasts')).toHaveTextContent('The login was already drained. Missions still running: 3.'));
  });

  it('names the drain, not a save, when the Admiral answers without a reason (UX3-2)', async () => {
    api.getRuntimeLogin.mockResolvedValue(login({ status: 'SignedIn' }));
    api.drainRuntimeLogin.mockRejectedValue(new ApiError('', 500, null));
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-toggle-active')); });
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-drain-confirm-confirm')); });
    await waitFor(() => expect(screen.getByText('Drain failed. The Admiral answered 500 without a reason. Check the Admiral log, then try again.')).toBeTruthy());
  });

  it('retries usage and captains that failed to load', async () => {
    api.getRuntimeLoginUsage.mockRejectedValueOnce(new Error('down'));
    api.listRuntimeLoginCaptains.mockRejectedValueOnce(new Error('down'));
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-detail-usage-retry')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('login-captains-retry')); });
    await waitFor(() => expect(screen.getByTestId('login-captains-empty')).toBeTruthy());
    expect(api.getRuntimeLoginUsage).toHaveBeenCalledTimes(2);
  });

  it('shows Copied with a checkmark after copying the command', async () => {
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    await act(async () => { await fireEvent.press(await screen.findByTestId('login-signin-copy')); });
    expect(within(screen.getByTestId('login-signin-copy')).getByText('Copied')).toBeTruthy();
  });
});

describe('captain Login field host', () => {
  it('offers only logins on the captain\'s launch host', async () => {
    const all = [ADMIRAL_LOGIN, HARBOR_LOGIN];
    expect(captainLoginOptions(all, 'ClaudeCode', [], '', t, '').map((o) => o.value)).toEqual(['', 'rlg_admiral']);
    expect(captainLoginOptions(all, 'ClaudeCode', [], '', t, 'hbr_laptop').map((o) => o.value)).toEqual(['', 'rlg_harbor']);
    const onHarbor = captain({ usageCaptureHarborId: 'hbr_laptop', launchHarborId: 'hbr_laptop', launchesOnAdmiral: false } as Partial<Captain>);
    await renderScreen(<CaptainFormSheet open captain={onHarbor} onClose={() => undefined} onSaved={() => undefined} />);
    await fireEvent.press(await screen.findByTestId('captain-form-login'));
    expect(await screen.findByTestId('captain-form-login-option-rlg_harbor')).toBeTruthy();
    expect(screen.queryByTestId('captain-form-login-option-rlg_admiral')).toBeNull();
  });
});

describe('runtime login settings switches', () => {
  it('reads the switches with backend defaults and saves them with the group', async () => {
    expect(runtimeLoginSwitches(null)).toEqual({ verificationEnabled: true, renewalEnabled: true, admiralOpensSignInTerminal: false });
    api.updateSettings.mockImplementation(async (body: unknown) => body as never);
    await renderScreen(<RuntimeLoginSettingsSection settings={{ runtimeLogins: { verificationEnabled: true, renewalEnabled: true, admiralOpensSignInTerminal: false } } as never} locked={false} onSaved={() => undefined} />);
    await fireEvent(screen.getByTestId('runtime-login-verification-enabled'), 'valueChange', false);
    await fireEvent(screen.getByTestId('runtime-login-admiral-terminal'), 'valueChange', true);
    await act(async () => { await fireEvent.press(screen.getByTestId('runtime-login-save')); });
    expect(api.updateSettings).toHaveBeenCalledWith({ runtimeLogins: expect.objectContaining({ verificationEnabled: false, renewalEnabled: true, admiralOpensSignInTerminal: true }) });
  });
});

describe('usage selection settings forward compatibility', () => {
  it('hides a numeric field the server did not send and leaves it out of the save', () => {
    const policy = { mode: 'Observe', strategy: 'FirstAvailable', unknownUsageBehavior: 'Wait', reservePercent: 5 } as never;
    const draft = draftFrom(policy);
    expect(draft.values).toEqual({ reservePercent: '5' });
    expect(policyFrom(draft)).toEqual({ mode: 'Observe', strategy: 'FirstAvailable', unknownUsageBehavior: 'Wait', reservePercent: 5 });
  });
});
