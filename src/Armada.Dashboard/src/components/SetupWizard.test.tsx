import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';

const api = vi.hoisted(() => ({
  listFleets: vi.fn(), listVessels: vi.fn(), listCaptains: vi.fn(), createCaptain: vi.fn(), createVessel: vi.fn(), enumerateModelEndpoints: vi.fn(), enumerateEmployees: vi.fn(),
  createConversation: vi.fn(), getHealth: vi.fn(), listHarbors: vi.fn(), sendConversationMessage: vi.fn(), enumerateConversationMessages: vi.fn(), getConversation: vi.fn(),
}));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api, listRuntimeLogins: async () => ({ objects: [] }), getHealth: api.getHealth, listHarbors: api.listHarbors }));
vi.mock('../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t }) };
});

import SetupWizard from './SetupWizard';

const page = (objects: unknown[]) => Promise.resolve({ objects, totalRecords: objects.length });
const onClose = vi.fn();

function Where() {
  const at = useLocation();
  return <output data-testid="where">{at.pathname}</output>;
}

function open(captains: unknown[], vessels: unknown[] = [{ id: 'vsl_1', name: 'shop', fleetId: 'flt_1', repoUrl: 'https://me:secret@example.com/shop.git' }]) {
  api.listFleets.mockImplementation(() => page([{ id: 'flt_1', name: 'Fleet' }]));
  api.listVessels.mockImplementation(() => page(vessels));
  api.listCaptains.mockImplementation(() => page(captains));
  api.enumerateEmployees.mockImplementation(() => page([{ id: 'emp_1', name: 'Ada', isBuiltIn: true }]));
  render(<MemoryRouter><SetupWizard onClose={onClose} /><Where /></MemoryRouter>);
}

async function toCaptainStep() {
  await screen.findByText('From zero to your first answer');
  await waitFor(() => expect(screen.queryByText('Loading existing Armada resources...')).toBeNull());
  fireEvent.click(screen.getByRole('button', { name: 'Start Setup' }));
  fireEvent.click(await screen.findByRole('button', { name: 'Use Fleet' }));
  fireEvent.click(await screen.findByRole('button', { name: 'Use Vessel' }));
  await screen.findByRole('heading', { name: 'Choose who answers you' });
}

async function toQuestion() {
  await toCaptainStep();
  fireEvent.click(screen.getByRole('button', { name: 'Use Captain' }));
  await screen.findByRole('heading', { name: 'Ask your first question' });
}

const CLAUDE = { id: 'cpt_1', name: 'Claude', runtime: 'ClaudeCode', state: 'Idle' };
const CUSTOM = { id: 'cpt_2', name: 'Robot', runtime: 'Custom', state: 'Idle' };

describe('SetupWizard', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    api.getHealth.mockResolvedValue({ HostedMode: false });
    api.listHarbors.mockResolvedValue([]);
    api.createConversation.mockResolvedValue({ id: 'cnv_1' });
    api.sendConversationMessage.mockResolvedValue({ messageId: 'cmsg_1', turnId: 'turn_1' });
    api.getConversation.mockResolvedValue({ conversation: { id: 'cnv_1' }, activeTurn: { turnId: 'turn_1', text: 'It is' } });
    api.enumerateConversationMessages.mockResolvedValue({ messages: [], hasMore: false });
  });
  afterEach(() => vi.useRealTimers());

  it('on a hosted server says that a computer must be connected, until one is', async () => {
    api.getHealth.mockResolvedValue({ HostedMode: true, PortalUrl: 'https://accounts.example.com/' });
    open([CLAUDE]);
    await toCaptainStep();
    expect(await screen.findByRole('link', { name: 'How to connect your computer' })).toHaveAttribute('href', 'https://accounts.example.com/getting-started');
    fireEvent.click(screen.getByRole('button', { name: 'Use Captain' }));
    await screen.findByRole('heading', { name: 'Ask your first question' });
    expect(screen.getByText('Connect your computer first.')).toBeInTheDocument();
    api.listHarbors.mockResolvedValue([{ id: 'hbr_1', enabled: true, connectionStatus: 'Connected' }]);
    await waitFor(() => expect(screen.queryByText('Connect your computer first.')).toBeNull(), { timeout: 7000 });
  }, 15000);

  it('ends at the executive\'s answer about the vessel, without a mission', async () => {
    open([CLAUDE]);
    await toQuestion();
    const question = screen.getByLabelText('Your question') as HTMLTextAreaElement;
    expect(question.value).toContain('shop (https://example.com/shop.git)');
    expect(question.value).not.toContain('secret');

    vi.useFakeTimers();
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Ask' })); });
    expect(api.createConversation).toHaveBeenCalledWith({ vesselId: 'vsl_1', captainId: 'cpt_1' });
    expect(screen.getByText(/Ada is reading the repository/)).toBeInTheDocument();
    await act(async () => { await vi.advanceTimersByTimeAsync(2000); });
    expect(screen.getByText('It is')).toBeInTheDocument();
    await act(async () => { await vi.advanceTimersByTimeAsync(60000); });
    expect(screen.getByText(/You do not have to wait/)).toBeInTheDocument();

    api.enumerateConversationMessages.mockResolvedValue({ hasMore: false, messages: [
      { id: 'cmsg_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'q' },
      { id: 'cmsg_2', sequence: 2, role: 'Assistant', kind: 'Text', contentText: 'It is a shop.' },
    ] });
    await act(async () => { await vi.advanceTimersByTimeAsync(2000); });
    expect(screen.getByText('It is a shop.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Keep Talking' }));
    expect(screen.getByTestId('where')).toHaveTextContent('/conversations/cnv_1');
    expect(onClose).toHaveBeenCalled();
  });

  it('shows why there is no answer, and asks again in the same conversation', async () => {
    open([CLAUDE]);
    await toQuestion();
    api.sendConversationMessage.mockRejectedValueOnce(new Error('The captain is busy.'));
    fireEvent.click(screen.getByRole('button', { name: 'Ask' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The captain is busy.');
    fireEvent.click(screen.getByRole('button', { name: 'Try Again' }));
    await waitFor(() => expect(api.sendConversationMessage).toHaveBeenCalledTimes(2));
    expect(api.createConversation).toHaveBeenCalledTimes(1);
  });

  it('says why the answer has not started', async () => {
    open([CLAUDE]);
    await toQuestion();
    api.getConversation.mockResolvedValue({ conversation: { id: 'cnv_1' }, activeTurn: { turnId: 'turn_1', waitReason: 'LoginUnavailable', waitDetail: 'The login is signed out.' } });
    vi.useFakeTimers();
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Ask' })); });
    await act(async () => { await vi.advanceTimersByTimeAsync(2000); });
    expect(screen.getByText('The login is signed out.')).toBeInTheDocument();
  });

  it('creates a captain on an inference endpoint', async () => {
    api.enumerateModelEndpoints.mockImplementation(() => page([
      { id: 'mep_e', name: 'vectors', kind: 'Embedding', provider: 'Ollama' },
      { id: 'mep_1', name: 'local', kind: 'Inference', provider: 'Ollama', model: 'qwen' },
      { id: 'mep_2', name: 'cloud', kind: 'Inference', provider: 'OpenAI', model: 'gpt' },
    ]));
    api.createCaptain.mockImplementation(async (body: object) => ({ ...body, id: 'cpt_9', state: 'Idle' }));
    open([]);
    await toCaptainStep();
    fireEvent.change(screen.getByDisplayValue('Claude Code'), { target: { value: 'ApiEndpoint' } });
    const field = screen.getByLabelText('Inference Endpoint');
    await screen.findByRole('option', { name: 'local (Ollama / qwen)' });
    expect(screen.queryByRole('option', { name: /vectors/ })).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Create Captain' }));
    expect(await screen.findByText(/API-endpoint captains require an inference endpoint/)).toBeInTheDocument();
    fireEvent.change(field, { target: { value: 'mep_2' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create Captain' }));
    await screen.findByRole('heading', { name: 'Ask your first question' });
    expect(api.createCaptain).toHaveBeenCalledWith(expect.objectContaining({ runtime: 'ApiEndpoint', modelEndpointId: 'mep_2', maxConcurrency: 1 }));
  });

  it('leads to the endpoints when there is none yet', async () => {
    api.enumerateModelEndpoints.mockImplementation(() => page([]));
    open([]);
    await toCaptainStep();
    fireEvent.change(screen.getByDisplayValue('Claude Code'), { target: { value: 'ApiEndpoint' } });
    fireEvent.click(await screen.findByRole('button', { name: 'Open inference endpoints' }));
    expect(screen.getByTestId('where')).toHaveTextContent('/configuration');
    expect(onClose).toHaveBeenCalled();
  });

  it('explains a captain that cannot host an executive where it is picked', async () => {
    open([CUSTOM]);
    await toCaptainStep();
    fireEvent.click(screen.getByRole('button', { name: 'Use Existing Idle' }));
    expect(screen.getByText(/Robot runs on Custom/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Use Captain' })).toBeDisabled();
  });

  it('goes on without a repository: registers nothing, asks something that needs none, and Finish ends setup', async () => {
    open([CLAUDE], []);
    await screen.findByText('From zero to your first answer');
    expect(screen.getByText('No repository yet? Choose No Repository Yet there, and add one later.')).toBeInTheDocument();
    await waitFor(() => expect(screen.queryByText('Loading existing Armada resources...')).toBeNull());
    fireEvent.click(screen.getByRole('button', { name: 'Start Setup' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Use Fleet' }));
    expect(await screen.findByText('No repository yet? Choose No Repository Yet: setup goes on, and you can add one later under Vessels.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'No Repository Yet' }));
    await screen.findByRole('heading', { name: 'Choose who answers you' });
    expect(api.createVessel).not.toHaveBeenCalled();
    expect(screen.getByText('No repository for now. You can add one later under Vessels.')).toBeInTheDocument();
    expect(screen.getByText('No repository yet')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Use Captain' }));
    await screen.findByRole('heading', { name: 'Ask your first question' });
    expect(screen.getByText(/It answers your questions, and it asks you before it changes anything/)).toBeInTheDocument();
    expect((screen.getByLabelText('Your question') as HTMLTextAreaElement).value).toContain('I have no repository in Armada yet.');

    vi.useFakeTimers();
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Ask' })); });
    expect(api.createConversation).toHaveBeenCalledWith({ captainId: 'cpt_1' });
    expect(screen.getByText(/Ada is thinking about your question/)).toBeInTheDocument();
    api.enumerateConversationMessages.mockResolvedValue({ hasMore: false, messages: [
      { id: 'cmsg_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'q' },
      { id: 'cmsg_2', sequence: 2, role: 'Assistant', kind: 'Text', contentText: 'Add a vessel first.' },
    ] });
    await act(async () => { await vi.advanceTimersByTimeAsync(2000); });
    vi.useRealTimers();
    expect(screen.getByText('Add a vessel first.')).toBeInTheDocument();
    expect(screen.getByText('Setup is done. You can keep talking, and add a repository under Vessels when you have one.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Prepare Repository' })).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Finish' }));
    expect(localStorage.getItem('armada_setup_completed')).toBe('true');
    expect(onClose).toHaveBeenCalled();
  });

  it('a vessel chosen after No Repository Yet is the one asked about', async () => {
    open([CLAUDE]);
    await screen.findByText('From zero to your first answer');
    await waitFor(() => expect(screen.queryByText('Loading existing Armada resources...')).toBeNull());
    fireEvent.click(screen.getByRole('button', { name: 'Start Setup' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Use Fleet' }));
    fireEvent.click(await screen.findByRole('button', { name: 'No Repository Yet' }));
    await screen.findByRole('heading', { name: 'Choose who answers you' });
    fireEvent.click(screen.getByRole('button', { name: 'Back' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Use Vessel' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Use Captain' }));
    await screen.findByRole('heading', { name: 'Ask your first question' });
    expect((screen.getByLabelText('Your question') as HTMLTextAreaElement).value).toContain('shop');
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Ask' })); });
    expect(api.createConversation).toHaveBeenCalledWith({ vesselId: 'vsl_1', captainId: 'cpt_1' });
  });

  it('closes with Escape at any step and stays on the page', async () => {
    open([CLAUDE]);
    await toCaptainStep();
    fireEvent.keyDown(document, { key: 'Escape' });
    expect(onClose).toHaveBeenCalled();
    expect(screen.getByTestId('where')).toHaveTextContent(/^\/$/);
  });
});
