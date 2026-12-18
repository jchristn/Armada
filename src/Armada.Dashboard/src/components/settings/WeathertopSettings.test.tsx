import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import WeathertopSettings, { validateWeathertopDraft } from './WeathertopSettings';
import { getUsagePricingStatus, refreshUsagePricing, updateSettings } from 'armada-ai-client';
import type { UsagePricingStatus } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', () => ({
  updateSettings: vi.fn(),
  getUsagePricingStatus: vi.fn(),
  refreshUsagePricing: vi.fn(),
}));
vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  const value = {
    t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
    locale: 'en',
    formatDateTime: (v: string | null | undefined) => v ?? '',
    formatRelativeTime: (v: string | null | undefined) => v ?? '',
  };
  return { useLocale: () => value };
});

function status(overrides: Partial<UsagePricingStatus> = {}): UsagePricingStatus {
  return {
    enabled: false, baseUrl: 'https://weathertop.info', state: 'Disabled', refreshIntervalMinutes: 60, lastAttemptUtc: null, lastSuccessUtc: null,
    lastError: null, asOf: null, providerCount: 0, modelCount: 0, historyModelCount: 0, ...overrides,
  };
}

const OFF = { enabled: false, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: 60, requestTimeoutSeconds: 15 };

describe('WeathertopSettings', () => {
  beforeEach(() => {
    vi.mocked(updateSettings).mockReset();
    vi.mocked(getUsagePricingStatus).mockReset().mockResolvedValue(status());
    vi.mocked(refreshUsagePricing).mockReset();
  });

  it('shows the defaults and the disabled status, and saves the whole group', async () => {
    const saved = { weathertop: { ...OFF, enabled: true, baseUrl: 'http://weathertop:8000', refreshIntervalMinutes: 30 } };
    vi.mocked(updateSettings).mockResolvedValue(saved);
    const onSaved = vi.fn();
    const notify = vi.fn();
    render(<WeathertopSettings weathertop={undefined} locked={false} onSaved={onSaved} notify={notify} />);
    expect((screen.getByLabelText('Weathertop URL') as HTMLInputElement).value).toBe('https://weathertop.info');
    expect((screen.getByLabelText('Refresh interval (minutes)') as HTMLInputElement).value).toBe('60');
    await waitFor(() => expect(screen.getByTestId('weathertop-state')).toHaveTextContent('Off. No requests are made to Weathertop.'));
    expect(screen.getByRole('button', { name: 'Test connection' })).toBeDisabled();

    fireEvent.click(screen.getByLabelText('Show usage cost'));
    fireEvent.change(screen.getByLabelText('Weathertop URL'), { target: { value: 'http://weathertop:8000' } });
    fireEvent.change(screen.getByLabelText('Refresh interval (minutes)'), { target: { value: '30' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save Weathertop Settings' }));
    await waitFor(() => expect(updateSettings).toHaveBeenCalledWith({
      weathertop: { enabled: true, baseUrl: 'http://weathertop:8000', refreshIntervalMinutes: 30, requestTimeoutSeconds: 15 },
    }));
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith(saved));
    expect(notify).toHaveBeenCalledWith('success', 'Weathertop settings saved and applied.');
  });

  it('blocks an invalid URL or interval', () => {
    render(<WeathertopSettings weathertop={OFF} locked={false} onSaved={vi.fn()} notify={vi.fn()} />);
    fireEvent.change(screen.getByLabelText('Weathertop URL'), { target: { value: 'weathertop.info' } });
    expect(screen.getByRole('button', { name: 'Save Weathertop Settings' })).toBeDisabled();
    expect(screen.getByText('Must be an absolute http or https URL without a query.')).toBeInTheDocument();
    expect(validateWeathertopDraft({ enabled: true, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: '1', requestTimeoutSeconds: '15' }).refreshIntervalMinutes).toBe(true);
    expect(validateWeathertopDraft({ enabled: true, baseUrl: 'https://weathertop.info', refreshIntervalMinutes: '60', requestTimeoutSeconds: '15' })).toEqual({});
  });

  it('tests the connection and shows the result', async () => {
    vi.mocked(getUsagePricingStatus).mockResolvedValue(status({ enabled: true, state: 'Pending' }));
    vi.mocked(refreshUsagePricing).mockResolvedValue(status({ enabled: true, state: 'Ready', modelCount: 473, lastSuccessUtc: '2026-11-28T10:00:00Z' }));
    const notify = vi.fn();
    render(<WeathertopSettings weathertop={{ ...OFF, enabled: true }} locked={false} onSaved={vi.fn()} notify={notify} />);
    await waitFor(() => expect(screen.getByTestId('weathertop-state')).toHaveTextContent('Waiting for the first refresh.'));
    fireEvent.click(screen.getByRole('button', { name: 'Test connection' }));
    await waitFor(() => expect(notify).toHaveBeenCalledWith('success', 'Connected to Weathertop: 473 priced models.'));
    expect(screen.getByTestId('weathertop-state')).toHaveTextContent('Rates loaded.');
    expect(screen.getByText('473')).toBeInTheDocument();
  });

  it('reports a failed connection with its error', async () => {
    vi.mocked(getUsagePricingStatus).mockResolvedValue(status({ enabled: true, state: 'Pending' }));
    vi.mocked(refreshUsagePricing).mockResolvedValue(status({ enabled: true, state: 'Error', lastError: 'Weathertop returned HTTP 503 for GET /v1/rates' }));
    const notify = vi.fn();
    render(<WeathertopSettings weathertop={{ ...OFF, enabled: true }} locked={false} onSaved={vi.fn()} notify={notify} />);
    await waitFor(() => expect(screen.getByRole('button', { name: 'Test connection' })).toBeEnabled());
    fireEvent.click(screen.getByRole('button', { name: 'Test connection' }));
    await waitFor(() => expect(notify).toHaveBeenCalledWith('error', 'Weathertop could not be reached: Weathertop returned HTTP 503 for GET /v1/rates'));
  });

  it('disables editing when locked', () => {
    render(<WeathertopSettings weathertop={OFF} locked onSaved={vi.fn()} notify={vi.fn()} />);
    expect(screen.getByLabelText('Show usage cost')).toBeDisabled();
  });
});
