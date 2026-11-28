import { renderHook, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getHealth, listRuntimeLogins } from '../api/client';
import type { RuntimeLogin } from '../types/models';
import { countLoginAttention, useRuntimeLoginAttention } from './useRuntimeLoginAttention';
import { loginAttentionFromHealth, runtimeLoginAlerts } from './dashboardStatus';

vi.mock('../api/client', () => ({ getHealth: vi.fn(), listRuntimeLogins: vi.fn() }));

const t = (s: string, p?: Record<string, string | number | null | undefined>) => s.replace(/\{\{(\w+)\}\}/g, (_, k) => String(p?.[k] ?? ''));
const login = (over: Partial<RuntimeLogin>): RuntimeLogin => ({
  id: 'rlg_1', name: 'n', runtime: 'ClaudeCode', hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false, status: 'SignedIn', active: true,
  createdUtc: '', lastUpdateUtc: '', ...over,
});

describe('Home runtime login attention', () => {
  beforeEach(() => { vi.mocked(getHealth).mockReset(); vi.mocked(listRuntimeLogins).mockReset(); });

  it('reads the health block and ignores a server without it', () => {
    expect(loginAttentionFromHealth({ runtimeLogins: { signedOut: 2, expired: 1, expiring: 3, unreachable: 0, total: 9 } })).toEqual({ signedOut: 2, expired: 1, expiring: 3, unreachable: 0 });
    expect(loginAttentionFromHealth({ status: 'healthy' })).toBeNull();
    expect(loginAttentionFromHealth(null)).toBeNull();
  });

  it('builds error and warning alerts that link to the Logins tab', () => {
    const alerts = runtimeLoginAlerts({ signedOut: 2, expired: 1, expiring: 1, unreachable: 1 }, t);
    expect(alerts.map((a) => a.level)).toEqual(['error', 'warning', 'warning']);
    expect(alerts[0].message).toBe('Runtime logins signed out or expired: 3.');
    expect(alerts.every((a) => a.link === '/captains?tab=logins')).toBe(true);
    expect(runtimeLoginAlerts({ signedOut: 0, expired: 0, expiring: 0, unreachable: 0 }, t)).toEqual([]);
    expect(runtimeLoginAlerts(null, t)).toEqual([]);
  });

  it('counts the fallback from a login page', () => {
    const now = Date.parse('2026-11-28T00:00:00Z');
    expect(countLoginAttention([
      login({ status: 'SignedOut' }), login({ status: 'Expired' }), login({ status: 'Unreachable' }),
      login({ loginExpiresUtc: '2026-11-30T00:00:00Z' }), login({}),
    ], now)).toEqual({ signedOut: 1, expired: 1, expiring: 1, unreachable: 1 });
  });

  it('uses the health block when present', async () => {
    vi.mocked(getHealth).mockResolvedValue({ runtimeLogins: { signedOut: 1, expired: 0, expiring: 0, unreachable: 0 } });
    const { result } = renderHook(() => useRuntimeLoginAttention());
    await waitFor(() => expect(result.current).toEqual({ signedOut: 1, expired: 0, expiring: 0, unreachable: 0 }));
    expect(listRuntimeLogins).not.toHaveBeenCalled();
  });

  it('falls back to the login list when health does not report logins, and stays null when both fail', async () => {
    vi.mocked(getHealth).mockResolvedValue({ status: 'healthy' });
    vi.mocked(listRuntimeLogins).mockResolvedValue({ success: true, pageNumber: 1, pageSize: 100, totalPages: 1, totalRecords: 1, totalMs: 1, objects: [login({ status: 'SignedOut' })] });
    const { result, unmount } = renderHook(() => useRuntimeLoginAttention());
    await waitFor(() => expect(result.current?.signedOut).toBe(1));
    unmount();
    vi.mocked(getHealth).mockRejectedValue(new Error('down'));
    vi.mocked(listRuntimeLogins).mockRejectedValue(new Error('404'));
    const second = renderHook(() => useRuntimeLoginAttention());
    await waitFor(() => expect(listRuntimeLogins).toHaveBeenCalledTimes(2));
    expect(second.result.current).toBeNull();
  });
});
