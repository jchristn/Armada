import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor } from '@testing-library/react';
import { accountBanner } from './banner';
import { AccountBanner } from '../components/AccountBanner';
import { baseConfig, mockFetch, renderPage, userSession } from '../test/utils';

describe('accountBanner', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('shows nothing for an active, paid-up account, staff, or signed-out visitors', () => {
    expect(accountBanner(userSession, baseConfig)).toBeNull();
    expect(accountBanner({ ...userSession, IsStaff: true, AccountState: 'Suspended' }, baseConfig)).toBeNull();
    expect(accountBanner({ SignedIn: false, IsStaff: false, CsrfToken: '' }, baseConfig)).toBeNull();
  });

  it('warns about a past-due payment and links admins to payment methods', () => {
    const admin = accountBanner({ ...userSession, SubscriptionStatus: 'PastDue' }, baseConfig)!;
    expect(admin.kind).toBe('pastDue');
    expect(admin.links[0].to).toBe('/billing/payment-methods');
    const user = accountBanner({ ...userSession, IsTenantAdmin: false, SubscriptionStatus: 'PastDue' }, baseConfig)!;
    expect(user.links[0].to).toBe('/subscription');
  });

  it('shows suspension with its reason, linking to subscription and payment methods', () => {
    const info = accountBanner({ ...userSession, AccountState: 'Suspended', StateReason: 'Payment overdue', SubscriptionStatus: 'PastDue' }, baseConfig)!;
    expect(info.kind).toBe('suspended');
    expect(info.title).toBe('Your account is suspended.');
    expect(info.detail).toBe('Reason: Payment overdue');
    expect(info.links.map((l) => l.to)).toEqual(['/subscription', '/billing/payment-methods']);
  });

  it('shows pending deletion with a cancel link for admins only', () => {
    expect(accountBanner({ ...userSession, AccountState: 'PendingDeletion' }, baseConfig)!.links).toEqual([{ to: '/data', label: 'Cancel deletion' }]);
    expect(accountBanner({ ...userSession, IsTenantAdmin: false, AccountState: 'PendingDeletion' }, baseConfig)!.links).toEqual([]);
  });

  it('offers a new sign-in when the account is active again but the session is still limited', async () => {
    const calls = mockFetch({ 'POST /session/logout': { status: 204 } });
    const clearSession = vi.fn();
    renderPage(<AccountBanner />, { session: { session: { ...userSession, AccountState: 'Active', Restricted: true }, clearSession } });
    expect(screen.getByText('Your account is active again.')).toBeInTheDocument();
    expect(screen.queryByText(/Until then only/)).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Sign in again' }));
    await waitFor(() => expect(clearSession).toHaveBeenCalled());
    expect(calls.map((c) => c.path)).toContain('/session/logout');
  });

  it('renders the purge date for a pending deletion', async () => {
    mockFetch({ 'GET /data/deletion': { body: { Requested: true, RequestedUtc: '2026-12-15T00:00:00Z', PurgeAfterUtc: '2026-12-29T12:00:00Z', Cancelled: false, Completed: false } } });
    renderPage(<AccountBanner />, { session: { session: { ...userSession, AccountState: 'PendingDeletion', Restricted: true } } });
    expect(await screen.findByText(/purged after/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Cancel deletion' })).toHaveAttribute('href', '/data');
    expect(screen.getByText(/only subscription, billing, data and support pages/)).toBeInTheDocument();
  });

  it('names only the pages a restricted user who is no admin can open', () => {
    renderPage(<AccountBanner />, { session: { session: { ...userSession, IsTenantAdmin: false, AccountState: 'Suspended', Restricted: true } } });
    expect(screen.getByText(/only subscription and support pages/)).toBeInTheDocument();
    expect(screen.queryByText(/billing, data/)).toBeNull();
  });
});
