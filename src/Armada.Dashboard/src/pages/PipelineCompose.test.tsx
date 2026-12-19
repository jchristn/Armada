import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';
import { asPage } from '../test/asPage';

const api = vi.hoisted(() => ({ composePipeline: vi.fn(), createPipeline: vi.fn(), listPipelines: vi.fn(), suggestPipelines: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: () => undefined }) }));
vi.mock('../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t }) };
});
vi.mock('../lib/employees', async (original) => ({ ...(await original<object>()), listWorkingEmployees: async () => [
  { id: 'emp_1', name: 'Ada', duties: ['Build'], status: 'Active' }, { id: 'emp_2', name: 'Bo', duties: ['Judge'], status: 'Active' },
] }));

import PipelineCompose from './PipelineCompose';

function Landed() { const { state } = useLocation(); return <p>Dispatch with {(state as { composedPipeline: { name: string } }).composedPipeline.name}</p>; }
const show = () => render(<MemoryRouter initialEntries={['/pipelines/compose']}><Routes><Route path="/pipelines/compose" element={<PipelineCompose />} /><Route path="/dispatch" element={<Landed />} /></Routes></MemoryRouter>);

describe('PipelineCompose', () => {
  it('shows an objection beside its step and lets the pipeline go once it is gone', async () => {
    api.listPipelines.mockResolvedValue(asPage([]));
    api.composePipeline.mockImplementation(async (request: { stages: { employeeName: string }[] }, dryRun?: boolean) => (request.stages.length < 2
      ? { valid: false, pipeline: null, findings: [{ rule: 'NoVerifierBeforeLanding', stageOrder: 1, message: 'server words' }] }
      : { valid: true, findings: [], pipeline: dryRun ? null : { id: 'ppl_1', name: 'Composed', stages: [] } }));
    show();
    fireEvent.change(await screen.findByLabelText('Step 1: Employee'), { target: { value: 'Ada' } });
    const objection = await screen.findByText(/Nobody checks this work before it lands/, undefined, { timeout: 3000 });
    expect(within(objection.closest('.composer-step') as HTMLElement).getByLabelText('Step 1: Employee')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Use it in Dispatch' })).toBeDisabled();

    await userEvent.click(screen.getByRole('button', { name: 'Add a step' }));
    fireEvent.change(screen.getByLabelText('Step 2: Employee'), { target: { value: 'Bo' } });
    expect(await screen.findByText('Nothing speaks against this pipeline.', undefined, { timeout: 3000 })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Use it in Dispatch' }));
    await waitFor(() => expect(screen.getByText('Dispatch with Composed')).toBeInTheDocument());
  });
});
