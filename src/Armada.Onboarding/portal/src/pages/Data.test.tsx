import { afterEach, describe, expect, it, vi } from 'vitest';
import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Data } from './Data';
import { mockFetch, renderPage, userSession } from '../test/utils';

const notRequested = { Requested: false, RequestedUtc: null, PurgeAfterUtc: null, Cancelled: false, Completed: false };

describe('Data: delete account', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('keeps the delete button disabled until the tenant name matches and a password is entered', async () => {
    const user = userEvent.setup();
    const refresh = vi.fn(async () => userSession);
    const calls = mockFetch({
      'GET /data/exports': { body: [] },
      'GET /data/deletion': { body: notRequested },
      'POST /data/deletion': { body: { Requested: true, RequestedUtc: '2026-12-15T00:00:00Z', PurgeAfterUtc: '2026-12-29T00:00:00Z', Cancelled: false, Completed: false } },
    });
    renderPage(<Data />, { session: { session: userSession, refresh } });

    const button = await screen.findByRole('button', { name: 'Delete account' });
    expect(screen.getByText(/For 14 days you can cancel/)).toBeInTheDocument();
    expect(button).toBeDisabled();

    await user.type(screen.getByLabelText(/to confirm/), 'acme');
    await user.type(screen.getByLabelText('Your password'), 'pw-12345');
    expect(button).toBeDisabled();

    await user.clear(screen.getByLabelText(/to confirm/));
    await user.type(screen.getByLabelText(/to confirm/), 'Acme');
    expect(button).toBeEnabled();

    await user.click(button);
    expect(await screen.findByTestId('purge-date')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cancel deletion' })).toBeInTheDocument();
    expect(calls.find((c) => c.method === 'POST')!.body).toEqual({ ConfirmTenantName: 'Acme', Password: 'pw-12345' });
    expect(refresh).toHaveBeenCalled();
  });

  it('offers to cancel a pending deletion', async () => {
    const user = userEvent.setup();
    let cancelled = false;
    const calls = mockFetch({
      'GET /data/exports': { body: [] },
      'GET /data/deletion': () => ({ body: cancelled ? { ...notRequested, Requested: true, Cancelled: true } : { Requested: true, RequestedUtc: '2026-12-15T00:00:00Z', PurgeAfterUtc: '2026-12-29T00:00:00Z', Cancelled: false, Completed: false } }),
      'DELETE /data/deletion': () => { cancelled = true; return { status: 204 }; },
    });
    renderPage(<Data />, { session: { session: { ...userSession, AccountState: 'PendingDeletion', Restricted: true } } });
    await user.click(await screen.findByRole('button', { name: 'Cancel deletion' }));
    expect(await screen.findByRole('button', { name: 'Delete account' })).toBeDisabled();
    expect(calls.some((c) => c.method === 'DELETE')).toBe(true);
  });
});
