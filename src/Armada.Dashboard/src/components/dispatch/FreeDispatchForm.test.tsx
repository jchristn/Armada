import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { ApiError } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ dispatchMission: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: () => undefined }) }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t }) };
});
vi.mock('../targets/CaptainTargetPicker', () => ({ default: () => null }));
vi.mock('./SeedArtifacts', () => ({ default: () => <p>Files it starts with</p> }));

import FreeDispatchForm from './FreeDispatchForm';

function Harness({ kind }: { kind: 'Scratch' | 'None' }) {
  const [prompt, setPrompt] = useState('');
  return <FreeDispatchForm kind={kind} employees={[]} captains={[]} prompt={prompt} onPrompt={setPrompt} title="" onTitle={() => undefined} />;
}
const show = (kind: 'Scratch' | 'None') => render(<MemoryRouter initialEntries={['/dispatch']}><Routes><Route path="/dispatch" element={<Harness kind={kind} />} /><Route path="/missions/:id" element={<p>The mission page</p>} /></Routes></MemoryRouter>);

describe('FreeDispatchForm', () => {
  beforeEach(() => vi.clearAllMocks());

  it('asks a question without naming a repository and opens the mission', async () => {
    api.dispatchMission.mockResolvedValue({ id: 'msn_9' });
    show('None');
    for (const name of [/vessel/i, /branch/i, /pipeline/i, /landing/i]) expect(screen.queryByLabelText(name)).not.toBeInTheDocument();
    expect(screen.queryByText('Files it starts with')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Dispatch' })).toBeDisabled();
    await userEvent.type(screen.getByLabelText('What do you want to know?'), 'Which tests are slow?');
    await userEvent.click(screen.getByRole('button', { name: 'Dispatch' }));
    expect(await screen.findByText('The mission page')).toBeInTheDocument();
    expect(api.dispatchMission).toHaveBeenCalledWith({ title: 'Which tests are slow?', description: 'Which tests are slow?', priority: 100, workspaceKind: 'None' });
  });

  it('keeps the text and says why the work could not be sent', async () => {
    api.dispatchMission.mockRejectedValue(new ApiError('The Admiral is busy', 503, null));
    show('Scratch');
    expect(screen.getByText('Files it starts with')).toBeInTheDocument();
    await userEvent.type(screen.getByLabelText('What needs doing?'), 'Sum it');
    await userEvent.click(screen.getByRole('button', { name: 'Dispatch' }));
    await waitFor(() => expect(screen.getByRole('alert')).toHaveTextContent('The Admiral is busy'));
    expect(screen.getByLabelText('What needs doing?')).toHaveValue('Sum it');
  });
});
