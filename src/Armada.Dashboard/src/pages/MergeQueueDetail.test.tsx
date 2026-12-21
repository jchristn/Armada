import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import MergeQueueDetail from './MergeQueueDetail';
import { getMergeEntry, getMissionLandingPreview, getVesselLandingPreview, listVessels, setVoyageLandingMode } from 'armada-ai-client';

vi.mock('armada-ai-client', () => ({
  getMergeEntry: vi.fn(), getMissionLandingPreview: vi.fn(), getVesselLandingPreview: vi.fn(),
  listVessels: vi.fn(), setVoyageLandingMode: vi.fn(), setVesselLandingMode: vi.fn(),
  deleteMergeEntry: vi.fn(), processMergeEntry: vi.fn(), cancelMergeEntry: vi.fn(),
  getMissionDiff: vi.fn(), getMissionLog: vi.fn(),
}));
const locale = { t: (text: string) => text, formatDateTime: () => '', formatRelativeTime: () => '' };
vi.mock('../context/LocaleContext', () => ({ useLocale: () => locale }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isTenantAdmin: true }) }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));

const manual = { vesselId: 'vsl_1', missionId: 'msn_1', voyageId: 'vyg_1', effectiveLandingMode: 'None', effectiveLandingModeSource: 'Voyage', issues: [{ code: 'manual_landing_only', severity: 'Warning', title: 'Manual work', message: 'Manual work' }] };
function renderPage() {
  render(<MemoryRouter initialEntries={['/merge-queue/mrg_1']}><Routes><Route path="/merge-queue/:id" element={<MergeQueueDetail />} /></Routes></MemoryRouter>);
}
beforeEach(() => {
  vi.resetAllMocks();
  vi.mocked(getMergeEntry).mockResolvedValue({ id: 'mrg_1', vesselId: 'vsl_1', missionId: 'msn_1', branchName: 'feature/work', status: 'Queued' } as never);
  vi.mocked(listVessels).mockResolvedValue({ objects: [], totalRecords: 0 } as never);
  vi.mocked(getMissionLandingPreview).mockResolvedValue(manual as never);
});
it('uses the mission override, saves it, and reloads the entry and preview', async () => {
  vi.mocked(setVoyageLandingMode).mockImplementation(async () => {
    vi.mocked(getMissionLandingPreview).mockResolvedValue({ ...manual, effectiveLandingMode: 'MergeAndPush', issues: [] } as never);
    return { landingMode: 'MergeAndPush' };
  });
  renderPage();
  fireEvent.click(await screen.findByRole('button', { name: 'Set landing mode' }));
  fireEvent.click(screen.getByRole('button', { name: 'Save' }));
  await waitFor(() => expect(setVoyageLandingMode).toHaveBeenCalledWith('vyg_1', 'MergeAndPush'));
  await waitFor(() => expect(screen.queryByRole('button', { name: 'Set landing mode' })).toBeNull());
  expect(getMergeEntry).toHaveBeenCalledTimes(2);
  expect(getMissionLandingPreview).toHaveBeenCalledTimes(3);
  expect(getVesselLandingPreview).not.toHaveBeenCalled();
});
it('uses a vessel preview for an entry with no mission', async () => {
  vi.mocked(getMergeEntry).mockResolvedValue({ id: 'mrg_1', vesselId: 'vsl_1', missionId: null, branchName: 'feature/work', status: 'Queued' } as never);
  vi.mocked(getVesselLandingPreview).mockResolvedValue({ ...manual, missionId: null, voyageId: null, effectiveLandingModeSource: 'Vessel' } as never);
  renderPage();
  await screen.findByRole('button', { name: 'Set landing mode' });
  expect(getVesselLandingPreview).toHaveBeenCalledWith('vsl_1', 'feature/work');
  expect(getMissionLandingPreview).not.toHaveBeenCalled();
});
