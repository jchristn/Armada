import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import AddLoginWizard from './AddLoginWizard';
import VerifyPoller from './VerifyPoller';
import {
  adoptRuntimeLogin, createRuntimeLogin, discoverRuntimeLogins, getDoctor, getInstalledRuntimes, getRuntimeLoginSignIn, importRuntimeLogin, listHarbors,
  openRuntimeLoginTerminal, verifyRuntimeLogin,
} from 'armada-ai-client';
import type { RuntimeLogin } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('armada-ai-client')>()),
  adoptRuntimeLogin: vi.fn(),
  createRuntimeLogin: vi.fn(),
  discoverRuntimeLogins: vi.fn(),
  getDoctor: vi.fn(),
  getInstalledRuntimes: vi.fn(),
  openRuntimeLoginTerminal: vi.fn(),
  getRuntimeLoginSignIn: vi.fn(),
  importRuntimeLogin: vi.fn(),
  listHarbors: vi.fn(),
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
    id: 'rlg_new', name: 'personal@example.com', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: null, status: 'Unverified', active: true, createdUtc: '', lastUpdateUtc: '', ...over,
  };
}

const harbor = {
  id: 'hbr_1', name: 'win-box', connectionStatus: 'Connected', osPlatform: 'Windows',
  capabilities: [{ name: 'Codex', available: true, detail: 'C:/codex.exe' }, { name: 'ClaudeCode', available: false, detail: 'not found' }],
};

beforeEach(() => {
  vi.clearAllMocks();
  vi.mocked(listHarbors).mockResolvedValue([harbor as never, { id: 'hbr_off', name: 'offline-box', connectionStatus: 'Disconnected', capabilities: [] } as never]);
  vi.mocked(getDoctor).mockResolvedValue([{ name: 'Claude Code', status: 'Pass', message: 'found' }, { name: 'Codex', status: 'Warn', message: 'codex not found on PATH' }]);
  vi.mocked(discoverRuntimeLogins).mockResolvedValue({ discoveredUtc: '', candidates: [] });
  // An older server without GET /api/v1/runtimes/installed: the wizard falls back to the doctor checks.
  vi.mocked(getInstalledRuntimes).mockRejectedValue(new Error('404'));
});

function renderWizard(onCreated = vi.fn(), onClose = vi.fn()) {
  render(<MemoryRouter><AddLoginWizard open onClose={onClose} onCreated={onCreated} /></MemoryRouter>);
  return { onCreated, onClose };
}

async function toHarness() {
  await screen.findByText('offline-box');
  fireEvent.click(screen.getByRole('button', { name: 'Next: choose the harness' }));
  await screen.findByText(/Which harness is the account for on/);
}

describe('Add login wizard', () => {
  it('lists the Admiral host and Harbors, with an offline Harbor disabled', async () => {
    renderWizard();
    expect(await screen.findByText('offline-box')).toBeInTheDocument();
    expect(screen.getByRole('radio', { name: /offline-box/ })).toBeDisabled();
    expect(screen.getByRole('radio', { name: /Admiral host/ })).toBeChecked();
    expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument();
  });

  it('reads the Admiral host harnesses from the installed runtimes route, so none is left unchecked', async () => {
    vi.mocked(getInstalledRuntimes).mockResolvedValue({ checkedUtc: '', runtimes: [
      { name: 'ClaudeCode', available: true, detail: '/usr/local/bin/claude' }, { name: 'Codex', available: false, detail: 'codex not found' },
      { name: 'Gemini', available: true, detail: null }, { name: 'Cursor', available: true, detail: null }, { name: 'Mux', available: true, detail: null },
      { name: 'OpenCode', available: true, detail: null }, { name: 'Pi', available: false, detail: 'pi not found' }, { name: 'Antigravity', available: true, detail: '/usr/local/bin/agy' },
    ] });
    renderWizard();
    await toHarness();
    await waitFor(() => expect(screen.getByRole('radio', { name: /Antigravity/ })).toBeEnabled());
    expect(screen.getByRole('radio', { name: /OpenCode/ })).toBeEnabled();
    expect(screen.getByRole('radio', { name: /^pi/i })).toBeDisabled();
    expect(screen.queryByText('Not checked')).toBeNull();
    expect(getDoctor).not.toHaveBeenCalled();
  });

  it('enables only harnesses installed on the Admiral host', async () => {
    renderWizard();
    await toHarness();
    await waitFor(() => expect(screen.getByRole('radio', { name: /Claude Code/ })).toBeEnabled());
    expect(screen.getByRole('radio', { name: /Codex/ })).toBeDisabled();
    expect(screen.getByRole('radio', { name: /^pi/ })).toBeEnabled();
    expect(screen.getByRole('button', { name: 'Next: name the login' })).toBeDisabled();
    fireEvent.click(screen.getByRole('button', { name: 'Back' }));
    expect(await screen.findByText('Where does this account sign in?')).toBeInTheDocument();
  });

  it('uses a Harbor\'s capabilities, signs in with per-shell commands (PowerShell first on Windows) and verifies', async () => {
    vi.mocked(createRuntimeLogin).mockResolvedValue(login({ runtime: 'Codex', harborId: 'hbr_1' }));
    vi.mocked(getRuntimeLoginSignIn).mockResolvedValue({
      loginId: 'rlg_new', hostPlatform: 'Windows', configDirectory: '%USERPROFILE%\\.armada\\logins\\rlg_new', canOpenTerminal: true, notes: ['Sign in as personal@example.com.'],
      commands: [{ shell: 'Posix', command: 'CODEX_HOME=x codex login' }, { shell: 'PowerShell', command: '$env:CODEX_HOME="x"; codex login' }],
    });
    vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ runtime: 'Codex', status: 'SignedIn', accountEmail: 'personal@example.com' }));
    const { onCreated } = renderWizard();
    await screen.findByText('win-box');
    fireEvent.click(screen.getByRole('radio', { name: /win-box/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Next: choose the harness' }));
    await screen.findByText(/on win-box/);
    expect(screen.getByRole('radio', { name: /Claude Code/ })).toBeDisabled();
    fireEvent.click(screen.getByRole('radio', { name: /Codex/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Next: name the login' }));
    fireEvent.change(screen.getByLabelText('Name'), { target: { value: 'personal@example.com' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create login' }));
    await waitFor(() => expect(createRuntimeLogin).toHaveBeenCalledWith({ name: 'personal@example.com', runtime: 'Codex', mode: 'ConfigDirectory', harborId: 'hbr_1' }));
    expect(onCreated).toHaveBeenCalled();
    const tabs = await screen.findAllByRole('tab');
    expect(tabs.map((tab) => tab.textContent)).toEqual(['PowerShell', 'bash / zsh']);
    expect(screen.getByText('$env:CODEX_HOME="x"; codex login')).toBeInTheDocument();
    fireEvent.click(tabs[1]);
    expect(screen.getByText('CODEX_HOME=x codex login')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Copy command' })).toBeInTheDocument();
    expect(screen.getByText('Sign in as personal@example.com.')).toBeInTheDocument();
    expect(screen.getByText(/--device-auth/)).toBeInTheDocument();
    vi.mocked(openRuntimeLoginTerminal).mockResolvedValue({ loginId: 'rlg_new', hostPlatform: 'Windows', opened: true });
    fireEvent.click(screen.getByRole('button', { name: 'Open sign-in terminal' }));
    expect(await screen.findByText('A terminal opened on the host. Finish the sign-in there, then verify.')).toBeInTheDocument();
    expect(openRuntimeLoginTerminal).toHaveBeenCalledWith('rlg_new');
    fireEvent.click(screen.getByRole('button', { name: 'I have signed in: verify' }));
    expect(await screen.findByText('Signed in.')).toBeInTheDocument();
    expect(verifyRuntimeLogin).toHaveBeenCalledWith('rlg_new');
  });

  it('sends an API key once with a reveal toggle and shows only the preview', async () => {
    vi.mocked(createRuntimeLogin).mockResolvedValue(login({ mode: 'ApiKey', hasApiKey: true, apiKeyPreview: 'abcd' }));
    vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ mode: 'ApiKey', status: 'SignedIn', hasApiKey: true, apiKeyPreview: 'abcd' }));
    renderWizard();
    await toHarness();
    await waitFor(() => expect(screen.getByRole('radio', { name: /Claude Code/ })).toBeEnabled());
    fireEvent.click(screen.getByRole('radio', { name: /Claude Code/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Next: name the login' }));
    fireEvent.change(screen.getByLabelText('Name'), { target: { value: 'Billing key' } });
    fireEvent.click(screen.getByRole('radio', { name: /^API key/ }));
    const key = screen.getByLabelText('API key') as HTMLInputElement;
    expect(key.type).toBe('password');
    fireEvent.click(screen.getByRole('button', { name: 'Show' }));
    expect(key.type).toBe('text');
    fireEvent.change(key, { target: { value: 'sk-test-0000abcd' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create login' }));
    await waitFor(() => expect(createRuntimeLogin).toHaveBeenCalledWith({ name: 'Billing key', runtime: 'ClaudeCode', mode: 'ApiKey', apiKey: 'sk-test-0000abcd' }));
    expect(await screen.findByText('Key stored on the host. It ends in abcd.')).toBeInTheDocument();
    expect(screen.queryByDisplayValue('sk-test-0000abcd')).toBeNull();
  });

  it('imports the current login after creating the directory', async () => {
    vi.mocked(createRuntimeLogin).mockResolvedValue(login());
    vi.mocked(importRuntimeLogin).mockResolvedValue(login({ status: 'SignedIn', accountEmail: 'personal@example.com' }));
    renderWizard();
    await toHarness();
    await waitFor(() => expect(screen.getByRole('radio', { name: /Claude Code/ })).toBeEnabled());
    fireEvent.click(screen.getByRole('radio', { name: /Claude Code/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Next: name the login' }));
    fireEvent.change(screen.getByLabelText('Name'), { target: { value: 'Personal' } });
    fireEvent.click(screen.getByRole('radio', { name: /Import current login/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Create and import' }));
    await waitFor(() => expect(importRuntimeLogin).toHaveBeenCalledWith('rlg_new', { source: 'CurrentLogin' }));
    expect(await screen.findByText(/Ready. Bind captains/)).toBeInTheDocument();
  });

  it('adopts the host default', async () => {
    vi.mocked(adoptRuntimeLogin).mockResolvedValue(login({ mode: 'HostDefault', status: 'SignedIn' }));
    renderWizard();
    await toHarness();
    await waitFor(() => expect(screen.getByRole('radio', { name: /Claude Code/ })).toBeEnabled());
    fireEvent.click(screen.getByRole('radio', { name: /Claude Code/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Next: name the login' }));
    fireEvent.change(screen.getByLabelText('Name'), { target: { value: 'Default' } });
    fireEvent.click(screen.getByRole('radio', { name: /Adopt host default/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Adopt login' }));
    await waitFor(() => expect(adoptRuntimeLogin).toHaveBeenCalledWith({ name: 'Default', runtime: 'ClaudeCode', harborId: undefined, mode: 'HostDefault', configDirectory: undefined }));
    expect(await screen.findByRole('button', { name: 'Done' })).toBeInTheDocument();
  });

  it('sends an existing directory and validates it first', async () => {
    vi.mocked(createRuntimeLogin).mockResolvedValue(login());
    vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ status: 'SignedIn' }));
    renderWizard();
    await toHarness();
    await waitFor(() => expect(screen.getByRole('radio', { name: /Claude Code/ })).toBeEnabled());
    fireEvent.click(screen.getByRole('radio', { name: /Claude Code/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Next: name the login' }));
    fireEvent.change(screen.getByLabelText('Name'), { target: { value: 'Work' } });
    fireEvent.click(screen.getByRole('radio', { name: /Existing directory/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Create login' }));
    expect(await screen.findByText('Enter the directory on the host.')).toBeInTheDocument();
    expect(createRuntimeLogin).not.toHaveBeenCalled();
    fireEvent.change(screen.getByLabelText('Directory on the host'), { target: { value: '~/.armada/logins/work' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create login' }));
    await waitFor(() => expect(createRuntimeLogin).toHaveBeenCalledWith({ name: 'Work', runtime: 'ClaudeCode', mode: 'ConfigDirectory', configDirectory: '~/.armada/logins/work' }));
    expect(await screen.findByText('Signed in.')).toBeInTheDocument();
  });

  it('does not search the host for sign-ins until asked (UT-11)', async () => {
    vi.mocked(discoverRuntimeLogins).mockResolvedValue({
      discoveredUtc: '', candidates: [{ runtime: 'Gemini', mode: 'HostDefault', status: 'SignedIn', accountEmail: 'host-user@example.org', probedUtc: '2026-11-28T00:00:00Z' }],
    });
    vi.mocked(getInstalledRuntimes).mockRejectedValue(new Error('older server'));
    renderWizard();
    await toHarness();
    expect(await screen.findByRole('button', { name: 'Find existing sign-ins' })).toBeInTheDocument();
    await waitFor(() => expect(getDoctor).toHaveBeenCalled());
    expect(discoverRuntimeLogins).not.toHaveBeenCalled();
    expect(screen.queryByText('host-user@example.org')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Find existing sign-ins' }));
    await waitFor(() => expect(discoverRuntimeLogins).toHaveBeenCalledTimes(1));
  });

  it('searches at once when opened from Discover existing logins', async () => {
    render(<MemoryRouter><AddLoginWizard open onClose={vi.fn()} onCreated={vi.fn()} initialStep="harness" /></MemoryRouter>);
    await waitFor(() => expect(discoverRuntimeLogins).toHaveBeenCalledTimes(1));
  });

  it('adopts a discovered login in one click', async () => {
    vi.mocked(discoverRuntimeLogins).mockResolvedValue({
      discoveredUtc: '', candidates: [{ runtime: 'ClaudeCode', mode: 'HostDefault', status: 'SignedIn', accountEmail: 'foundation@example.org', accountPlan: 'Max', probedUtc: '2026-11-28T00:00:00Z' }],
    });
    vi.mocked(adoptRuntimeLogin).mockResolvedValue(login({ name: 'foundation@example.org', mode: 'HostDefault', status: 'SignedIn', accountEmail: 'foundation@example.org' }));
    const { onCreated } = renderWizard();
    await toHarness();
    fireEvent.click(screen.getByRole('button', { name: 'Find existing sign-ins' }));
    expect(await screen.findByDisplayValue('foundation@example.org')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Adopt' }));
    await waitFor(() => expect(adoptRuntimeLogin).toHaveBeenCalledWith({ name: 'foundation@example.org', runtime: 'ClaudeCode', harborId: undefined, mode: 'HostDefault', configDirectory: undefined }));
    expect(onCreated).toHaveBeenCalled();
    expect(await screen.findByRole('button', { name: 'Done' })).toBeInTheDocument();
  });

  it('shows a create error at the step and keeps the form', async () => {
    const { ApiError } = await import('armada-ai-client');
    vi.mocked(createRuntimeLogin).mockRejectedValue(new ApiError('dup', 409, { code: 'DuplicateEntity' }));
    renderWizard();
    await toHarness();
    await waitFor(() => expect(screen.getByRole('radio', { name: /Claude Code/ })).toBeEnabled());
    fireEvent.click(screen.getByRole('radio', { name: /Claude Code/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Next: name the login' }));
    fireEvent.change(screen.getByLabelText('Name'), { target: { value: 'Work' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create login' }));
    expect(await screen.findByText('Another login on this host and harness already has that name.')).toBeInTheDocument();
    expect(screen.getByLabelText('Name')).toHaveValue('Work');
  });
});

describe('VerifyPoller', () => {
  afterEach(() => vi.useRealTimers());

  it('polls until signed in and warns when the account differs from the name', async () => {
    vi.useFakeTimers();
    vi.mocked(verifyRuntimeLogin)
      .mockResolvedValueOnce(login({ status: 'SignedOut' }))
      .mockResolvedValueOnce(login({ status: 'SignedIn', accountEmail: 'work@example.net' }));
    const onVerified = vi.fn();
    render(<VerifyPoller loginId="rlg_new" intervalMs={1000} timeoutMs={10000} onVerified={onVerified} />);
    await act(async () => { await Promise.resolve(); });
    expect(screen.getByText(/attempt 1/)).toBeInTheDocument();
    await act(async () => { await vi.advanceTimersByTimeAsync(1000); });
    expect(onVerified).toHaveBeenCalledWith(expect.objectContaining({ status: 'SignedIn' }));
    expect(screen.getByText('Signed in.')).toBeInTheDocument();
    expect(screen.getByText(/does not match the login name/)).toBeInTheDocument();
  });

  it('times out with a clear next action and can try again', async () => {
    vi.useFakeTimers();
    vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ status: 'SignedOut', statusDetail: 'not logged in' }));
    const onFinishLater = vi.fn();
    render(<VerifyPoller loginId="rlg_new" intervalMs={1000} timeoutMs={3000} onFinishLater={onFinishLater} />);
    await act(async () => { await vi.advanceTimersByTimeAsync(5000); });
    expect(screen.getByText(/still not signed in/)).toBeInTheDocument();
    expect(screen.getByText('not logged in')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Finish later' }));
    expect(onFinishLater).toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }));
    await act(async () => { await Promise.resolve(); });
    expect(screen.getByText(/attempt 1/)).toBeInTheDocument();
  });

  it('stops on request and stops early when the host cannot run login operations', async () => {
    const { ApiError } = await import('armada-ai-client');
    vi.mocked(verifyRuntimeLogin).mockRejectedValue(new ApiError('x', 503, { code: 'RuntimeLoginUnavailable' }));
    render(<VerifyPoller loginId="rlg_new" intervalMs={1000} timeoutMs={3000} />);
    expect(await screen.findByText(/cannot be reached/)).toBeInTheDocument();
    expect(verifyRuntimeLogin).toHaveBeenCalledTimes(1);
  });

  it('waits for Verify now when not auto-started, and Stop halts polling', async () => {
    vi.useFakeTimers();
    vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ status: 'SignedOut' }));
    render(<VerifyPoller loginId="rlg_new" autoStart={false} intervalMs={1000} timeoutMs={10000} />);
    expect(verifyRuntimeLogin).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Verify now' }));
    await act(async () => { await Promise.resolve(); });
    fireEvent.click(screen.getByRole('button', { name: 'Stop' }));
    await act(async () => { await vi.advanceTimersByTimeAsync(5000); });
    expect(verifyRuntimeLogin).toHaveBeenCalledTimes(1);
    expect(screen.getByText(/Stopped/)).toBeInTheDocument();
  });
});
