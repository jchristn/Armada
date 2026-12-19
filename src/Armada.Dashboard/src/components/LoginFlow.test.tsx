import { act, fireEvent, render, screen } from '@testing-library/react';
import { authenticate } from 'armada-ai-client';
import LoginFlow from './LoginFlow';

const login = vi.fn(async () => undefined);
vi.mock('armada-ai-client', () => ({
  ApiError: class ApiError extends Error {},
  authenticate: vi.fn(async () => ({ success: true, token: 'ses_1' })),
  lookupTenants: vi.fn(async () => ({ success: true, totalRecords: 1, tenants: [{ id: 'ten_1', name: 'One' }], objects: [{ id: 'ten_1', name: 'One' }] })),
}));
vi.mock('../lib/tenantLookup', () => ({ lookupAllTenants: async () => [{ id: 'ten_1', name: 'One' }] }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ login }) }));
vi.mock('../context/ThemeContext', () => ({ useTheme: () => ({ darkMode: false, toggleTheme: vi.fn() }) }));
vi.mock('../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text, locale: 'en' }) }));
vi.mock('./shared/LanguageSelector', () => ({ default: () => null }));

describe('LoginFlow', () => {
  beforeEach(() => { vi.clearAllMocks(); });

  it('signs in with a one-time code and says which client it is', async () => {
    const { container } = render(<LoginFlow />);
    fireEvent.click(screen.getByRole('button', { name: 'One-time code' }));
    fireEvent.change(container.querySelector('#code')!, { target: { value: ' code-1 ' } });
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Sign In' })); });
    expect(authenticate).toHaveBeenCalledWith({ code: 'code-1', locale: 'en', client: 'Dashboard' });
    expect(login).toHaveBeenCalledWith('ses_1');
  });

  it('signs in with a password and shows no default one', async () => {
    const { container } = render(<LoginFlow />);
    expect(container.textContent).not.toMatch(/default credentials/i);
    expect((container.querySelector('#email') as HTMLInputElement).value).toBe('');
    fireEvent.change(container.querySelector('#email')!, { target: { value: 'a@x.com' } });
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Continue' })); });
    fireEvent.change(container.querySelector('#password')!, { target: { value: 'secret' } });
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Sign In' })); });
    expect(authenticate).toHaveBeenCalledWith({ email: 'a@x.com', password: 'secret', tenantId: 'ten_1', locale: 'en', client: 'Dashboard' });
  });

  it('says that the account is closed, and where to put it right, instead of blaming the password', async () => {
    vi.mocked(authenticate).mockResolvedValueOnce({ success: false, accountState: 'PendingDeletion', stateReason: 'Deletion requested', portalUrl: 'https://accounts.example.com' } as never);
    const { container } = render(<LoginFlow />);
    fireEvent.change(container.querySelector('#email')!, { target: { value: 'a@x.com' } });
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Continue' })); });
    fireEvent.change(container.querySelector('#password')!, { target: { value: 'secret' } });
    await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Sign In' })); });
    expect(screen.getByRole('alert')).toHaveTextContent('This account is scheduled for deletion');
    expect(screen.getByRole('link', { name: 'Manage account data' })).toHaveAttribute('href', 'https://accounts.example.com/data');
    expect(container.textContent).not.toContain('The email or password is not right');
    expect(login).not.toHaveBeenCalled();
  });
});
