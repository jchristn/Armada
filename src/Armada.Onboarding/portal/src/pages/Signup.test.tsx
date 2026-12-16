import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Signup } from './Signup';
import { baseConfig, mockFetch, renderPage } from '../test/utils';

function renderSignup(mode: 'Closed' | 'CodeRequired' | 'Open') {
  return renderPage(<Signup />, { route: '/signup', session: { config: { ...baseConfig, SignupMode: mode } } });
}

async function fillForm(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText('First name'), 'Ada');
  await user.type(screen.getByLabelText('Last name'), 'Lovelace');
  await user.type(screen.getByLabelText('Email'), 'ada@acme.example');
  await user.type(screen.getByLabelText('Team or company name'), 'Acme');
  await user.type(screen.getByLabelText('Password'), 'long-enough');
  await user.type(screen.getByLabelText('Confirm password'), 'long-enough');
}

describe('Signup', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('shows a closed message and no form when SignupMode is Closed', () => {
    mockFetch({});
    renderSignup('Closed');
    expect(screen.getByText(/Sign-ups are closed/)).toBeInTheDocument();
    expect(screen.queryByLabelText('Email')).not.toBeInTheDocument();
  });

  it('shows the code field and checks the code on blur when SignupMode is CodeRequired', async () => {
    const calls = mockFetch({ 'POST /codes/check': { body: { Valid: true, PlanName: 'Team' } } });
    renderSignup('CodeRequired');
    const code = screen.getByLabelText('Sign-up code');
    fireEvent.change(code, { target: { value: 'BETA-123' } });
    fireEvent.blur(code);
    expect(await screen.findByText(/Code accepted: Team plan/)).toBeInTheDocument();
    expect(calls[0].body).toEqual({ Code: 'BETA-123' });
  });

  it('reports an invalid code and blocks submit', async () => {
    const user = userEvent.setup();
    const calls = mockFetch({ 'POST /codes/check': { body: { Valid: false, PlanName: null } } });
    renderSignup('CodeRequired');
    await user.type(screen.getByLabelText('Sign-up code'), 'NOPE');
    await fillForm(user);
    expect(await screen.findByText(/not valid or has been used up/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Create account' }));
    expect(calls.some((c) => c.path === '/signup')).toBe(false);
  });

  it('hides the code field when SignupMode is Open and shows the check-email screen with resend after submit', async () => {
    const user = userEvent.setup();
    const calls = mockFetch({
      'POST /signup': { status: 202, body: { Message: 'Verification sent.' } },
      'POST /signup/resend': { status: 202 },
    });
    renderSignup('Open');
    expect(screen.queryByLabelText('Sign-up code')).not.toBeInTheDocument();
    expect(screen.getByText('At least 8 characters.')).toBeInTheDocument();
    await fillForm(user);
    await user.click(screen.getByRole('button', { name: 'Create account' }));

    expect(await screen.findByRole('heading', { name: 'Check your email' })).toBeInTheDocument();
    const signup = calls.find((c) => c.path === '/signup')!;
    expect(signup.body).toEqual({ Email: 'ada@acme.example', FirstName: 'Ada', LastName: 'Lovelace', Password: 'long-enough', TenantName: 'Acme', Code: null });

    await user.click(screen.getByRole('button', { name: 'Send the link again' }));
    await waitFor(() => expect(calls.find((c) => c.path === '/signup/resend')?.body).toEqual({ Email: 'ada@acme.example' }));
    expect(await screen.findByText('We sent another link.')).toBeInTheDocument();
  });

  it('refuses a short password without calling the service', async () => {
    const user = userEvent.setup();
    const calls = mockFetch({});
    renderSignup('Open');
    await user.type(screen.getByLabelText('First name'), 'A');
    await user.type(screen.getByLabelText('Last name'), 'B');
    await user.type(screen.getByLabelText('Email'), 'a@b.co');
    await user.type(screen.getByLabelText('Team or company name'), 'T');
    await user.type(screen.getByLabelText('Password'), 'short');
    await user.type(screen.getByLabelText('Confirm password'), 'short');
    fireEvent.submit(screen.getByRole('button', { name: 'Create account' }).closest('form')!);
    expect(await screen.findByText('Use at least 8 characters.')).toBeInTheDocument();
    expect(calls).toHaveLength(0);
  });
});
