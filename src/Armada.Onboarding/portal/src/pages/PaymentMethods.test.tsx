import { afterEach, expect, it, vi } from 'vitest';
import { fireEvent, screen, within } from '@testing-library/react';
import { PaymentMethods } from './PaymentMethods';
import { mockFetch, renderPage, userSession } from '../test/utils';

afterEach(() => vi.unstubAllGlobals());

it('says that a card was removed', async () => {
  const card = { Id: 'pm_1', Brand: 'visa', Last4: '4242', ExpMonth: 12, ExpYear: 2030, IsDefault: true };
  let cards = [card];
  mockFetch({
    'GET /payment-methods': () => ({ body: cards }),
    'DELETE /payment-methods/pm_1': () => { cards = []; return { status: 204 }; },
  });
  renderPage(<PaymentMethods />, { session: { session: { ...userSession, IsTenantAdmin: true } } });
  fireEvent.click(await screen.findByRole('button', { name: 'Remove' }));
  fireEvent.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Remove' }));
  expect(await screen.findByText('Card removed.')).toBeInTheDocument();
  expect(await screen.findByText('No cards yet.')).toBeInTheDocument();
});
