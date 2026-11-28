import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import Dispatch from './Dispatch';
import { createVoyage, listCaptains, listPersonas, listPipelines, listRuntimeLogins, listVessels, previewCaptainTargetSelection } from '../api/client';
import { translateTemplate } from '../i18n/runtime';

vi.mock('../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../api/client')>()),
  listVessels: vi.fn(), listPipelines: vi.fn(), listCaptains: vi.fn(), listPersonas: vi.fn(), createVoyage: vi.fn(),
  getVesselReadiness: vi.fn(async () => null), listRuntimeLogins: vi.fn(), listHarbors: vi.fn(async () => []), previewCaptainTargetSelection: vi.fn(),
}));
vi.mock('../components/blackbox/DispatchWarnings', () => ({ default: () => null }));
vi.mock('../components/shared/PlaybookSelector', () => ({ default: () => null }));
vi.mock('../components/shared/ReadinessPanel', () => ({ default: () => null }));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: true, isTenantAdmin: true, user: { user: { id: 'usr_1', tenantId: 'default' } } }) }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));

function page<T>(objects: T[]) {
  return { success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: objects.length, totalMs: 1, objects };
}

beforeEach(() => {
  vi.mocked(listVessels).mockResolvedValue(page([{ id: 'vsl_1', name: 'gateway' }]) as never);
  vi.mocked(listPipelines).mockResolvedValue(page([]) as never);
  vi.mocked(listCaptains).mockResolvedValue(page([]) as never);
  vi.mocked(listPersonas).mockResolvedValue(page([]) as never);
  vi.mocked(listRuntimeLogins).mockResolvedValue(page([{ id: 'rlg_w', name: 'Work', runtime: 'Codex', harborId: null, accountEmail: 'codex-a@example.com', status: 'SignedIn', active: true }]) as never);
  vi.mocked(previewCaptainTargetSelection).mockResolvedValue({ missionId: '', mode: 'Enforce', strategy: 'FirstAvailable', evaluatedUtc: '', reasonCode: 'NoEligibleCaptain', candidates: page([]) } as never);
  vi.mocked(createVoyage).mockReset().mockResolvedValue({ id: 'vyg_1' } as never);
});

async function fill() {
  render(<MemoryRouter><Dispatch /></MemoryRouter>);
  await screen.findByRole('option', { name: 'gateway' });
  fireEvent.change(screen.getByLabelText('Vessel'), { target: { value: 'vsl_1' } });
  fireEvent.change(screen.getByLabelText('Description'), { target: { value: 'Fix the flaky test' } });
}

describe('Dispatch who runs it', () => {
  it('sends no target when routing is automatic', async () => {
    await fill();
    expect(screen.getByText('Who runs it')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Dispatch' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createVoyage).mock.calls[0][0]).not.toHaveProperty('captainTarget');
  });

  it('sends any captain on the chosen login, strict by default', async () => {
    await fill();
    const group = screen.getByRole('radiogroup', { name: 'Who runs it' });
    fireEvent.click(within(group).getByLabelText('Any captain on a login'));
    fireEvent.change(await screen.findByLabelText('Login', { selector: 'select' }), { target: { value: 'rlg_w' } });
    fireEvent.click(screen.getByRole('button', { name: 'Dispatch' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createVoyage).mock.calls[0][0].captainTarget).toEqual({ kind: 'Login', loginId: 'rlg_w', strict: true });
  });

  it('refuses to dispatch until the chosen mode has its field', async () => {
    await fill();
    fireEvent.click(within(screen.getByRole('radiogroup', { name: 'Who runs it' })).getByLabelText('Lowest usage of a runtime'));
    fireEvent.click(screen.getByRole('button', { name: 'Dispatch' }));
    expect(await screen.findAllByText('Choose a runtime.')).not.toHaveLength(0);
    expect(createVoyage).not.toHaveBeenCalled();
  });
});
