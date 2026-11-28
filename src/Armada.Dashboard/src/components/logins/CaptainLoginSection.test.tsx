import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import CaptainLoginSection from './CaptainLoginSection';
import { ApiError, getRuntimeLoginUsage, updateCaptain } from '../../api/client';
import type { Captain } from '../../types/models';

function page<T>(objects: T[]) {
  return { success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: objects.length, totalMs: 0, objects };
}

vi.mock('../../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/client')>()),
  getRuntimeLoginUsage: vi.fn(),
  updateCaptain: vi.fn(),
  listRuntimeLogins: vi.fn(async () => page([
    { id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, mode: 'ConfigDirectory', accountEmail: 'personal@example.com', status: 'SignedIn', active: true },
    { id: 'rlg_2', name: 'Work', runtime: 'ClaudeCode', harborId: null, mode: 'ConfigDirectory', accountEmail: 'work@example.net', status: 'SignedIn', active: true },
  ])),
  listHarbors: vi.fn(async () => []),
}));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
const pushToast = vi.fn();
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  return {
    useLocale: () => ({
      t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
      formatDateTime: (v: string | null | undefined) => v ?? '',
      formatRelativeTime: (v: string | null | undefined) => (v ? `ago(${v})` : ''),
    }),
  };
});

const summary = { id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostName: 'Admiral', mode: 'ConfigDirectory' as const, accountEmail: 'personal@example.com', status: 'SignedIn' as const, active: true };
const base = { id: 'cpt_1', name: 'claude-1', runtime: 'ClaudeCode', model: null, state: 'Idle', loginId: 'rlg_1', login: summary } as unknown as Captain;

function renderSection(captain: Captain = base, canManage = true) {
  const onSaved = vi.fn();
  render(<MemoryRouter><CaptainLoginSection captain={captain} canManage={canManage} onCaptainSaved={onSaved} /></MemoryRouter>);
  return onSaved;
}

beforeEach(() => {
  vi.mocked(getRuntimeLoginUsage).mockReset();
  vi.mocked(updateCaptain).mockReset();
  vi.mocked(getRuntimeLoginUsage).mockResolvedValue({
    loginId: 'rlg_1', captainIds: ['cpt_1'], evaluatedUtc: '2026-11-28T10:00:00Z',
    snapshots: [{
      id: 'uss_1', tenantId: null, hostId: null, harborId: null, runtime: 'ClaudeCode', provider: null, accountKey: null, captainIds: ['cpt_1'],
      capturedUtc: '2026-11-28T10:00:00Z', status: 'Ok', errorCode: null, stale: false, observedUtc: null, requestedIntervalSeconds: 300, effectiveIntervalSeconds: 300, capabilityReason: null,
      windows: [{ name: 'five_hour', usedPercent: 38, used: null, limit: null, unit: null, windowMinutes: 300, resetsUtc: null, model: null, scope: null, coverageNote: null }],
    }],
  });
});

describe('CaptainLoginSection', () => {
  it('shows the account, status, host and usage of the bound login', async () => {
    renderSection();
    expect(screen.getByRole('link', { name: 'personal@example.com' })).toBeInTheDocument();
    expect(screen.getByText('Signed in')).toBeInTheDocument();
    expect(screen.getByText('Admiral host')).toBeInTheDocument();
    expect(await screen.findByText('62% left')).toBeInTheDocument();
    expect(getRuntimeLoginUsage).toHaveBeenCalledWith('rlg_1');
  });

  it('warns with a fix link when the login is signed out', () => {
    renderSection({ ...base, login: { ...summary, status: 'SignedOut' } } as Captain);
    expect(screen.getByText(/waits until its login is signed in/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Fix the login' })).toHaveAttribute('href', '/captains/logins/rlg_1');
  });

  it('shows the missing state when the captain names a login Armada cannot read', () => {
    renderSection({ ...base, login: null } as Captain);
    expect(screen.getByText(/Login missing or mismatched/)).toBeInTheDocument();
    expect(getRuntimeLoginUsage).not.toHaveBeenCalled();
  });

  it('explains the host default and renders nothing for API Endpoint captains', () => {
    const { unmount } = render(<MemoryRouter><CaptainLoginSection captain={{ ...base, loginId: null, login: null } as Captain} canManage onCaptainSaved={vi.fn()} /></MemoryRouter>);
    expect(screen.getByText(/Host default login: the captain runs as/)).toBeInTheDocument();
    unmount();
    render(<MemoryRouter><CaptainLoginSection captain={{ ...base, runtime: 'ApiEndpoint', loginId: null, login: null } as Captain} canManage onCaptainSaved={vi.fn()} /></MemoryRouter>);
    expect(screen.queryByRole('heading', { name: 'Login' })).toBeNull();
  });

  it('hides Change login from users who cannot manage captains', () => {
    renderSection(base, false);
    expect(screen.queryByRole('button', { name: 'Change login' })).toBeNull();
  });

  it('changes the login, and shows a mismatch at the field', async () => {
    vi.mocked(updateCaptain).mockRejectedValueOnce(new ApiError('bad', 400, { code: 'RuntimeLoginMismatch', reason: 'Different host.' }));
    vi.mocked(updateCaptain).mockResolvedValueOnce({ ...base, loginId: 'rlg_2' } as Captain);
    const onSaved = renderSection();
    fireEvent.click(screen.getByRole('button', { name: 'Change login' }));
    const select = await screen.findByRole('combobox', { name: 'Login' });
    await screen.findByRole('option', { name: /work@example.net/ });
    fireEvent.change(select, { target: { value: 'rlg_2' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Different host.');
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(onSaved).toHaveBeenCalled());
    expect(vi.mocked(updateCaptain).mock.calls[1][1]).toMatchObject({ loginId: 'rlg_2', name: 'claude-1' });
  });
});
