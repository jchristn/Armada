import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import RuntimeLoginDetail from './RuntimeLoginDetail';
import {
  ApiError, getRuntimeLogin, getRuntimeLoginSignIn, getRuntimeLoginUsage, listHarbors, listRuntimeLoginCaptains, verifyRuntimeLogin,
} from '../api/client';
import type { Captain, RuntimeLogin, WebSocketMessage } from '../types/models';

vi.mock('../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../api/client')>()),
  getRuntimeLogin: vi.fn(),
  getRuntimeLoginSignIn: vi.fn(),
  getRuntimeLoginUsage: vi.fn(),
  listHarbors: vi.fn(),
  listRuntimeLoginCaptains: vi.fn(),
  verifyRuntimeLogin: vi.fn(),
}));

vi.mock('../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../i18n/runtime');
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  const value = { t, locale: 'en', formatDateTime: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => (v ? `ago(${v})` : '') };
  return { useLocale: () => value };
});

const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
const auth = { isAdmin: false, isTenantAdmin: true };
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../context/WebSocketContext', () => ({
  useWebSocket: () => ({ connected: true, reconnectCount: 0, send: vi.fn(), subscribe: (_h: (m: WebSocketMessage) => void) => () => undefined }),
}));

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_1', name: 'personal@example.com', runtime: 'ClaudeCode', harborId: 'hbr_1', hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    configDirectory: '~/.armada/logins/rlg_1', accountEmail: 'personal@example.com', accountPlan: 'Max', status: 'SignedIn', active: true,
    createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '', lastVerifiedUtc: '2026-11-28T00:00:00Z', ...over,
  };
}

const alpha = { id: 'cpt_a', name: 'alpha', runtime: 'ClaudeCode', state: 'Idle', model: null, activeMissionCount: 0, maxConcurrency: 1 } as unknown as Captain;

function renderAt() {
  render(
    <MemoryRouter initialEntries={['/captains/logins/rlg_1']}>
      <Routes><Route path="/captains/logins/:id" element={<RuntimeLoginDetail />} /><Route path="/captains/:id" element={<p>Captain page</p>} /></Routes>
    </MemoryRouter>,
  );
}

beforeEach(() => {
  vi.clearAllMocks();
  auth.isTenantAdmin = true;
  vi.mocked(listHarbors).mockResolvedValue([{ id: 'hbr_1', name: 'studio-mac' } as never]);
  vi.mocked(getRuntimeLoginUsage).mockResolvedValue({ loginId: 'rlg_1', captainIds: ['cpt_a'], evaluatedUtc: '', snapshots: [] });
  vi.mocked(listRuntimeLoginCaptains).mockResolvedValue({ success: true, pageNumber: 1, pageSize: 25, totalPages: 1, totalRecords: 1, totalMs: 1, objects: [alpha] });
  vi.mocked(getRuntimeLoginSignIn).mockResolvedValue({ loginId: 'rlg_1', hostPlatform: 'MacOs', commands: [{ shell: 'Posix', command: 'CLAUDE_CONFIG_DIR=~/.armada/logins/rlg_1 claude' }], notes: [], canOpenTerminal: false });
});

describe('Login detail page', () => {
  it('shows the account, host, directory, bound captains and no usage yet', async () => {
    vi.mocked(getRuntimeLogin).mockResolvedValue(login());
    renderAt();
    expect(await screen.findByRole('heading', { name: 'personal@example.com' })).toBeInTheDocument();
    expect(await screen.findByText('Claude Code login on studio-mac')).toBeInTheDocument();
    expect(screen.getByText('~/.armada/logins/rlg_1')).toBeInTheDocument();
    expect(screen.getByText('Max')).toBeInTheDocument();
    expect(await screen.findByRole('link', { name: 'alpha' })).toHaveAttribute('href', '/captains/cpt_a');
    expect(await screen.findByText('No usage yet')).toBeInTheDocument();
    expect(screen.queryByText(/Never verified/)).toBeNull();
  });

  it('shows the sign-in command on a signed out login', async () => {
    vi.mocked(getRuntimeLogin).mockResolvedValue(login({ status: 'SignedOut', statusDetail: 'Not logged in' }));
    renderAt();
    expect(await screen.findByText('Signed out: sign in again on its host')).toBeInTheDocument();
    expect(screen.getAllByText('Not logged in').length).toBeGreaterThan(0);
    expect(await screen.findByText('CLAUDE_CONFIG_DIR=~/.armada/logins/rlg_1 claude')).toBeInTheDocument();
  });

  it('shows the sign-in command while a sign-in expires soon and says renewal cannot extend it', async () => {
    vi.mocked(getRuntimeLogin).mockResolvedValue(login({ loginExpiresUtc: new Date(Date.now() + 2 * 86400000).toISOString() }));
    renderAt();
    expect(await screen.findByText('Sign-in expires soon')).toBeInTheDocument();
    expect(screen.getByText('Renewing the access token does not extend it. Sign in again before then to keep its captains running.')).toBeInTheDocument();
    expect(await screen.findByText('CLAUDE_CONFIG_DIR=~/.armada/logins/rlg_1 claude')).toBeInTheDocument();
  });

  it('marks a never verified login and an expired one', async () => {
    vi.mocked(getRuntimeLogin).mockResolvedValue(login({ status: 'Unverified', accountEmail: null, lastVerifiedUtc: null }));
    renderAt();
    expect(await screen.findByText('Never verified: Armada has not confirmed this login yet.')).toBeInTheDocument();
    expect(screen.getAllByText('Never').length).toBeGreaterThan(0);
  });

  it('verifies from the header', async () => {
    vi.mocked(getRuntimeLogin).mockResolvedValue(login());
    vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ status: 'SignedOut' }));
    renderAt();
    fireEvent.click(await screen.findByRole('button', { name: 'Verify' }));
    await waitFor(() => expect(verifyRuntimeLogin).toHaveBeenCalledWith('rlg_1'));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('warning', 'personal@example.com: Signed out'));
  });

  it('hides write actions and the sign-in command from a viewer', async () => {
    auth.isTenantAdmin = false;
    vi.mocked(getRuntimeLogin).mockResolvedValue(login({ status: 'Expired' }));
    renderAt();
    expect(await screen.findByText('Expired: sign in again on its host')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Verify' })).toBeNull();
    expect(screen.queryByRole('button', { name: 'Edit' })).toBeNull();
    expect(screen.queryByRole('button', { name: 'Bind captains' })).toBeNull();
    expect(screen.getByText('Ask a tenant administrator to sign it in again.')).toBeInTheDocument();
    expect(getRuntimeLoginSignIn).not.toHaveBeenCalled();
  });

  it('shows not found and load errors with retry', async () => {
    vi.mocked(getRuntimeLogin).mockRejectedValueOnce(new ApiError('nope', 404, null));
    renderAt();
    expect(await screen.findByText('Login not found')).toBeInTheDocument();
  });

  it('retries after a load error', async () => {
    vi.mocked(getRuntimeLogin).mockRejectedValueOnce(new ApiError('boom', 500, null)).mockResolvedValue(login());
    renderAt();
    fireEvent.click(await screen.findByRole('button', { name: 'Retry' }));
    expect(await screen.findByRole('heading', { name: 'personal@example.com' })).toBeInTheDocument();
  });
});
