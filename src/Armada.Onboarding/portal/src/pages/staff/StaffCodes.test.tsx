import { afterEach, describe, expect, it, vi } from 'vitest';
import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { StaffCodes } from './StaffCodes';
import { mockFetch, renderPage, userSession } from '../../test/utils';

describe('StaffCodes', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('shows a new code once, then hides it after confirmation', async () => {
    const user = userEvent.setup();
    let created = false;
    const calls = mockFetch({
      'GET /plans': { body: [{ Name: 'Team', DisplayName: 'Team', Description: null, MonthlyPriceCents: 0, Currency: 'usd', Entitlements: null, Public: true }] },
      'GET /staff/codes': () => ({
        body: created
          ? [{ Id: 'sc_1', Label: 'Beta', PlanName: 'Team', MaxUses: 5, Uses: 0, ExpiresUtc: null, Active: true, CreatedUtc: '2026-12-15T00:00:00Z', CreatedBy: 'staff@armada' }]
          : [],
      }),
      'POST /staff/codes': () => {
        created = true;
        return { body: { Id: 'sc_1', Label: 'Beta', PlanName: 'Team', MaxUses: 5, Uses: 0, ExpiresUtc: null, Active: true, CreatedUtc: '2026-12-15T00:00:00Z', CreatedBy: 'staff@armada', Code: 'ARM-SECRET-42' } };
      },
    });
    renderPage(<StaffCodes />, { session: { session: { ...userSession, IsStaff: true } } });

    await user.type(await screen.findByLabelText('Label'), 'Beta');
    await screen.findByRole('option', { name: 'Team' });
    await user.selectOptions(screen.getByLabelText('Plan'), 'Team');
    await user.clear(screen.getByLabelText('Maximum uses'));
    await user.type(screen.getByLabelText('Maximum uses'), '5');
    await user.click(screen.getByRole('button', { name: 'Create code' }));

    expect(await screen.findByDisplayValue('ARM-SECRET-42')).toBeInTheDocument();
    expect(screen.getByText(/You will not see this again/)).toBeInTheDocument();
    expect(calls.find((c) => c.method === 'POST')!.body).toEqual({ Label: 'Beta', PlanName: 'Team', MaxUses: 5, ExpiresUtc: null });
    expect(await screen.findByRole('cell', { name: 'Beta' })).toBeInTheDocument();
    expect(screen.queryAllByText('ARM-SECRET-42')).toHaveLength(0);

    await user.click(screen.getByRole('button', { name: 'I have copied it' }));
    expect(screen.queryByDisplayValue('ARM-SECRET-42')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Create code' })).toBeInTheDocument();
  });
});
