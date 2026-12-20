import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import MoreLayout from '../app/(app)/(more)/_layout';
import SetupRoute from '../app/(app)/(more)/setup';
import { ServerHub } from '../screens/system/ServerHub';
import { page, renderW4Routes, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());

const api = client as jest.Mocked<typeof client>;

const ROUTES = {
  '(more)/_layout': MoreLayout,
  '(more)/more': () => null,
  '(more)/setup': SetupRoute,
  '(ask)/executives/index': () => null,
  '(ask)/conversations/[conversationId]': () => null,
};



beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.listFleets.mockResolvedValue(page([{ id: 'flt_1', name: 'Main' }]) as never);
  api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'armada', fleetId: 'flt_1', defaultBranch: 'main' }]) as never);
  api.listCaptains.mockResolvedValue(page([{ id: 'cpt_1', name: 'Ada', runtime: 'ClaudeCode', state: 'Idle' }]) as never);
  api.enumerateEmployees.mockResolvedValue(page([{ id: 'emp_1', name: 'Grace', isBuiltIn: true }]) as never);
  api.createConversation.mockResolvedValue({ id: 'cnv_1' } as never);
  api.sendConversationMessage.mockResolvedValue({ messageId: 'cmsg_1', turnId: 'turn_1' } as never);
  api.getConversation.mockResolvedValue({ conversation: { id: 'cnv_1' } } as never);
});

describe('setup wizard', () => {
  async function toQuestion() {
    await waitFor(() => expect(screen.getByTestId('setup-next').props.accessibilityState.disabled).toBe(false));
    await fireEvent.press(screen.getByTestId('setup-next'));
    expect(screen.getByTestId('setup-step-count')).toHaveTextContent('Step 2 of 5');
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-fleet-submit')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-vessel-submit')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-captain-submit')); });
    expect(screen.getByTestId('setup-step-count')).toHaveTextContent('Step 5 of 5');
  }

  it('ends at the executive\'s answer about the vessel', async () => {
    api.enumerateConversationMessages.mockResolvedValue({ hasMore: false, messages: [
      { id: 'cmsg_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'q' },
      { id: 'cmsg_2', sequence: 2, role: 'Assistant', kind: 'Text', contentText: 'It is an orchestrator.' },
    ] } as never);
    const h = await renderW4Routes(ROUTES, '/setup');
    await toQuestion();
    expect(screen.getByTestId('setup-question').props.value).toContain('armada');
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-ask')); });
    expect(api.createConversation).toHaveBeenCalledWith({ vesselId: 'vsl_1', captainId: 'cpt_1' });
    expect(screen.getByTestId('setup-waiting')).toBeTruthy();
    await waitFor(() => expect(screen.getByText('It is an orchestrator.')).toBeTruthy(), { timeout: 4000 });
    expect(api.dispatchMission).not.toHaveBeenCalled();
    await fireEvent.press(screen.getByTestId('setup-open-conversation'));
    await waitFor(() => expect(h.getPathname()).toBe('/conversations/cnv_1'));
  });

  it('says why there is no answer and leads back to the captains', async () => {
    api.sendConversationMessage.mockRejectedValue(new Error('The captain is busy.'));
    await renderW4Routes(ROUTES, '/setup');
    await toQuestion();
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-ask')); });
    expect(screen.getByText(/The captain is busy\./)).toBeTruthy();
    await fireEvent.press(screen.getByTestId('setup-other-captain'));
    expect(screen.getByTestId('setup-step-count')).toHaveTextContent('Step 4 of 5');
  });

  it('asks how many missions should run at once and creates that many CLI captains', async () => {
    api.listCaptains.mockResolvedValue(page([]) as never);
    let n = 0;
    api.createCaptain.mockImplementation(async (body) => ({ ...body, id: `cpt_${++n}`, state: 'Idle' }) as never);
    await renderW4Routes(ROUTES, '/setup');
    await waitFor(() => expect(screen.getByTestId('setup-next').props.accessibilityState.disabled).toBe(false));
    await fireEvent.press(screen.getByTestId('setup-next'));
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-fleet-submit')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-vessel-submit')); });
    await act(async () => { fireEvent.changeText(screen.getByTestId('setup-captain-parallelism'), '3'); });
    expect(screen.getByText(/so 3 captains are created/)).toBeTruthy();
    expect(screen.getByTestId('setup-captain-submit')).toHaveTextContent('Create 3 Captains');
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-captain-submit')); });
    expect(api.createCaptain).toHaveBeenCalledTimes(3);
    expect(api.createCaptain).toHaveBeenNthCalledWith(3, expect.objectContaining({ name: 'Setup Captain 3', maxConcurrency: 1 }));
    expect(screen.getByTestId('setup-step-count')).toHaveTextContent('Step 5 of 5');
  });

  it('creates a captain on the only inference endpoint', async () => {
    api.listCaptains.mockResolvedValue(page([]) as never);
    api.enumerateModelEndpoints.mockResolvedValue(page([{ id: 'mep_1', name: 'local', kind: 'Inference', provider: 'Ollama', model: 'qwen' }]) as never);
    api.createCaptain.mockImplementation(async (body) => ({ ...body, id: 'cpt_1', state: 'Idle' }) as never);
    await renderW4Routes(ROUTES, '/setup');
    await waitFor(() => expect(screen.getByTestId('setup-next').props.accessibilityState.disabled).toBe(false));
    await fireEvent.press(screen.getByTestId('setup-next'));
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-fleet-submit')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-vessel-submit')); });
    await fireEvent.press(screen.getByTestId('setup-captain-runtime'));
    await act(async () => { await fireEvent.press(await screen.findByTestId('setup-captain-runtime-option-ApiEndpoint')); });
    expect(screen.getByTestId('setup-captain-endpoint')).toHaveTextContent(/local/);
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-captain-submit')); });
    expect(api.createCaptain).toHaveBeenCalledWith(expect.objectContaining({ runtime: 'ApiEndpoint', modelEndpointId: 'mep_1' }));
  });

  it('creates a fleet and validates the vessel landing mode', async () => {
    api.listFleets.mockResolvedValue(page([]) as never);
    api.listVessels.mockResolvedValue(page([]) as never);
    api.createFleet.mockResolvedValue({ id: 'flt_9', name: 'Armada Starter Fleet' } as never);
    await renderW4Routes(ROUTES, '/setup');
    await waitFor(() => expect(screen.getByTestId('setup-next').props.accessibilityState.disabled).toBe(false));
    await fireEvent.press(screen.getByTestId('setup-next'));
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-fleet-submit')); });
    expect(api.createFleet).toHaveBeenCalledWith({ name: 'Armada Starter Fleet', description: 'Created from the setup wizard.' });
    await fireEvent.changeText(screen.getByTestId('setup-vessel-name'), 'repo');
    await fireEvent.changeText(screen.getByTestId('setup-vessel-repo'), '/tmp/repo');
    await fireEvent.press(screen.getByTestId('setup-vessel-landing'));
    await waitFor(() => expect(screen.getByTestId('setup-vessel-landing-option-LocalMerge')).toBeTruthy());
    await fireEvent.press(screen.getByTestId('setup-vessel-landing-option-LocalMerge'));
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-vessel-submit')); });
    expect(screen.getByText('Local Merge needs a working directory to merge into.')).toBeTruthy();
    expect(api.createVessel).not.toHaveBeenCalled();
  });

  it('goes on without a repository and asks something that needs none', async () => {
    api.listVessels.mockResolvedValue(page([]) as never);
    api.enumerateConversationMessages.mockResolvedValue({ hasMore: false, messages: [
      { id: 'cmsg_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'q' },
      { id: 'cmsg_2', sequence: 2, role: 'Assistant', kind: 'Text', contentText: 'Add a vessel first.' },
    ] } as never);
    const h = await renderW4Routes(ROUTES, '/setup');
    expect(screen.getByText('No repository yet? Choose No Repository Yet there, and add one later.')).toBeTruthy();
    await waitFor(() => expect(screen.getByTestId('setup-next').props.accessibilityState.disabled).toBe(false));
    await fireEvent.press(screen.getByTestId('setup-next'));
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-fleet-submit')); });
    expect(screen.getByText('No repository yet? Choose No Repository Yet: setup goes on, and you can add one later under Vessels.')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-no-repository')); });
    expect(screen.getByTestId('setup-step-count')).toHaveTextContent('Step 4 of 5');
    expect(api.createVessel).not.toHaveBeenCalled();
    expect(screen.getByText('No repository yet')).toBeTruthy();
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-captain-submit')); });
    expect(screen.getByTestId('setup-question').props.value).toContain('I have no repository in Armada yet.');
    await act(async () => { await fireEvent.press(screen.getByTestId('setup-ask')); });
    expect(api.createConversation).toHaveBeenCalledWith({ captainId: 'cpt_1' });
    expect(screen.getByText('Grace is thinking about your question. The first answer can take a minute or two.')).toBeTruthy();
    await waitFor(() => expect(screen.getByText('Add a vessel first.')).toBeTruthy(), { timeout: 4000 });
    expect(screen.getByText('Setup is done. You can keep talking, and add a repository under Vessels when you have one.')).toBeTruthy();
    expect(screen.queryByText('Prepare Repository')).toBeNull();
    await fireEvent.press(screen.getByTestId('setup-finish'));
    await waitFor(() => expect(h.getPathname()).toBe('/executives'));
  });

  it('Skip Setup opens the executives', async () => {
    const h = await renderW4Routes(ROUTES, '/setup');
    await fireEvent.press(screen.getByTestId('setup-skip'));
    await waitFor(() => expect(h.getPathname()).toBe('/executives'));
  });
});

describe('What Changed', () => {
  const report = { id: 'upg_1', toProductVersion: '2.0.0', completedUtc: '2026-12-01T00:00:00Z', detail: { employees: [], counts: [], findings: [{ kind: 'NameNotResolved', severity: 'Warning', subject: 'Old name', message: 'has no employee', count: 1 }], mismatches: [], dropped: [], clearTextFiles: [] } };
  const routes = { '(more)/_layout': MoreLayout, '(more)/more': () => null, '(more)/server': ServerHub };

  it('shows the report of an upgraded server and marks it seen', async () => {
    api.getUpgradeReport.mockResolvedValue({ report, show: true, restricted: false, harbors: [{ id: 'hbr_1', name: 'Laptop', osPlatform: null }] } as never);
    await renderW4Routes(routes, '/server?tab=what-changed');
    await waitFor(() => expect(screen.getByText('armada login')).toBeTruthy());
    for (const text of ['Harbors to update', 'Laptop', 'Please check', 'Old name']) expect(screen.getByText(text)).toBeTruthy();
    expect(api.markUpgradeReportSeen).toHaveBeenCalledWith('Mobile');
  });

  it('has no tab on a server that was never upgraded', async () => {
    api.getUpgradeReport.mockResolvedValue({ report: null, show: false, restricted: false, harbors: [] } as never);
    api.getDoctor.mockResolvedValue([] as never);
    await renderW4Routes(routes, '/server?tab=diagnostics');
    await waitFor(() => expect(api.getUpgradeReport).toHaveBeenCalled());
    expect(screen.queryByTestId('server-tab-what-changed')).toBeNull();
  });
});
