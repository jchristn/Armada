import { afterEach, describe, expect, it, vi } from 'vitest';
import { screen } from '@testing-library/react';
import { Account } from './Account';
import { renderPage, userSession } from '../test/utils';

describe('Account', () => {
  afterEach(() => vi.unstubAllGlobals());

  it("shows the tenant's A2A address", () => {
    renderPage(<Account />, { session: { session: userSession } });
    expect(screen.getByRole('textbox', { name: 'A2A address' })).toHaveValue('https://admiral.example.com/a2a/ten_1');
    expect(screen.getByRole('button', { name: 'Copy A2A address' })).toBeInTheDocument();
  });

  it('leaves the address out when the session names no tenant', () => {
    renderPage(<Account />, { session: { session: { ...userSession, TenantId: null } } });
    expect(screen.queryByText('Address for other agents')).not.toBeInTheDocument();
  });
});
