import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, screen } from '@testing-library/react';
import { Subscription } from './Subscription';
import { StaffAccount } from './staff/StaffAccount';
import { mockFetch, renderPage, userSession } from '../test/utils';

const usage = {
  Users: 2, Captains: 3, Harbors: 1, HarborsConnected: 1, Vessels: 4, Employees: 12, Executives: 2, Fleets: 1, MissionsTotal: 90, MissionsInRange: 30, VoyagesTotal: 9, VoyagesInRange: 3,
  InputTokensInRange: 1000, OutputTokensInRange: 200, ArtifactStorageBytes: 1024, ScratchStorageBytes: 0, WakesInRange: 1204, A2ATasksInRange: 37,
};
const entitlements = { MaxEmployees: 20, MaxExecutives: 3, MaxWakesPerDay: 200, MaxPeerTasksPerHour: null, MaxArtifactStorageBytes: 2048 };
const subscription = { PlanName: 'Free', Status: 'Active', CurrentPeriodEndUtc: null, CancelAtPeriodEnd: false, Entitlements: entitlements, Usage: usage };

function rowOf(label: string): string | null | undefined {
  return screen.getByText(label).nextElementSibling?.textContent;
}

describe('Usage against entitlements', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('shows a customer employees, executives, wakes, A2A tasks and storage', async () => {
    mockFetch({ 'GET /subscription': { body: subscription }, 'GET /plans': { body: [] } });
    renderPage(<Subscription />, { session: { session: userSession } });
    expect(await screen.findByText('12 of 20')).toBeInTheDocument();
    expect(screen.getByText('2 of 3')).toBeInTheDocument();
    expect(screen.getByText('1.0 KB of 2.0 KB')).toBeInTheDocument();
    expect(rowOf('Wakes, last 30 days')).toBe('1,204 (limit 200 a day)');
    expect(rowOf('Tasks with other agents (A2A), last 30 days')).toBe('37 (no limit)');
  });

  it('does not call work unused when the Admiral did not answer', async () => {
    mockFetch({ 'GET /subscription': { body: { ...subscription, Usage: null } }, 'GET /plans': { body: [] } });
    renderPage(<Subscription />, { session: { session: userSession } });
    await screen.findByText('Usage and limits');
    expect(rowOf('Wakes, last 30 days')).toBe('Not known (limit 200 a day)');
  });

  it('names both ways out of cancelling, and the free plan beside it', async () => {
    const plan = { Description: null, Currency: 'usd', Public: true, Entitlements: null };
    mockFetch({
      'GET /subscription': { body: { ...subscription, PlanName: 'Team', CurrentPeriodEndUtc: '2027-01-18T00:00:00Z' } },
      'GET /plans': { body: [{ ...plan, Name: 'Free', DisplayName: 'Free', MonthlyPriceCents: 0 }, { ...plan, Name: 'Team', DisplayName: 'Team', MonthlyPriceCents: 4900 }] },
    });
    renderPage(<Subscription />, { session: { session: { ...userSession, IsTenantAdmin: true } } });
    fireEvent.click(await screen.findByRole('button', { name: 'Cancel subscription' }));
    const dialog = screen.getByRole('alertdialog');
    expect([...dialog.querySelectorAll('button')].map((b) => b.textContent)).toEqual(['Keep subscription', 'Cancel subscription']);
    expect(dialog).toHaveTextContent('switch to the free plan below');
    fireEvent.click(screen.getByRole('button', { name: 'Keep subscription' }));
    fireEvent.click(screen.getByRole('button', { name: 'Switch to Free' }));
    expect(screen.getByRole('alertdialog')).toHaveTextContent('This plan costs nothing.');
  });

  it('shows staff the same of an account', async () => {
    mockFetch({
      'GET /staff/accounts/acc_1': { body: { Id: 'acc_1', TenantName: 'Acme', TenantId: 'ten_1', State: 'Active', PlanName: 'Free', Subscription: subscription, Usage: usage, AuditEntries: [] } },
      'GET /plans': { body: [] },
    });
    renderPage(<StaffAccount />, { route: '/staff/accounts/acc_1', path: '/staff/accounts/:id' });
    expect(await screen.findByText('12 of 20')).toBeInTheDocument();
    expect(rowOf('Wakes, last 30 days')).toBe('1,204 (limit 200 a day)');
  });
});
