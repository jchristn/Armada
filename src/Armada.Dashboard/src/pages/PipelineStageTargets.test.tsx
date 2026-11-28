import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import PipelineDetail from './PipelineDetail';
import Pipelines from './Pipelines';
import { createVoyage, getPipeline, listCaptains, listPersonas, listPipelines, listRuntimeLogins, listVessels, previewCaptainTargetSelection, updatePipeline } from '../api/client';
import { translateTemplate } from '../i18n/runtime';
import type { Pipeline } from '../types/models';

vi.mock('../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../api/client')>()),
  listPipelines: vi.fn(), listPersonas: vi.fn(), listVessels: vi.fn(), createPipeline: vi.fn(), updatePipeline: vi.fn(), getPipeline: vi.fn(),
  createVoyage: vi.fn(), listCaptains: vi.fn(), listRuntimeLogins: vi.fn(), listHarbors: vi.fn(async () => []), previewCaptainTargetSelection: vi.fn(),
}));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isTenantAdmin: true, isAdmin: true, user: { user: { id: 'usr_1', tenantId: 'default' } } }) }));
vi.mock('../components/shared/UserScopeFilter', () => ({ default: () => null }));

function page<T>(objects: T[]) {
  return { success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: objects.length, totalMs: 1, objects };
}

const judgeTarget = { kind: 'Runtime' as const, runtime: 'Codex', strategy: 'MostRemainingAllowance' as const, strict: true };
const pipeline: Pipeline = {
  id: 'ppl_1', tenantId: 'default', userId: 'usr_1', scope: 'TenantWide', name: 'Reviewed', description: null,
  stages: [
    { id: 'stg_1', pipelineId: 'ppl_1', order: 1, personaName: 'Worker', isOptional: false, description: 'Build it', requiresReview: false, reviewDenyAction: 'RetryStage' },
    { id: 'stg_2', pipelineId: 'ppl_1', order: 2, personaName: 'Judge', isOptional: false, description: null, requiresReview: false, reviewDenyAction: 'RetryStage', captainTarget: judgeTarget },
  ],
  isBuiltIn: false, active: true, judgeStrength: 'Wait', createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
};

beforeEach(() => {
  vi.mocked(getPipeline).mockReset().mockResolvedValue(pipeline);
  vi.mocked(listPipelines).mockReset().mockResolvedValue(page([pipeline]) as never);
  vi.mocked(listPersonas).mockReset().mockResolvedValue(page([{ name: 'Worker' }, { name: 'Judge' }]) as never);
  vi.mocked(listVessels).mockReset().mockResolvedValue(page([{ id: 'vsl_1', name: 'gateway' }]) as never);
  vi.mocked(listCaptains).mockReset().mockResolvedValue(page([{ id: 'cpt_1', name: 'claude-1', runtime: 'ClaudeCode', loginId: null, login: null }]) as never);
  vi.mocked(listRuntimeLogins).mockReset().mockResolvedValue(page([{ id: 'rlg_p', name: 'Personal', runtime: 'ClaudeCode', harborId: null, accountEmail: 'personal@example.com', status: 'SignedIn', active: true }]) as never);
  vi.mocked(updatePipeline).mockReset().mockResolvedValue(pipeline);
  vi.mocked(createVoyage).mockReset().mockResolvedValue({ id: 'vyg_1' } as never);
  vi.mocked(previewCaptainTargetSelection).mockReset().mockResolvedValue({ missionId: '', mode: 'Enforce', strategy: 'FirstAvailable', evaluatedUtc: '', reasonCode: 'NoEligibleCaptain', candidates: page([]) } as never);
});

function renderDetail() {
  render(
    <MemoryRouter initialEntries={['/pipelines/Reviewed']}>
      <Routes><Route path="/pipelines/:name" element={<PipelineDetail />} /></Routes>
    </MemoryRouter>,
  );
}

describe('pipeline stage targets', () => {
  it('shows each stage target in the Target column', async () => {
    renderDetail();
    const table = (await screen.findByText('Build it')).closest('table')!;
    expect(within(table).getByText('Lowest usage of Codex (strict)')).toBeInTheDocument();
    expect(within(table).getByText('Automatic')).toBeInTheDocument();
  });

  it('pins a stage to a login from the edit dialog and saves every stage with its target', async () => {
    renderDetail();
    await screen.findByText('Build it');
    fireEvent.click(screen.getByRole('button', { name: 'Edit stages' }));
    fireEvent.click(screen.getByRole('button', { name: 'Stage 1 target: Automatic' }));
    const dialog = screen.getByRole('dialog', { name: 'Stage target' });
    fireEvent.click(within(dialog).getByLabelText('Any captain on a login'));
    fireEvent.change(within(dialog).getByLabelText('Login', { selector: 'select' }), { target: { value: 'rlg_p' } });
    expect(await within(dialog).findByText(/Target matches nothing right now/)).toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Save' }));
    expect(screen.getByRole('button', { name: 'Stage 1 target: Any captain on personal@example.com (strict)' })).toBeInTheDocument();
    fireEvent.submit(screen.getByRole('heading', { name: 'Edit Pipeline' }).closest('form')!);
    await waitFor(() => expect(updatePipeline).toHaveBeenCalledTimes(1));
    const stages = (vi.mocked(updatePipeline).mock.calls[0][1] as unknown as { stages: { personaName: string; captainTarget: unknown; description: string | null }[] }).stages;
    expect(stages.map((s) => s.captainTarget)).toEqual([{ kind: 'Login', loginId: 'rlg_p', strict: true }, judgeTarget]);
    expect(stages[0].description).toBe('Build it');
  });

  it('runs the pipeline with a target for its first stage', async () => {
    renderDetail();
    await screen.findByText('Build it');
    fireEvent.click(screen.getByRole('button', { name: /Run/ }));
    const form = screen.getByRole('heading', { name: 'Run Pipeline' }).closest('form')!;
    fireEvent.click(within(form).getByLabelText('Lowest usage of a runtime'));
    fireEvent.change(within(form).getByLabelText('Captain runtime', { selector: 'select' }), { target: { value: 'ClaudeCode' } });
    fireEvent.submit(form);
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createVoyage).mock.calls[0][0].captainTarget).toEqual({ kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true });
  });

  it('keeps stage targets when the pipeline is saved from the Pipelines list', async () => {
    render(<MemoryRouter><Pipelines /></MemoryRouter>);
    await screen.findAllByText('Reviewed');
    fireEvent.click(screen.getAllByText('Reviewed')[0].closest('tr')!);
    fireEvent.click(await screen.findByRole('button', { name: 'Edit' }));
    const form = await screen.findByRole('heading', { name: 'Edit Pipeline' });
    fireEvent.submit(form.closest('form')!);
    await waitFor(() => expect(updatePipeline).toHaveBeenCalledTimes(1));
    const stages = (vi.mocked(updatePipeline).mock.calls[0][1] as unknown as { stages: { captainTarget: unknown }[] }).stages;
    expect(stages.map((s) => s.captainTarget)).toEqual([null, judgeTarget]);
  });
});
