import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError, approveRelease, getReleaseApproval, getReleaseRun, listRegistries, rejectRelease } from 'armada-ai-client';
import type { PackageRegistry, ReleaseApproval } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';
import ReleaseApprovalCard from './ReleaseApprovalCard';

vi.mock('armada-ai-client', async (importOriginal) => ({ ...await importOriginal<typeof import('armada-ai-client')>(), approveRelease: vi.fn(), getReleaseApproval: vi.fn(), getReleaseRun: vi.fn(), listRegistries: vi.fn(), rejectRelease: vi.fn() }));
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
vi.mock('../../lib/useEmployeeNames', () => ({ useEmployeeName: () => 'Rhea' }));
vi.mock('../../lib/useUserNames', () => ({ useUserNames: () => () => 'Ann' }));

const line = (ordinal: number, kind: string, label: string, over = {}) => ({ approvalId: 'rap_1', ordinal, kind, label, detail: null, reference: null, ...over });
const approval = (over: Partial<ReleaseApproval> = {}): ReleaseApproval => ({
  id: 'rap_1', tenantId: 'default', releaseId: 'rel_1', vesselId: 'vsl_1', kind: 'Version', state: 'Open', currentVersion: '1.3.0', proposedVersion: '2.0.0', proposedBump: 'Major', reason: 'Callers must change.', commitHash: '7df37a45c9bd00', firstRelease: false,
  permanenceNote: 'The server says it stays.', requestedByEmployeeId: 'emp_1', approvedVersion: null, answeredByUserId: null, answeredUtc: null, comment: null, createdUtc: '', lastUpdateUtc: '',
  lines: [line(0, 'Alternative', '1.4.0', { reference: 'Minor' }), line(1, 'Alternative', '2.0.0', { reference: 'Major' }), line(2, 'Package', 'Acme.Core', { detail: 'nuget.org (NuGet)', reference: 'reg_1' }), line(3, 'Breaking', 'feat!: money is a decimal', { reference: '3611d4d675' })],
  ...over,
} as unknown as ReleaseApproval);
const registry = { id: 'reg_1', name: 'nuget.org', kind: 'NuGet', enabled: true, packages: [] } as unknown as PackageRegistry;
const show = (props = {}) => render(<MemoryRouter><ReleaseApprovalCard approvalId="rap_1" vesselName="shared-lib" {...props} /></MemoryRouter>);

beforeEach(() => {
  vi.clearAllMocks();
  vi.mocked(getReleaseApproval).mockResolvedValue(approval());
  vi.mocked(getReleaseRun).mockRejectedValue(new ApiError('Not found', 404, null));
  vi.mocked(listRegistries).mockResolvedValue({ success: true, totalRecords: 1, totalMs: 1, objects: [registry] } as never);
  vi.mocked(approveRelease).mockImplementation(async (_id, body) => approval({ state: 'Approved', approvedVersion: body?.version ?? null }));
});

describe('ReleaseApprovalCard', () => {
  it('says what cannot be undone beside the answer, and approves the number that is chosen', async () => {
    show();
    expect(await screen.findByText('Release shared-lib as 2.0.0?')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByRole('note')).toHaveTextContent(/What cannot be undone.*can never be replaced or published a second time/));
    expect(screen.getByText('feat!: money is a decimal')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('radio', { name: /1\.4\.0/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Approve 1.4.0 and publish' }));
    await waitFor(() => expect(approveRelease).toHaveBeenCalledWith('rap_1', { version: '1.4.0' }));
  });

  it('keeps the server\'s own sentence when a registry is not known to the reader', async () => {
    vi.mocked(listRegistries).mockRejectedValue(new Error('no'));
    show();
    await waitFor(() => expect(screen.getByRole('note')).toHaveTextContent('The server says it stays.'));
  });

  it('refuses a text that is no version', async () => {
    show();
    fireEvent.click(await screen.findByRole('radio', { name: 'Another one' }));
    fireEvent.change(screen.getByRole('textbox', { name: 'Version' }), { target: { value: 'soon' } });
    expect(screen.getByRole('button', { name: 'Approve soon and publish' })).toBeDisabled();
  });

  it('asks for a tick before a first release', async () => {
    vi.mocked(getReleaseApproval).mockResolvedValue(approval({ firstRelease: true, currentVersion: null }));
    show();
    const approve = await screen.findByRole('button', { name: 'Approve 2.0.0 and publish' });
    expect(approve).toBeDisabled();
    expect(screen.queryByText('Breaks callers', { selector: '.tag' })).toBeNull();
    await waitFor(() => expect(screen.getByRole('note')).toHaveTextContent('It takes these names for good: Acme.Core.'));
    fireEvent.click(screen.getByRole('checkbox', { name: /I have read what this release does/ }));
    expect(approve).toBeEnabled();
  });

  it('shows the question as out of date when more landed meanwhile', async () => {
    const answered = vi.fn();
    vi.mocked(approveRelease).mockRejectedValue(new ApiError('More changes landed.', 409, { code: 'Stale' }));
    const moved = vi.fn();
    show({ onAnswered: answered, onMoved: moved });
    const approve = await screen.findByRole('button', { name: 'Approve 2.0.0 and publish' });
    vi.mocked(getReleaseApproval).mockResolvedValue(approval({ state: 'Stale' }));
    fireEvent.click(approve);
    expect(await screen.findByText(/More changes landed, so this question is out of date/)).toBeInTheDocument();
    expect(screen.getByText('More changes landed.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /and publish/ })).toBeNull();
    // Moved is not answered: the page keeps its word about the old card.
    expect(moved).toHaveBeenCalled();
    expect(answered).not.toHaveBeenCalled();
    expect(pushToast).toHaveBeenCalledWith('warning', expect.stringContaining('Nothing was released.'));
  });

  it('ends the release with a reason', async () => {
    vi.mocked(rejectRelease).mockResolvedValue(approval({ state: 'Rejected' }));
    show();
    fireEvent.click(await screen.findByRole('button', { name: 'Do not release' }));
    const ask = await screen.findByRole('dialog', { name: 'Do not release this?' });
    fireEvent.change(within(ask).getByRole('textbox'), { target: { value: ' Not before March ' } });
    fireEvent.click(within(ask).getByRole('button', { name: 'End the release' }));
    await waitFor(() => expect(rejectRelease).toHaveBeenCalledWith('rap_1', { comment: 'Not before March' }));
  });

  it('asks about a withdrawal without a number, and says who keeps the version', async () => {
    vi.mocked(getReleaseApproval).mockResolvedValue(approval({ kind: 'Withdrawal', currentVersion: '2.0.0' }));
    show();
    expect(await screen.findByText('Take back shared-lib 2.0.0?')).toBeInTheDocument();
    expect(screen.queryByRole('radio')).toBeNull();
    expect(screen.getByRole('note')).toHaveTextContent('Whoever has it keeps it');
    fireEvent.click(screen.getByRole('button', { name: 'Take it back' }));
    await waitFor(() => expect(approveRelease).toHaveBeenCalledWith('rap_1', {}));
  });

  it('declares a push lost only with a reason, and offers no rejection', async () => {
    vi.mocked(getReleaseApproval).mockResolvedValue(approval({ kind: 'LostPush', currentVersion: '2.0.0' }));
    show();
    expect(await screen.findByText('Was the push of shared-lib 2.0.0 lost?')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Do not release' })).toBeNull();
    const declare = screen.getByRole('button', { name: 'Declare the push lost' });
    expect(declare).toBeDisabled();
    fireEvent.change(screen.getByLabelText('Why the push is lost'), { target: { value: ' The computer is gone ' } });
    fireEvent.click(declare);
    await waitFor(() => expect(approveRelease).toHaveBeenCalledWith('rap_1', { comment: 'The computer is gone' }));
  });
});
