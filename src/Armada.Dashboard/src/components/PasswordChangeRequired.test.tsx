import { fireEvent, render, screen } from '@testing-library/react';
import { AuthProvider, useAuth } from '../context/AuthContext';
import ProtectedRoute from './ProtectedRoute';
import { changePassword, signOut, whoami } from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';

vi.mock('armada-ai-client', () => ({
  whoami: vi.fn(),
  setAuthToken: vi.fn(),
  setOnUnauthorized: vi.fn(),
  changePassword: vi.fn(),
  signOut: vi.fn(async () => undefined),
  apiErrorMessage: (_: unknown, fallback: string) => fallback,
}));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('./LoginFlow', () => ({ default: function Login() { const { login } = useAuth(); return <button onClick={() => void login('tok', 'made-by-armada')}>login</button>; } }));

function renderProtected() {
  return render(
    <AuthProvider>
      <ProtectedRoute><div>dashboard content</div></ProtectedRoute>
    </AuthProvider>,
  );
}

describe('PasswordChangeRequired', () => {
  const me = { tenant: null, user: { id: 'usr_admin', email: 'admin@armada', isAdmin: true } };

  beforeEach(() => {
    localStorage.clear();
    localStorage.setItem('armada_session_token', 'tok_session');
    vi.mocked(whoami).mockResolvedValue({ ...me, passwordChangeRequired: true } as never);
  });

  it('sets the first password without asking for a current one, and cannot be skipped', async () => {
    renderProtected();
    expect(await screen.findByRole('heading', { name: 'Choose a password' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /skip/i })).not.toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('New password'), { target: { value: 'a-long-one' } });
    fireEvent.change(screen.getByLabelText('Confirm new password'), { target: { value: 'a-long-one' } });
    vi.mocked(whoami).mockResolvedValue({ ...me, passwordChangeRequired: false } as never);
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByText('dashboard content')).toBeInTheDocument();
    expect(changePassword).toHaveBeenCalledWith({ NewPassword: 'a-long-one' });
  });

  it('offers another password after the first sign-in with a generated one, which may stay', async () => {
    localStorage.clear();
    vi.mocked(whoami).mockResolvedValue({ ...me, passwordChangeRequired: false } as never);
    const { unmount } = renderProtected();
    fireEvent.click(await screen.findByRole('button', { name: 'login' }));
    fireEvent.change(await screen.findByLabelText('New password'), { target: { value: 'a-long-one' } });
    fireEvent.change(screen.getByLabelText('Confirm new password'), { target: { value: 'a-long-one' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByText('dashboard content')).toBeInTheDocument();
    expect(changePassword).toHaveBeenLastCalledWith({ CurrentPassword: 'made-by-armada', NewPassword: 'a-long-one' });
    unmount();

    localStorage.clear();
    renderProtected();
    fireEvent.click(await screen.findByRole('button', { name: 'login' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Keep the password I used' }));
    expect(await screen.findByText('dashboard content')).toBeInTheDocument();
  });

  it('ends the session on the Admiral when the person signs out', async () => {
    renderProtected();
    fireEvent.click(await screen.findByRole('button', { name: 'Sign out' }));
    expect(signOut).toHaveBeenCalled();
    expect(localStorage.getItem('armada_session_token')).toBeNull();
  });
});
