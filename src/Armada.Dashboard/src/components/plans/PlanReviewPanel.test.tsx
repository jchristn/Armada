import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { ApiError } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ getPlanFit: vi.fn(), setSliceTarget: vi.fn(), listCaptains: vi.fn(), listRuntimeLogins: vi.fn() }));
const auth = vi.hoisted(() => ({ isAdmin: true, isTenantAdmin: false }));
const toast = vi.hoisted(() => vi.fn());
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: toast }) }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, locale: 'en', formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => undefined }));
vi.mock('../../lib/employees', async (original) => ({ ...(await original<object>()), listWorkingEmployees: async () => [
  { id: 'emp_1', name: 'Ada', handle: 'ada', title: 'Builder', duties: ['Build'], status: 'Active' }, { id: 'emp_2', name: 'Bo', handle: 'bo', title: null, duties: ['Build', 'Judge'], status: 'Active' },
] }));
vi.mock('../targets/CaptainTargetPicker', () => ({ default: () => null }));

import PlanReviewPanel from './PlanReviewPanel';

const slice = (over: object) => ({
  slice: 1, title: 'Parse the file', duty: 'Build', employeeId: 'emp_1', employeeName: 'Ada', chosenBy: 'Planner', captainTarget: null, tier: 'Economy', tierFromEnvelope: false,
  estimate: { files: 9, steps: 30, contextTokens: null }, verifier: 'Bo', limit: { maxFiles: 4, maxSteps: null, maxContextTokens: null, source: 'Configured', capabilities: [] }, result: 'TooLarge', reasons: [], candidateCaptainIds: [], ...over,
});
const report = (slices: object[], fits: boolean) => ({ planId: 'msn_1', contractVersion: 5, fits, result: fits ? 'Fits' : 'TooLarge', slices, findings: [], contractErrors: [], summary: '' });
const mission = { id: 'msn_1', status: 'Review', vesselId: 'vsl_1', lastUpdateUtc: '2026-01-01T00:00:00Z' } as never;
const show = () => render(<MemoryRouter><PlanReviewPanel mission={mission} captains={[]} /></MemoryRouter>);

describe('PlanReviewPanel', () => {
  beforeEach(() => { vi.clearAllMocks(); auth.isAdmin = true; api.getPlanFit.mockResolvedValue(report([slice({}), slice({ slice: 2, title: 'Write the docs', result: 'Fits', estimate: { files: 1, steps: 3 } })], false)); });

  it('says who, how large, who checks and why a slice does not fit, without opening anything', async () => {
    show();
    const table = await screen.findByRole('table', { name: 'Slices of the plan' });
    expect(within(table).getByText(/Parse the file/)).toBeInTheDocument();
    expect(within(table).getByText('9 files, 30 steps')).toBeInTheDocument();
    const mark = within(table).getByRole('button', { name: 'Slice 1: Too large. Show why.' });
    expect(mark.title).toMatch(/\S+ \S+/);
    expect(mark).toHaveAttribute('aria-expanded', 'true');
    const fits = within(table).getByRole('button', { name: 'Slice 2: Fits. Show why.' });
    expect(fits).toHaveAttribute('aria-expanded', 'false');
    await userEvent.click(fits);
    expect(fits).toHaveAttribute('aria-expanded', 'true');
  });

  it('gives a slice to somebody else and shows the mark change', async () => {
    api.setSliceTarget.mockResolvedValue(report([slice({ employeeId: 'emp_2', employeeName: 'Bo', chosenBy: 'Person', verifier: null, result: 'Fits' })], true));
    show();
    await userEvent.click(await screen.findByRole('button', { name: 'Change who does slice 1' }));
    const dialog = screen.getByRole('dialog');
    await within(dialog).findByRole('option', { name: 'Bo' });
    fireEvent.change(within(dialog).getByLabelText(/^Employee/), { target: { value: 'emp_2' } });
    expect(within(dialog).getByText(/Bo checks this slice too/)).toBeInTheDocument();
    await userEvent.click(within(dialog).getByRole('button', { name: 'Save and check the fit' }));
    await waitFor(() => expect(api.setSliceTarget).toHaveBeenCalledWith('msn_1', 1, { employee: 'emp_2', captainTarget: null, tier: 'Economy', reason: null }));
    expect(await screen.findByRole('button', { name: 'Slice 1: Fits. Show why.' })).toBeInTheDocument();
    expect(toast).toHaveBeenCalledWith('success', 'Slice 1 is changed. Fit: Fits.');
  });

  it('only shows the plan to a person who may not change it', async () => {
    auth.isAdmin = false;
    show();
    await screen.findByRole('table', { name: 'Slices of the plan' });
    expect(screen.queryByRole('button', { name: /Change who does/ })).not.toBeInTheDocument();
  });

  it('says that no plan was accepted and what to do, and offers a retry after an error', async () => {
    api.getPlanFit.mockRejectedValueOnce(new ApiError('No plan', 409, null));
    const { unmount } = show();
    expect(await screen.findByText(/This stage handed in no plan that Armada could accept/)).toBeInTheDocument();
    unmount();
    api.getPlanFit.mockRejectedValueOnce(new Error('down'));
    show();
    await userEvent.click(await screen.findByRole('button', { name: /retry|try again/i }));
    expect(await screen.findByRole('table', { name: 'Slices of the plan' })).toBeInTheDocument();
  });
});
