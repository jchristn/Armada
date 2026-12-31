import { act, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import * as Clipboard from 'expo-clipboard';
import * as client from 'armada-ai-client';
import { ApiError } from 'armada-ai-client';
import { translateTemplate } from '@dashboard/i18n/catalog';
import { emptyTargetDraft } from '@dashboard/lib/captainTarget';
import { voyageCaptainAssignments } from '@dashboard/lib/voyageDetail';
import type { Captain, CaptainAssignmentOverride, CaptainSelectionPreview, RuntimeLogin, RuntimeLoginSignIn, UsageSnapshotView, WebSocketMessage } from 'armada-ai-client/types/models';
import { CaptainTargetPicker } from '../components/app/CaptainTargetPicker';
import { DispatchForm as AskDispatchForm } from '../components/ask/DispatchForm';
import { useNotifications, notificationHref } from '../notifications/NotificationContext';
import { parsePushData } from '../push/payload';
import { CaptainFormSheet } from '../screens/captains/CaptainFormSheet';
import { CaptainsHubScreen } from '../screens/captains/CaptainsHubScreen';
import { captainLoginOptions } from '../screens/captains/logins/CaptainLoginField';
import { LoginsTab, activeLoginFilters } from '../screens/captains/logins/LoginsTab';
import { RuntimeLoginDetailScreen } from '../screens/captains/logins/RuntimeLoginDetailScreen';
import { captainCountText, loginBadgeTone, loginErrorText, loginNeedsSignIn, loginRoute } from '../screens/captains/logins/loginsModel';
import { loginUsageSpoken, loginUsageText } from '../screens/captains/logins/LoginUsageBars';
import { EmployeePrioritySheet } from '../screens/organization/EmployeePrioritySheet';
import { VoyageCreateScreen } from '../screens/operations/VoyageCreateScreen';
import { AssignmentBlockerCard } from '../screens/operations/mission/MissionCards';
import { explanationLines, hasExplanation } from '../screens/operations/mission/SelectionExplanationView';
import { assignmentPath, assignmentText } from '../screens/operations/voyage/voyageAssignments';
import { page } from '../test/buildFixtures';
import { mockRouter, setMockParams } from '../test/routerMock';
import { renderScreen } from '../test/screen';
import { AppText } from '../components/ui';

jest.mock('armada-ai-client', () => require('../test/buildClientMock').buildClientMockFactory());
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());

const mockAuth = { tenantAdmin: true };
jest.mock('../auth/AuthContext', () => {
  const actual = jest.requireActual('../auth/AuthContext');
  return { ...actual, useAuth: () => ({ ...actual.useAuth(), isAdmin: mockAuth.tenantAdmin, isTenantAdmin: mockAuth.tenantAdmin }) };
});

const api = client as jest.Mocked<typeof client>;
const clipboard = Clipboard as jest.Mocked<typeof Clipboard>;
const t = (key: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', key, null, params);
const NOW = '2026-11-28T12:00:00Z';

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_personal', name: 'personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory',
    configDirectory: '~/.armada/logins/claude-personal', hasApiKey: false, accountEmail: 'personal@example.com', accountPlan: 'Max',
    status: 'SignedIn', active: true, createdUtc: NOW, lastUpdateUtc: NOW, lastVerifiedUtc: NOW, ...over,
  };
}

const PERSONAL = login();
const WORK = login({ id: 'rlg_work', name: 'work', accountEmail: 'work@example.net', status: 'SignedOut', statusDetail: 'Not signed in.' });
const CODEX = login({ id: 'rlg_codex', name: 'codex-a', runtime: 'Codex', accountEmail: 'codex-a@example.com', mode: 'ApiKey', hasApiKey: true, apiKeyPreview: 'abcd', configDirectory: null });

const PERSONAL_USAGE = {
  fiveHourUsedPercent: 38, fiveHourResetsUtc: '2026-11-28T15:00:00Z', weeklyUsedPercent: 60, weeklyResetsUtc: '2026-12-02T00:00:00Z',
  remainingPercent: 40, band: 'Comfortable', observedUtc: NOW, stale: false, status: 'Ok', snapshotCount: 1,
};

function snapshot(fiveHourUsed: number | null, weeklyUsed: number | null): UsageSnapshotView {
  return {
    capturedUtc: NOW, status: 'Ok', stale: false,
    windows: [
      { name: 'five_hour', windowMinutes: 300, usedPercent: fiveHourUsed, resetsUtc: '2026-11-28T15:00:00Z', model: null },
      { name: 'seven_day', windowMinutes: 10080, usedPercent: weeklyUsed, resetsUtc: '2026-12-02T00:00:00Z', model: null },
    ],
  } as unknown as UsageSnapshotView;
}

function captain(over: Partial<Captain> = {}): Captain {
  return {
    id: 'cpt_ada', tenantId: 'ten_1', name: 'Ada', runtime: 'ClaudeCode',
    systemInstructions: null, model: null, allowedDuties: [], state: 'Idle', processId: null, recoveryAttempts: 0,
    lastHeartbeatUtc: NOW, createdUtc: NOW, lastUpdateUtc: NOW, ...over,
  };
}

const SIGN_IN: RuntimeLoginSignIn = {
  loginId: 'rlg_work', hostPlatform: 'MacOs', configDirectory: '~/.armada/logins/claude-work',
  commands: [
    { shell: 'PowerShell', command: '$env:CLAUDE_CONFIG_DIR="~/.armada/logins/claude-work"; claude auth login' },
    { shell: 'Posix', command: 'CLAUDE_CONFIG_DIR=~/.armada/logins/claude-work claude auth login' },
  ],
  notes: ['Sign in as work@example.net.'], canOpenTerminal: false,
};

beforeEach(() => {
  jest.clearAllMocks();
  mockAuth.tenantAdmin = true;
  setMockParams({});
  api.listRuntimeLogins.mockResolvedValue(page([PERSONAL, WORK, CODEX]));
  api.enumerateRuntimeLogins.mockResolvedValue(page([{ ...PERSONAL, usage: PERSONAL_USAGE }, WORK, CODEX] as RuntimeLogin[]));
  api.listHarbors.mockResolvedValue([]);
  api.getRuntimeLoginUsage.mockImplementation(async (id: string) => ({
    loginId: id, captainIds: [], evaluatedUtc: NOW, snapshots: id === 'rlg_personal' ? [snapshot(38, 60)] : [],
  }));
  api.listRuntimeLoginCaptains.mockImplementation(async (id: string) => page(id === 'rlg_personal' ? [captain({ loginId: 'rlg_personal' })] : []));
  api.listCaptains.mockResolvedValue(page([captain({ loginId: 'rlg_personal' }), captain({ id: 'cpt_bob', name: 'Bob', runtime: 'Codex' })]));
  api.listModelEndpoints.mockResolvedValue([]);
  api.listUsers.mockResolvedValue(page([]));
});

describe('login model', () => {
  it('maps status to a badge tone and spoken usage, never zero for unknown', () => {
    expect(loginBadgeTone('SignedIn')).toBe('success');
    expect(loginBadgeTone('SignedOut')).toBe('error');
    expect(loginBadgeTone('Unreachable')).toBe('warning');
    expect(loginBadgeTone('Unverified')).toBe('skipped');
    const rel = () => 'in 2 hours';
    expect(loginUsageSpoken(loginUsageText({ fiveHour: { name: 'five_hour', windowMinutes: 300, usedPercent: 85, resetsUtc: NOW } as never, weekly: null, capturedUtc: null, stale: false, status: 'Ok', apiKey: false }, {}, t, rel)))
      .toBe('5-hour usage, 15% left, Warning, Resets in 2 hours, Weekly, Unknown');
    expect(loginUsageSpoken(loginUsageText({ fiveHour: null, weekly: null, capturedUtc: null, stale: false, status: null, apiKey: true }, {}, t, rel))).toBe('API key: no plan limits');
    expect(loginUsageText(null, { failed: true }, t, rel).note).toBe('Usage could not be loaded');
    expect(captainCountText(null, t)).toBeNull();
    expect(captainCountText(0, t)).toBe('No captains');
    expect(captainCountText(3, t)).toBe('3 captains');
    expect(captainCountText(1, t)).toBe('1 captain');
    expect(loginRoute('rlg_a b')).toBe('/captains/logins/rlg_a%20b');
    expect(loginNeedsSignIn(WORK)).toBe(true);
    expect(loginNeedsSignIn(CODEX)).toBe(false);
    expect(activeLoginFilters({ runtime: 'Codex', host: '', status: 'SignedOut', name: 'x', accountEmail: '' })).toBe(2);
  });

  it('explains login API errors in operator words', () => {
    const err = new ApiError('conflict', 409, { code: 'RuntimeLoginMismatch' });
    expect(loginErrorText(err, 'fallback', t)).toBe('The login and the captain must use the same harness on the same host.');
    expect(loginErrorText(new Error('boom'), 'fallback', t)).toBe('boom');
  });

  it('offers only logins of the runtime, host default first, and keeps a foreign binding visible', () => {
    const options = captainLoginOptions([PERSONAL, WORK, CODEX], 'ClaudeCode', [], 'rlg_codex', t);
    expect(options.map((o) => o.value)).toEqual(['', 'rlg_personal', 'rlg_work', 'rlg_codex']);
    expect(options[0].label).toBe('Host default login');
    expect(options[1]).toMatchObject({ label: 'personal@example.com (personal)', description: 'Admiral host · Signed in' });
    expect(options[3].label).toContain('(different runtime or host)');
  });
});

describe('Logins tab', () => {
  it('lists each account with harness, host, captains, status text and both usage bars', async () => {
    await renderScreen(<LoginsTab />);
    const row = await screen.findByTestId('login-row-rlg_personal');
    expect(within(row).getByText('personal@example.com')).toBeTruthy();
    await waitFor(() => expect(within(row).getByText('Claude Code · Admiral host · 1 captain')).toBeTruthy());
    expect(within(row).getByText('Signed in')).toBeTruthy();
    expect(within(row).getByText('62% left')).toBeTruthy();
    expect(within(row).getByText('40% left')).toBeTruthy();
    expect(within(row).getAllByText(/^Resets /).length).toBe(2);
    // The row is one screen reader element that says everything shown, status in words.
    expect(row.props.accessibilityLabel).toContain('Signed in');
    expect(row.props.accessibilityLabel).toContain('5-hour usage, 62% left, Resets');
    const work = screen.getByTestId('login-row-rlg_work');
    expect(within(work).getByText('Signed out')).toBeTruthy();
    expect(within(work).getByText('No usage yet')).toBeTruthy();
    expect(within(screen.getByTestId('login-row-rlg_codex')).getByText('API key: no plan limits')).toBeTruthy();
    // Usage comes with the rows and captain counts from one captains read: no request per row.
    expect(api.getRuntimeLoginUsage).not.toHaveBeenCalled();
    expect(api.listRuntimeLoginCaptains).not.toHaveBeenCalled();
    // The bar fills with what is left (UX pass 2) and says what its number counts.
    expect(within(screen.getByTestId('login-usage-rlg_personal-five-hour')).getByRole('progressbar').props.accessibilityValue)
      .toMatchObject({ now: 62, text: '38% used, 62% left' });
  });

  it('filters on the server and opens a login', async () => {
    await renderScreen(<LoginsTab />);
    await screen.findByTestId('login-row-rlg_personal');
    await fireEvent.press(screen.getByTestId('logins-filters'));
    await fireEvent.press(screen.getByTestId('logins-filter-status'));
    await fireEvent.press(await screen.findByTestId('logins-filter-status-option-SignedOut'));
    await waitFor(() => expect(api.enumerateRuntimeLogins).toHaveBeenLastCalledWith(expect.objectContaining({ status: 'SignedOut', sortBy: 'Name', includeUsage: true })));
    await fireEvent.press(screen.getByTestId('login-row-rlg_personal'));
    expect(mockRouter.push).toHaveBeenCalledWith('/captains/logins/rlg_personal');
  });

  it('says what to do when there are no logins, and offers retry when loading fails', async () => {
    api.enumerateRuntimeLogins.mockResolvedValue(page([]));
    await renderScreen(<LoginsTab />);
    expect(await screen.findByText('No logins yet: captains use the host default login. Add a login or discover existing ones.')).toBeTruthy();
    expect(screen.getByText(/armada runtime-login add/)).toBeTruthy();
  });

  it('shows the error with Retry', async () => {
    api.enumerateRuntimeLogins.mockRejectedValue(new Error('Admiral unreachable'));
    await renderScreen(<LoginsTab />);
    expect(await screen.findByText('Admiral unreachable')).toBeTruthy();
    api.enumerateRuntimeLogins.mockResolvedValue(page([PERSONAL]));
    await fireEvent.press(screen.getByText('Retry'));
    expect(await screen.findByTestId('login-row-rlg_personal')).toBeTruthy();
  });

  it('is a tab of the Captains hub', async () => {
    setMockParams({ tab: 'logins' });
    await renderScreen(<CaptainsHubScreen />);
    expect(screen.getByTestId('hub-tab-logins')).toBeTruthy();
    expect(await screen.findByTestId('logins-list')).toBeTruthy();
  });
});

describe('Login detail', () => {
  it('verifies the login and shows the new status', async () => {
    api.getRuntimeLogin.mockResolvedValue(PERSONAL);
    api.verifyRuntimeLogin.mockResolvedValue({ ...PERSONAL, status: 'Expired' });
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_personal" />);
    expect(await screen.findByTestId('login-detail-identity')).toHaveTextContent('personal@example.com');
    expect(screen.getByText('Claude Code login on Admiral host')).toBeTruthy();
    expect(await screen.findByTestId('login-captain-cpt_ada')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('login-verify')); });
    expect(api.verifyRuntimeLogin).toHaveBeenCalledWith('rlg_personal');
    await waitFor(() => expect(within(screen.getByTestId('login-detail-status')).getByText('Expired')).toBeTruthy());
  });

  it('shows the sign-in command per shell with the host\'s shell first, and copies it', async () => {
    api.getRuntimeLogin.mockResolvedValue(WORK);
    api.getRuntimeLoginSignIn.mockResolvedValue(SIGN_IN);
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    expect(await screen.findByTestId('login-detail-attention')).toBeTruthy();
    // macOS prefers bash / zsh over PowerShell.
    expect(await screen.findByTestId('login-signin-command')).toHaveTextContent('CLAUDE_CONFIG_DIR=~/.armada/logins/claude-work claude auth login');
    await act(async () => { await fireEvent.press(screen.getByTestId('login-signin-copy')); });
    expect(clipboard.setStringAsync).toHaveBeenLastCalledWith('CLAUDE_CONFIG_DIR=~/.armada/logins/claude-work claude auth login');
    await fireEvent.press(screen.getByTestId('login-signin-shell-PowerShell'));
    await act(async () => { await fireEvent.press(screen.getByTestId('login-signin-copy')); });
    expect(clipboard.setStringAsync).toHaveBeenLastCalledWith('$env:CLAUDE_CONFIG_DIR="~/.armada/logins/claude-work"; claude auth login');
    await act(async () => { await fireEvent.press(screen.getByTestId('login-signin-copy-directory')); });
    expect(clipboard.setStringAsync).toHaveBeenLastCalledWith('~/.armada/logins/claude-work');
    expect(screen.getByText('• Sign in as work@example.net.')).toBeTruthy();
  });

  it('opens the sign-in command while a sign-in expires soon and says renewal cannot extend it', async () => {
    api.getRuntimeLogin.mockResolvedValue({ ...PERSONAL, loginExpiresUtc: new Date(Date.now() + 2 * 86400000).toISOString() });
    api.getRuntimeLoginSignIn.mockResolvedValue(SIGN_IN);
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_personal" />);
    expect(await screen.findByTestId('login-detail-attention')).toBeTruthy();
    expect(screen.getByText(/Renewing the access token does not extend it\./)).toBeTruthy();
    expect(await screen.findByTestId('login-signin-command')).toBeTruthy();
  });

  it('sets an API key through a secure field and shows only the preview', async () => {
    api.getRuntimeLogin.mockResolvedValue(CODEX);
    api.setRuntimeLoginApiKey.mockResolvedValue({ loginId: 'rlg_codex', hasApiKey: true, apiKeyPreview: 'wxyz', apiKeyUpdatedUtc: NOW });
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_codex" />);
    expect(await screen.findByTestId('login-detail-key-value')).toHaveTextContent('ends abcd');
    await fireEvent.press(screen.getByTestId('login-set-key'));
    const input = await screen.findByTestId('login-key-input');
    expect(input.props.secureTextEntry).toBe(true);
    await fireEvent.changeText(input, 'sk-example-secret-wxyz');
    await act(async () => { await fireEvent.press(screen.getByTestId('login-key-save')); });
    expect(api.setRuntimeLoginApiKey).toHaveBeenCalledWith('rlg_codex', 'sk-example-secret-wxyz');
    await waitFor(() => expect(screen.getByTestId('login-detail-key-value')).toHaveTextContent('ends wxyz'));
    expect(screen.queryByText(/sk-example-secret/)).toBeNull();
  });

  it('hides write actions from viewers and tells them who can fix the login', async () => {
    mockAuth.tenantAdmin = false;
    api.getRuntimeLogin.mockResolvedValue(WORK);
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_work" />);
    expect(await screen.findByTestId('login-detail-attention')).toBeTruthy();
    expect(screen.queryByTestId('login-verify')).toBeNull();
    expect(screen.queryByTestId('login-signin-disclosure')).toBeNull();
    expect(screen.getByText(/Ask a tenant administrator to sign it in again./)).toBeTruthy();
    expect(api.getRuntimeLoginSignIn).not.toHaveBeenCalled();
  });

  it('says when the login does not exist', async () => {
    api.getRuntimeLogin.mockRejectedValue(new ApiError('Not found', 404, null));
    await renderScreen(<RuntimeLoginDetailScreen id="rlg_gone" />);
    expect(await screen.findByTestId('login-detail-missing')).toBeTruthy();
  });
});

describe('Captain Login field', () => {
  it('binds a captain to a login of its runtime', async () => {
    const ada = captain();
    api.updateCaptain.mockResolvedValue({ ...ada, loginId: 'rlg_personal' });
    await renderScreen(<CaptainFormSheet open captain={ada} onClose={() => undefined} onSaved={() => undefined} />);
    await fireEvent.press(await screen.findByTestId('captain-form-login'));
    expect(screen.queryByTestId('captain-form-login-option-rlg_codex')).toBeNull();
    await fireEvent.press(await screen.findByTestId('captain-form-login-option-rlg_work'));
    // A signed out login warns that the captain will wait.
    expect(await screen.findByText('Captains on this login wait until it is signed in and active.')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('captain-form-save')); });
    expect(api.updateCaptain).toHaveBeenCalledWith('cpt_ada', expect.objectContaining({ loginId: 'rlg_work' }));
  });
});

const SELECTED_PREVIEW: CaptainSelectionPreview = {
  missionId: '', mode: 'Enforce', strategy: 'MostRemainingAllowance', evaluatedUtc: NOW, reasonCode: 'SelectedForHeadroom',
  actualCaptainId: 'cpt_ada', runnerUpCaptainId: 'cpt_bob', selectedLoginId: 'rlg_personal', selectedBand: 'Comfortable', selectedAvailablePercent: 62,
  candidates: page([]),
};

describe('captain target picker', () => {
  function Harness({ initial = emptyTargetDraft() }: { initial?: ReturnType<typeof emptyTargetDraft> }) {
    const [draft, setDraft] = jest.requireActual('react').useState(initial);
    return <><CaptainTargetPicker value={draft} onChange={setDraft} /><AppText testID="draft">{JSON.stringify(draft)}</AppText></>;
  }

  it('switches modes with Strict on by default for login and runtime, and previews who would run it', async () => {
    api.previewCaptainTargetSelection.mockResolvedValue(SELECTED_PREVIEW);
    await renderScreen(<Harness />);
    expect(screen.queryByTestId('target-strict')).toBeNull();
    await fireEvent.press(screen.getByTestId('target-mode'));
    await fireEvent.press(await screen.findByTestId('target-mode-option-lowestUsage'));
    expect(JSON.parse(screen.getByTestId('draft').props.children)).toMatchObject({ mode: 'lowestUsage', strict: true });
    expect(screen.getByTestId('target-preview-text')).toHaveTextContent('Choose who runs it to see where it will run.');
    await fireEvent.press(screen.getByTestId('target-runtime'));
    await fireEvent.press(await screen.findByTestId('target-runtime-option-ClaudeCode'));
    await waitFor(() => expect(api.previewCaptainTargetSelection).toHaveBeenCalledWith(
      { target: { kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true }, maxResults: 5 }, expect.anything()));
    await waitFor(() => expect(screen.getByTestId('target-preview-text')).toHaveTextContent(
      'Will run on Claude Code, Ada as personal@example.com (62% of the limit left) Plenty left. Runner-up: Bob'));
    await fireEvent.press(screen.getByTestId('target-mode'));
    await fireEvent.press(await screen.findByTestId('target-mode-option-captain'));
    expect(JSON.parse(screen.getByTestId('draft').props.children)).toMatchObject({ mode: 'captain', strict: false });
  });

  it('explains why the work would wait and links to the fix', async () => {
    api.previewCaptainTargetSelection.mockResolvedValue({ ...SELECTED_PREVIEW, actualCaptainId: null, reasonCode: 'LoginSignedOut' });
    await renderScreen(<Harness initial={{ ...emptyTargetDraft('login'), loginId: 'rlg_work' }} />);
    await waitFor(() => expect(screen.getByTestId('target-preview-text')).toHaveTextContent(
      'Would wait: The captain\'s runtime login is signed out, expired, unreachable or missing. Sign in again on its host, then verify it.'));
    await fireEvent.press(screen.getByTestId('target-preview-fix'));
    expect(mockRouter.push).toHaveBeenCalledWith('/captains?tab=logins');
  });

  it('says when the server has no preview', async () => {
    api.previewCaptainTargetSelection.mockRejectedValue(new ApiError('Not found', 404, null));
    await renderScreen(<Harness initial={{ ...emptyTargetDraft('runtime'), runtime: 'Codex' }} />);
    await waitFor(() => expect(screen.getByTestId('target-preview-text')).toHaveTextContent(/Preview unavailable on this server\./));
  });

  it('Ask /dispatch sends the target as the voyage-wide captainTarget', async () => {
    api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'api' } as never]));
    api.listPipelines.mockResolvedValue(page([]));
    api.previewCaptainTargetSelection.mockResolvedValue(SELECTED_PREVIEW);
    const onSubmit = jest.fn();
    await renderScreen(<AskDispatchForm busy={false} onSubmit={onSubmit} onCancel={() => undefined} />);
    await fireEvent.changeText(await screen.findByTestId('dispatch-mission-0-title'), 'Fix it');
    await fireEvent.press(screen.getByTestId('dispatch-target-mode'));
    await fireEvent.press(await screen.findByTestId('dispatch-target-mode-option-runtime'));
    await fireEvent.press(screen.getByTestId('dispatch-submit'));
    expect(onSubmit).not.toHaveBeenCalled();
    expect(await screen.findByText('Choose a runtime.')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('dispatch-target-runtime'));
    await fireEvent.press(await screen.findByTestId('dispatch-target-runtime-option-Codex'));
    await fireEvent.press(screen.getByTestId('dispatch-submit'));
    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      vesselId: 'vsl_1', captainTarget: { kind: 'Runtime', runtime: 'Codex', strategy: 'FirstAvailable', strict: true },
    }));
  });

  it('Ask /dispatch names the employee or the duty that does the work', async () => {
    api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'api' } as never]));
    api.listPipelines.mockResolvedValue(page([{ id: 'ppl_1', name: 'Reviewed' } as never]));
    api.enumerateEmployees.mockResolvedValue(page([{ id: 'emp_ops', name: 'DevOps Engineer', active: true, status: 'Active', duties: ['Operate'] } as never]));
    const onSubmit = jest.fn();
    await renderScreen(<AskDispatchForm busy={false} onSubmit={onSubmit} onCancel={() => undefined} />);
    await fireEvent.changeText(await screen.findByTestId('dispatch-mission-0-title'), 'Push the image');
    await fireEvent.press(screen.getByTestId('dispatch-pipeline'));
    await fireEvent.press(await screen.findByTestId('dispatch-pipeline-option-employee:emp_ops'));
    await fireEvent.press(screen.getByTestId('dispatch-submit'));
    expect(onSubmit.mock.calls[0][0]).toMatchObject({ vesselId: 'vsl_1', missions: [{ title: 'Push the image', employee: 'emp_ops' }] });
    expect(onSubmit.mock.calls[0][0].pipelineId).toBeUndefined();
    await fireEvent.press(screen.getByTestId('dispatch-pipeline'));
    await fireEvent.press(await screen.findByTestId('dispatch-pipeline-option-duty:Operate'));
    await fireEvent.press(screen.getByTestId('dispatch-submit'));
    expect(onSubmit.mock.calls[1][0].missions[0]).toMatchObject({ duty: 'Operate' });
    expect(onSubmit.mock.calls[1][0].missions[0].employee).toBeUndefined();
  });

  it('Create Voyage sends the voyage-wide choice as an all-steps assignment and a mission\'s own target', async () => {
    api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'api' } as never]));
    api.listPipelines.mockResolvedValue(page([]));
    api.enumerateEmployees.mockResolvedValue(page([]));
    api.getSettings.mockResolvedValue({} as never);
    api.previewCaptainTargetSelection.mockResolvedValue(SELECTED_PREVIEW);
    api.createVoyage.mockResolvedValue({ id: 'vyg_1' } as never);
    await renderScreen(<VoyageCreateScreen />);
    await fireEvent.changeText(screen.getByTestId('voyage-title'), 'Release');
    await fireEvent.press(screen.getByTestId('voyage-vessel'));
    await fireEvent.press(await screen.findByTestId('voyage-vessel-option-vsl_1'));
    await fireEvent.changeText(screen.getByTestId('voyage-mission-title-0'), 'Docs');
    await fireEvent.press(screen.getByTestId('voyage-target-mode'));
    await fireEvent.press(await screen.findByTestId('voyage-target-mode-option-login'));
    await fireEvent.press(screen.getByTestId('voyage-target-login'));
    await fireEvent.press(await screen.findByTestId('voyage-target-login-option-rlg_personal'));
    await fireEvent.press(screen.getByTestId('voyage-mission-target-add-0'));
    await fireEvent.press(screen.getByTestId('voyage-mission-target-0-captain'));
    await fireEvent.press(await screen.findByTestId('voyage-mission-target-0-captain-option-cpt_bob'));
    await act(async () => { await fireEvent.press(screen.getByTestId('voyage-create-submit')); });
    expect(api.createVoyage).toHaveBeenCalledWith(expect.objectContaining({
      captainAssignments: [{ employeeName: '*', strictCaptain: true, loginId: 'rlg_personal' }],
      missions: [expect.objectContaining({ title: 'Docs', captainTarget: { kind: 'Captain', captainId: 'cpt_bob', strict: false } })],
    }));
  });
});

describe('employee priorities', () => {
  it('matches on a captain and a login and saves the employee strategy', async () => {
    const onSave = jest.fn(async () => undefined);
    // "Matches now" is the router's own count for the unsaved list (POST employee-priorities/preview).
    api.previewEmployeePriorities.mockImplementation(async (body) => ({
      employeeId: null, employeeName: 'Worker', duty: 'Build', unsaved: true, priorityAvailability: 'FallThrough', priorityExhaustion: 'Wait', generalFallback: false,
      selectedIndex: 0, captainCount: 2, evaluatedUtc: '',
      priorities: (body.captainPriorities ?? []).map((priority, index) => {
        const n = priority.loginId === 'rlg_work' ? 0 : 1;
        return { index, priority, considered: true, matchCount: n, eligibleCount: n, freeCount: n, reasonCode: null };
      }),
    }));
    await renderScreen(<EmployeePrioritySheet employee={{ name: 'Worker', captainPriorities: [{ runtime: 'ClaudeCode' }] }} onClose={() => undefined} onSave={onSave} />);
    await waitFor(() => expect(screen.getByTestId('priority-matches-0')).toHaveTextContent('Matches now: 1 captain, 1 can take work, 1 free'));
    expect(api.previewEmployeePriorities).toHaveBeenCalledWith(expect.objectContaining({ employee: 'Worker', captainPriorities: [{ runtime: 'ClaudeCode' }] }), expect.anything());
    await fireEvent.press(screen.getByTestId('priority-login-0'));
    await fireEvent.press(await screen.findByTestId('priority-login-0-option-rlg_work'));
    expect(await screen.findByText('Matches no captain today')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('employee-strategy'));
    await fireEvent.press(await screen.findByTestId('employee-strategy-option-MostRemainingAllowance'));
    await act(async () => { await fireEvent.press(screen.getByText('Save')); });
    expect(onSave).toHaveBeenCalledWith(expect.objectContaining({
      captainPriorities: [{ runtime: 'ClaudeCode', loginId: 'rlg_work' }], selectionStrategy: 'MostRemainingAllowance',
    }));
  });
});

describe('voyage assignments and mission explanations', () => {
  it('reads and describes assignment rows', () => {
    const rows = [{ employeeName: 'Worker', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance' as const, strictCaptain: true }];
    expect(voyageCaptainAssignments({ captainAssignments: rows })).toEqual(rows);
    const pinned: CaptainAssignmentOverride = { employeeName: 'Judge', captainId: 'cpt_ada', fallbackTier: 'Standard' };
    expect(assignmentText(rows[0], t)).toBe('Lowest usage of Claude Code (strict)');
    expect(assignmentText(pinned, t, { captainName: () => 'Ada' })).toBe('Captain Ada, fallback: Standard');
    expect(assignmentText({ employeeName: 'Worker', loginId: 'rlg_personal' }, t, { loginName: () => 'personal@example.com' })).toBe('Any captain on personal@example.com');
    expect(assignmentPath({ employeeName: 'Worker', loginId: 'rlg_personal' })).toBe('/captains/logins/rlg_personal');
    expect(assignmentPath(pinned)).toBe('/captains/cpt_ada');
    expect(assignmentPath(rows[0])).toBeNull();
  });

  it('explains which login won and why', () => {
    const fields = {
      target: { kind: 'Runtime' as const, runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance' as const, strict: true },
      targetSource: 'Mission' as const, effectiveStrategy: 'MostRemainingAllowance' as const, strategySource: 'Mission' as const,
      selectedLoginId: 'rlg_personal', selectedBand: 'Comfortable' as const, selectedAvailablePercent: 62, selectedRoutingBucket: 'RequestedTarget',
    };
    expect(hasExplanation(fields)).toBe(true);
    expect(hasExplanation({})).toBe(false);
    const lines = explanationLines(fields, new Map([['rlg_personal', PERSONAL]]), t);
    expect(lines.map((l) => `${l.label}: ${l.value}`)).toEqual([
      'Asked for: Lowest usage of Claude Code (strict) from the mission',
      'Strategy: Lowest usage from the mission',
      'Runs as: personal@example.com (Signed in), Comfortable, 62% left',
      'Matched by: Requested target',
    ]);
    expect(explanationLines({ targetSource: 'Server' }, new Map(), t)[2].value).toBe('Host default login');
    // A host default login has no usage reading: its band says so in words, not "Unknown".
    expect(explanationLines({ targetSource: 'Server', selectedBand: 'Unknown' }, new Map(), t)[2].value).toBe('Host default login, Usage unknown');
  });

  it('shows the runtime login step that frees a waiting mission', async () => {
    const onOpen = jest.fn();
    await renderScreen(<AssignmentBlockerCard onOpen={onOpen} blocker={{
      reason: 'LoginSignedOut', summary: 'Waiting for a login.', selectionReasonCode: 'LoginSignedOut', untilUtc: null,
      advice: [], blockingMissionIds: [], captains: [],
    } as never} />);
    expect(screen.getByTestId('mission-blocker-login-LoginSignedOut')).toBeTruthy();
    expect(screen.getAllByText('The captain\'s runtime login is signed out, expired, unreachable or missing. Sign in again on its host, then verify it.').length).toBeGreaterThan(0);
    await fireEvent.press(screen.getByText('Open Logins'));
    expect(onOpen).toHaveBeenCalledWith('/captains?tab=logins');
  });

  it('says who holds a mission that waits for a plan change', async () => {
    await renderScreen(<AssignmentBlockerCard onOpen={jest.fn()} blocker={{
      reason: 'AwaitingAmendment', summary: 'english', summaryKey: 'Finding {{finding}} says the plan is wrong. {{holder}} is answering it in mission {{mission}}.',
      summaryParams: { finding: 'fnd_1', holder: 'Planner Ana', mission: 'msn_plan' }, untilUtc: null, advice: [], blockingMissionIds: ['msn_plan'], captains: [],
    } as never} />);
    expect(screen.getByText('Finding fnd_1 says the plan is wrong. Planner Ana is answering it in mission msn_plan.')).toBeTruthy();
    expect(screen.getByText('Waiting for a plan change')).toBeTruthy();
  });
});

describe('login notifications', () => {
  function Probe() {
    const { notifications } = useNotifications();
    return <AppText testID="probe">{JSON.stringify(notifications.map((n) => ({ title: n.title, href: notificationHref(n) })))}</AppText>;
  }

  it('notifies once when a login signs out and again after it verifies and signs out again', async () => {
    const { socket } = await renderScreen(<Probe />);
    const changed = (status: string): WebSocketMessage => ({ type: 'login.changed', timestamp: NOW, data: { loginId: 'rlg_work', name: 'work', runtime: 'ClaudeCode', kind: 'StatusChanged', status, changedUtc: NOW } } as never);
    await act(async () => { socket.message(changed('SignedOut')); });
    await act(async () => { socket.message(changed('SignedOut')); });
    let shown = JSON.parse(screen.getByTestId('probe').props.children);
    expect(shown).toEqual([{ title: 'Runtime login signed out', href: '/captains/logins/rlg_work' }]);
    await act(async () => { socket.message(changed('SignedIn')); });
    await act(async () => { socket.message(changed('SignedOut')); });
    await act(async () => { socket.message({ type: 'login.renewal_failed', timestamp: NOW, data: { id: 'evt_1', entityId: 'rlg_personal' } } as never); });
    shown = JSON.parse(screen.getByTestId('probe').props.children);
    expect(shown.map((n: { title: string }) => n.title)).toEqual(['Runtime login renewal failed', 'Runtime login signed out', 'Runtime login signed out']);
  });

  it('accepts a login push and opens the login, never with Approve or Deny', () => {
    const payload = parsePushData({ kind: 'login_signed_out', url: '/captains/logins/rlg_work', entityId: 'rlg_work' });
    expect(payload).toMatchObject({ kind: 'login_signed_out', path: '/captains/logins/rlg_work', entityId: 'rlg_work' });
    expect(parsePushData({ kind: 'login_renewal_failed', url: 'https://evil.example.com/x' })?.path).toBeNull();
  });
});
