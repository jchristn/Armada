import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import { ExecutiveCreateScreen } from '../screens/executives/ExecutiveCreateScreen';
import { order } from '../test/executiveFixtures';
import { page, renderW4Routes, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());
const api = client as jest.Mocked<typeof client>;

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  for (const list of [api.listCaptains, api.listUsers, api.listFleets, api.listVessels]) (list as jest.Mock).mockImplementation(async () => page([]));
  api.listExecutiveTemplates.mockResolvedValue({ templates: [{ id: 'Watcher', title: 'Watcher', description: 'Looks at one thing.', promptTemplateName: 'x', standingOrder: order().definition }] });
  api.createExecutive.mockResolvedValue({ id: 'emp_9', name: 'Nora' } as never);
});

it('shows the standing order of the template, and starts it only when the person says so', async () => {
  await renderW4Routes({ 'executives/new': ExecutiveCreateScreen, '[...after]': () => null }, '/executives/new');
  expect(screen.getByTestId('executive-order')).toHaveTextContent(/It works only when somebody talks to it/);
  await waitFor(() => expect(api.listExecutiveTemplates).toHaveBeenCalled());
  await fireEvent.press(screen.getByTestId('executive-template'));
  await fireEvent.press(await screen.findByTestId('executive-template-option-Watcher'));
  expect(screen.getByTestId('executive-order')).toHaveTextContent(/Keep the nightly build green.*Every 30 minutes to 4 hours/);
  expect(screen.getByTestId('executive-order')).toHaveTextContent(/wakes nobody until you start it/);
  await act(async () => { await fireEvent(screen.getByTestId('executive-order-start'), 'valueChange', true); });
  await fireEvent.changeText(screen.getByTestId('executive-name'), 'Nora');
  await fireEvent.press(screen.getByTestId('executive-create-submit'));
  await waitFor(() => expect(api.createExecutive).toHaveBeenCalledWith(expect.objectContaining({ template: 'Watcher', startStandingOrder: true, standingOrder: expect.objectContaining({ title: 'Keep the nightly build green', minIntervalMinutes: 30 }) })));
});
