import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { listCaptains, runReviewerBattery } from 'armada-ai-client';
import type { ReviewerBatteryRun } from 'armada-ai-client/types/reliability';
import { translateTemplate } from '../../i18n/runtime';
import ReviewerBatteryDialog from './ReviewerBatteryDialog';

vi.mock('armada-ai-client', async (importOriginal) => ({ ...(await importOriginal<typeof import('armada-ai-client')>()), listCaptains: vi.fn(), runReviewerBattery: vi.fn() }));
const localeValue = { t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en' };
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));

const run = (over: Partial<ReviewerBatteryRun> = {}): ReviewerBatteryRun => ({
  employeeId: 'emp_1', employeeName: 'Judge', captainId: 'cpt_1', captainName: 'Ada', estimatedTokens: 1200000, estimatedFromReviews: 16, runId: null, skippedReason: null, ...over,
});
const show = (onStarted = vi.fn(), onClose = vi.fn()) => {
  render(<MemoryRouter><ReviewerBatteryDialog employee={{ id: 'emp_1', name: 'Judge' }} onClose={onClose} onStarted={onStarted} /></MemoryRouter>);
  return { onStarted, onClose };
};

describe('ReviewerBatteryDialog', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(listCaptains).mockResolvedValue({ success: true, totalRecords: 1, totalMs: 1, objects: [{ id: 'cpt_1', name: 'Ada' }] } as never);
    vi.mocked(runReviewerBattery).mockResolvedValue({ preview: true, reviewsPerRun: 48, runs: [run()] });
  });

  it('shows what runs and roughly what it uses, starts only on Start, and creates the repository it needs', async () => {
    const { onStarted, onClose } = show();
    expect(screen.getByRole('button', { name: 'Start' })).toBeDisabled();
    expect(await screen.findByText('About 1.2M tokens')).toBeInTheDocument();
    expect(screen.getByText(/Reviews in all: 48\./)).toHaveTextContent('count against the allowance');
    expect(vi.mocked(runReviewerBattery).mock.calls.every(([request]) => request?.preview)).toBe(true);
    fireEvent.click(screen.getByRole('button', { name: 'Start' }));
    await waitFor(() => expect(onStarted).toHaveBeenCalled());
    expect(runReviewerBattery).toHaveBeenLastCalledWith({ employees: ['emp_1'], captainIds: [], runCount: 3, createFixtureVessel: true });
    expect(onClose).toHaveBeenCalled();
  });

  it('asks again when a captain or the number of runs changes, and not for a number out of range', async () => {
    show();
    await screen.findByText('About 1.2M tokens');
    await screen.findByRole('option', { name: 'Ada' });
    fireEvent.change(screen.getByRole('combobox', { name: 'Captain' }), { target: { value: 'cpt_1' } });
    await waitFor(() => expect(runReviewerBattery).toHaveBeenLastCalledWith({ employees: ['emp_1'], captainIds: ['cpt_1'], runCount: 3, preview: true }));
    const calls = vi.mocked(runReviewerBattery).mock.calls.length;
    fireEvent.change(screen.getByLabelText('Runs of each change'), { target: { value: '11' } });
    expect(screen.getByText('Must be a whole number from 1 to 10.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Start' })).toBeDisabled();
    expect(vi.mocked(runReviewerBattery).mock.calls.length).toBe(calls);
  });

  it('says when it cannot estimate, and starts nothing for an employee without a captain', async () => {
    vi.mocked(runReviewerBattery).mockResolvedValue({ preview: true, reviewsPerRun: 48, runs: [run({ captainId: null, captainName: null, estimatedTokens: null, skippedReason: 'Name the captains in captainIds.' })] });
    show();
    expect(await screen.findByText('Uses no captain by name. Choose one above to measure it.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Start' })).toBeDisabled();
    expect(screen.queryByText(/captainIds/)).toBeNull();
  });
});
