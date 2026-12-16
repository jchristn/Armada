import { afterEach, describe, expect, it, vi } from 'vitest';
import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Login } from './Login';
import { mockFetch, renderPage, userSession } from '../test/utils';

describe('Login', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('shows a tenant picker on 409 and signs in to the chosen tenant', async () => {
    const user = userEvent.setup();
    const setSession = vi.fn();
    const calls = mockFetch({
      'POST /session/login': (call) => {
        const body = call.body as { TenantId: string | null };
        return body.TenantId
          ? { body: { ...userSession, TenantId: body.TenantId } }
          : { status: 409, body: { Error: 'Conflict', Tenants: [{ Id: 'ten_a', Name: 'Acme' }, { Id: 'ten_b', Name: 'Globex' }] } };
      },
    });
    renderPage(<Login />, { route: '/login?next=/credentials', path: '/login', session: { setSession } });

    await user.type(screen.getByLabelText('Email'), 'ada@acme.example');
    await user.type(screen.getByLabelText('Password'), 'secret-pw');
    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    expect(await screen.findByText(/belongs to more than one account/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Sign in' }));
    expect(screen.getByText('Choose an account.')).toBeInTheDocument();

    await user.click(screen.getByLabelText('Globex'));
    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    expect(await screen.findByTestId('elsewhere')).toBeInTheDocument();
    expect(calls).toHaveLength(2);
    expect(calls[1].body).toEqual({ Email: 'ada@acme.example', Password: 'secret-pw', TenantId: 'ten_b' });
    expect(setSession).toHaveBeenCalledWith(expect.objectContaining({ TenantId: 'ten_b' }));
  });

  it('shows the server message on a wrong password', async () => {
    const user = userEvent.setup();
    mockFetch({ 'POST /session/login': { status: 401, body: { Error: 'Unauthorized', Message: 'The email or password is wrong.' } } });
    renderPage(<Login />, { route: '/login' });
    await user.type(screen.getByLabelText('Email'), 'a@b.co');
    await user.type(screen.getByLabelText('Password'), 'nope-nope');
    await user.click(screen.getByRole('button', { name: 'Sign in' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The email or password is wrong.');
  });
});
