import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import DeleteLoginDialog from './DeleteLoginDialog';
import LoginEditModal, { buildLoginUpdate } from './LoginEditModal';
import BindCaptainsDialog from './BindCaptainsDialog';
import SignInHelpDialog from './SignInHelpDialog';
import {
  ApiError, deleteRuntimeLogin, getRuntimeLoginSignIn, listCaptains, listRuntimeLoginCaptains, listRuntimeLogins, setRuntimeLoginApiKey, updateCaptain, updateRuntimeLogin,
} from '../../api/client';
import type { Captain, RuntimeLogin } from '../../types/models';

vi.mock('../../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/client')>()),
  deleteRuntimeLogin: vi.fn(),
  getRuntimeLoginSignIn: vi.fn(),
  listCaptains: vi.fn(),
  listRuntimeLoginCaptains: vi.fn(),
  listRuntimeLogins: vi.fn(),
  setRuntimeLoginApiKey: vi.fn(),
  updateCaptain: vi.fn(),
  updateRuntimeLogin: vi.fn(),
  verifyRuntimeLogin: vi.fn(),
}));

vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  const value = { t, locale: 'en', formatDateTime: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '' };
  return { useLocale: () => value };
});

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: 'personal@example.com', status: 'SignedIn', active: true, createdUtc: '', lastUpdateUtc: '', ...over,
  };
}

function captain(id: string, name: string, over: Partial<Captain> = {}): Captain {
  return { id, name, runtime: 'ClaudeCode', state: 'Idle', tenantId: null, model: null, systemInstructions: null, supportsPlanningSessions: true,
    planningSessionSupportReason: null, allowedPersonas: null, preferredPersona: null, processId: null, recoveryAttempts: 0, lastHeartbeatUtc: null,
    createdUtc: '', lastUpdateUtc: '', ...over } as Captain;
}

function page<T>(objects: T[], totalRecords = objects.length) {
  return { success: true, pageNumber: 1, pageSize: 100, totalPages: 1, totalRecords, totalMs: 1, objects };
}

beforeEach(() => vi.clearAllMocks());

describe('DeleteLoginDialog', () => {
  it('names the bound captains and unbinds them by default', async () => {
    vi.mocked(listRuntimeLoginCaptains).mockResolvedValue(page([captain('cpt_a', 'alpha'), captain('cpt_b', 'bravo')]) as never);
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login(), login({ id: 'rlg_2', name: 'Work', accountEmail: 'work@example.net' })]) as never);
    vi.mocked(deleteRuntimeLogin).mockResolvedValue({ loginId: 'rlg_1', captainIds: ['cpt_a', 'cpt_b'] });
    const onDeleted = vi.fn();
    render(<DeleteLoginDialog login={login()} onClose={vi.fn()} onDeleted={onDeleted} />);
    expect(await screen.findByText('alpha')).toBeInTheDocument();
    expect(screen.getByText('bravo')).toBeInTheDocument();
    expect(screen.getByText('2 captains run as this login:')).toBeInTheDocument();
    expect(listRuntimeLogins).toHaveBeenCalledWith(expect.objectContaining({ runtime: 'ClaudeCode', admiralHostOnly: true }));
    fireEvent.click(screen.getByRole('button', { name: 'Delete login' }));
    await waitFor(() => expect(deleteRuntimeLogin).toHaveBeenCalledWith('rlg_1', { unbind: true }));
    expect(onDeleted).toHaveBeenCalled();
  });

  it('moves the captains to a replacement login of the same runtime and host', async () => {
    vi.mocked(listRuntimeLoginCaptains).mockResolvedValue(page([captain('cpt_a', 'alpha')]) as never);
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login(), login({ id: 'rlg_2', name: 'Work', accountEmail: 'work@example.net' }), login({ id: 'rlg_3', runtime: 'Codex' })]) as never);
    vi.mocked(deleteRuntimeLogin).mockResolvedValue({ loginId: 'rlg_1', replacementLoginId: 'rlg_2', captainIds: ['cpt_a'] });
    render(<DeleteLoginDialog login={login()} onClose={vi.fn()} onDeleted={vi.fn()} />);
    await screen.findByText('alpha');
    fireEvent.click(screen.getByRole('radio', { name: 'Move to another login' }));
    fireEvent.click(screen.getByRole('button', { name: 'Delete login' }));
    expect(await screen.findByText('Choose the login the captains move to.')).toBeInTheDocument();
    const select = screen.getByRole('combobox', { name: 'Replacement login' });
    expect(Array.from((select as HTMLSelectElement).options).map((o) => o.value)).toEqual(['', 'rlg_2']);
    fireEvent.change(select, { target: { value: 'rlg_2' } });
    fireEvent.click(screen.getByRole('button', { name: 'Delete login' }));
    await waitFor(() => expect(deleteRuntimeLogin).toHaveBeenCalledWith('rlg_1', { replacementLoginId: 'rlg_2' }));
  });

  it('deletes a login with no captains without options and shows server errors in operator words', async () => {
    vi.mocked(listRuntimeLoginCaptains).mockResolvedValue(page([]) as never);
    vi.mocked(listRuntimeLogins).mockResolvedValue(page([login()]) as never);
    vi.mocked(deleteRuntimeLogin).mockRejectedValue(new ApiError('busy', 409, { code: 'RuntimeLoginBusy', runningMissionIds: ['msn_1'] }));
    render(<DeleteLoginDialog login={login()} onClose={vi.fn()} onDeleted={vi.fn()} />);
    expect(await screen.findByText('No captains run as this login.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Delete login' }));
    await waitFor(() => expect(deleteRuntimeLogin).toHaveBeenCalledWith('rlg_1', {}));
    expect(await screen.findByText(/Drain it, wait for them to finish/)).toBeInTheDocument();
  });
});

describe('LoginEditModal', () => {
  it('sends only changed fields and clears the cap with 0', () => {
    const l = login({ maxConcurrentMissions: 2, notes: 'n' });
    expect(buildLoginUpdate(l, { name: 'Personal', configDirectory: '', maxConcurrentMissions: '2', notes: 'n', active: true, apiKey: '' })).toEqual({});
    expect(buildLoginUpdate(l, { name: 'Home', configDirectory: '~/.armada/logins/home', maxConcurrentMissions: '', notes: '', active: false, apiKey: '' }))
      .toEqual({ name: 'Home', configDirectory: '~/.armada/logins/home', maxConcurrentMissions: 0, notes: '', active: false });
  });

  it('saves edits and rotates an API key, showing only the preview', async () => {
    const l = login({ mode: 'ApiKey', hasApiKey: true, apiKeyPreview: 'abcd' });
    vi.mocked(updateRuntimeLogin).mockResolvedValue({ ...l, name: 'Billing' });
    vi.mocked(setRuntimeLoginApiKey).mockResolvedValue({ loginId: 'rlg_1', hasApiKey: true, apiKeyPreview: 'wxyz' });
    const onSaved = vi.fn();
    render(<LoginEditModal login={l} hostLabel="Admiral host" onClose={vi.fn()} onSaved={onSaved} />);
    expect(screen.getByText('Current key ends in abcd.')).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Name'), { target: { value: 'Billing' } });
    fireEvent.change(screen.getByLabelText(/New API key/), { target: { value: 'sk-new-wxyz' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith(expect.objectContaining({ name: 'Billing', apiKeyPreview: 'wxyz' })));
    expect(updateRuntimeLogin).toHaveBeenCalledWith('rlg_1', { name: 'Billing' });
    expect(setRuntimeLoginApiKey).toHaveBeenCalledWith('rlg_1', 'sk-new-wxyz');
  });

  it('validates the cap before sending', async () => {
    render(<LoginEditModal login={login()} hostLabel="Admiral host" onClose={vi.fn()} onSaved={vi.fn()} />);
    fireEvent.change(screen.getByLabelText('Maximum concurrent missions'), { target: { value: '99' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByText(/whole number from 1 to 64/)).toBeInTheDocument();
    expect(updateRuntimeLogin).not.toHaveBeenCalled();
  });
});

describe('BindCaptainsDialog', () => {
  it('enables only captains on the login\'s host and binds the chosen ones', async () => {
    vi.mocked(listCaptains).mockResolvedValue(page([
      captain('cpt_a', 'alpha'),
      captain('cpt_b', 'bravo', { usageCaptureHarborId: 'hbr_1' }),
      captain('cpt_c', 'charlie', { runtime: 'Codex' }),
    ]) as never);
    vi.mocked(updateCaptain).mockResolvedValue(captain('cpt_a', 'alpha', { loginId: 'rlg_1' }));
    const onBound = vi.fn();
    render(<BindCaptainsDialog login={login()} hostLabel="Admiral host" onClose={vi.fn()} onBound={onBound} />);
    const alpha = await screen.findByRole('checkbox', { name: /alpha/ });
    expect(screen.getByRole('checkbox', { name: /bravo/ })).toBeDisabled();
    expect(screen.queryByText('charlie')).toBeNull();
    expect(screen.getByText('Now: Host default login')).toBeInTheDocument();
    // The only captain that can take the login is chosen already, so Bind is one click away.
    expect(alpha).toBeChecked();
    fireEvent.click(screen.getByRole('button', { name: 'Bind 1 captain' }));
    await waitFor(() => expect(updateCaptain).toHaveBeenCalledWith('cpt_a', { loginId: 'rlg_1' }));
    expect(onBound).toHaveBeenCalledWith(1, 0);
  });

  it('names the Harbor a captain launches on, not its id (UX3-3)', async () => {
    vi.mocked(listCaptains).mockResolvedValue(page([captain('cpt_b', 'bravo', { launchHarborId: 'hbr_1', launchesOnAdmiral: false })]) as never);
    render(<BindCaptainsDialog login={login()} hostLabel="Admiral host" harbors={[{ id: 'hbr_1', name: 'studio-mac' }]} onClose={vi.fn()} onBound={vi.fn()} />);
    expect(await screen.findByText('Launches on another host (studio-mac); bind a login there instead.')).toBeInTheDocument();
    expect(screen.queryByText(/hbr_1/)).toBeNull();
  });
});

describe('SignInHelpDialog', () => {
  it('loads the commands for the login and offers Verify now', async () => {
    vi.mocked(getRuntimeLoginSignIn).mockResolvedValue({
      loginId: 'rlg_1', hostPlatform: 'Linux', configDirectory: '~/.armada/logins/rlg_1', canOpenTerminal: false, notes: [],
      commands: [{ shell: 'Posix', command: 'CLAUDE_CONFIG_DIR=~/.armada/logins/rlg_1 claude' }],
    });
    render(<SignInHelpDialog login={login({ status: 'SignedOut' })} onClose={vi.fn()} onVerified={vi.fn()} />);
    expect(await screen.findByText('CLAUDE_CONFIG_DIR=~/.armada/logins/rlg_1 claude')).toBeInTheDocument();
    expect(screen.getByText(/Confirm the account shown there/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Verify now' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Open terminal on this Harbor' })).toBeNull();
  });

  it('says when the host returned no command', async () => {
    vi.mocked(getRuntimeLoginSignIn).mockResolvedValue({ loginId: 'rlg_1', hostPlatform: 'Unknown', commands: [], notes: [], canOpenTerminal: false });
    render(<SignInHelpDialog login={login()} onClose={vi.fn()} onVerified={vi.fn()} />);
    expect(await screen.findByText(/returned no sign-in command/)).toBeInTheDocument();
  });
});
