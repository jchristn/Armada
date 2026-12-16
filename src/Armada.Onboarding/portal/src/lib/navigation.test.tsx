import { afterEach, describe, expect, it, vi } from 'vitest';
import { screen, within } from '@testing-library/react';
import { navItemsFor } from './navigation';
import { PortalLayout } from '../components/PortalLayout';
import { baseConfig, mockFetch, renderPage, userSession } from '../test/utils';

const paths = (s: typeof userSession, c = baseConfig) => navItemsFor(s, c).map((i) => i.to);

describe('navigation', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('shows admin items to tenant admins only', () => {
    expect(paths(userSession)).toContain('/users');
    expect(paths(userSession)).toContain('/data');
    const user = paths({ ...userSession, IsTenantAdmin: false });
    expect(user).not.toContain('/users');
    expect(user).not.toContain('/data');
    expect(user).not.toContain('/billing/payment-methods');
    expect(user).toContain('/credentials');
  });

  it('hides billing pages when billing is not enabled', () => {
    expect(paths(userSession, { ...baseConfig, BillingEnabled: false })).not.toContain('/billing/history');
  });

  it('hides pages that would return 403 while restricted and keeps Downloads, billing, data and support', () => {
    const restricted = paths({ ...userSession, AccountState: 'Suspended', Restricted: true });
    expect(restricted).not.toContain('/users');
    expect(restricted).not.toContain('/credentials');
    for (const kept of ['/downloads', '/subscription', '/billing/payment-methods', '/billing/history', '/data', '/support', '/account']) {
      expect(restricted).toContain(kept);
    }
  });

  it('shows staff navigation to staff', () => {
    expect(paths({ ...userSession, IsStaff: true })).toEqual(['/staff/codes', '/staff/accounts', '/staff/support', '/staff/audit', '/downloads']);
  });

  it('renders the restricted navigation and banner in the layout', () => {
    mockFetch({});
    renderPage(<PortalLayout />, { session: { session: { ...userSession, AccountState: 'Suspended', Restricted: true } } });
    const nav = screen.getByRole('navigation', { name: 'Portal' });
    expect(within(nav).getByRole('link', { name: 'Downloads' })).toBeInTheDocument();
    expect(within(nav).queryByRole('link', { name: 'Users' })).not.toBeInTheDocument();
    expect(within(nav).queryByRole('link', { name: 'Credentials' })).not.toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent('Your account is suspended.');
  });
});
