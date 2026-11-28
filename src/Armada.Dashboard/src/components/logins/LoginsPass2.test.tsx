import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import DrainLoginDialog from './DrainLoginDialog';
import VerifyPoller from './VerifyPoller';
import { ApiError, drainRuntimeLogin, listRuntimeLoginCaptains, verifyRuntimeLogin } from '../../api/client';
import type { Captain, RuntimeLogin } from '../../types/models';

vi.mock('../../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/client')>()),
  drainRuntimeLogin: vi.fn(),
  listRuntimeLoginCaptains: vi.fn(),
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

function page<T>(objects: T[], totalRecords = objects.length) {
  return { success: true, pageNumber: 1, pageSize: 100, totalPages: 1, totalRecords, totalMs: 1, objects };
}

beforeEach(() => vi.clearAllMocks());

describe('DrainLoginDialog', () => {
  it('names exactly which captains stop taking new missions before it drains', async () => {
    vi.mocked(listRuntimeLoginCaptains).mockResolvedValue(page([{ id: 'cpt_a', name: 'claude-1' } as Captain, { id: 'cpt_b', name: 'claude-2' } as Captain]) as never);
    vi.mocked(drainRuntimeLogin).mockResolvedValue({ loginId: 'rlg_1', active: false, runningMissionIds: [], runningMissionCount: 0, idle: true, changed: true } as never);
    const onDrained = vi.fn();
    render(<DrainLoginDialog login={login()} onClose={vi.fn()} onDrained={onDrained} />);
    expect(await screen.findByText('These captains stop taking new missions (2):')).toBeInTheDocument();
    expect(screen.getByText('claude-1')).toBeInTheDocument();
    expect(screen.getByText('claude-2')).toBeInTheDocument();
    expect(drainRuntimeLogin).not.toHaveBeenCalled();
    // A destructive confirm uses the danger tone, like every other destructive confirm (UX2-20).
    expect(screen.getByRole('button', { name: 'Drain login' })).toHaveClass('btn-danger');
    expect(screen.getByRole('button', { name: 'Drain login' })).not.toHaveClass('btn-primary');
    fireEvent.click(screen.getByRole('button', { name: 'Drain login' }));
    await waitFor(() => expect(onDrained).toHaveBeenCalled());
    expect(drainRuntimeLogin).toHaveBeenCalledWith('rlg_1');
  });

  it('names the drain, not a save, when the Admiral answers without a reason (UX3-2)', async () => {
    vi.mocked(listRuntimeLoginCaptains).mockResolvedValue(page([]) as never);
    vi.mocked(drainRuntimeLogin).mockRejectedValue(new ApiError('', 500, null));
    render(<DrainLoginDialog login={login()} onClose={vi.fn()} onDrained={vi.fn()} />);
    await screen.findByText('No captains run as this login, so no captain is affected.');
    fireEvent.click(screen.getByRole('button', { name: 'Drain login' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Drain failed. The Admiral answered 500 without a reason. Check the Admiral log, then try again.');
  });

  it('says when no captain is affected', async () => {
    vi.mocked(listRuntimeLoginCaptains).mockResolvedValue(page([]) as never);
    render(<DrainLoginDialog login={login()} onClose={vi.fn()} onDrained={vi.fn()} />);
    expect(await screen.findByText('No captains run as this login, so no captain is affected.')).toBeInTheDocument();
  });
});

describe('VerifyPoller', () => {
  it('counts elapsed seconds while it waits between checks, and labels the first start', async () => {
    vi.useFakeTimers();
    try {
      vi.mocked(verifyRuntimeLogin).mockResolvedValue(login({ status: 'SignedOut' }));
      render(<VerifyPoller loginId="rlg_1" autoStart={false} startLabel="I have signed in: verify" intervalMs={5000} timeoutMs={60000} />);
      fireEvent.click(screen.getByRole('button', { name: 'I have signed in: verify' }));
      await act(async () => { await Promise.resolve(); });
      await act(async () => { vi.advanceTimersByTime(3000); });
      expect(screen.getByText(/attempt 1, 3 s/)).toBeInTheDocument();
    } finally {
      vi.useRealTimers();
    }
  });
});
