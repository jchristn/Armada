import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { LocaleProvider } from '../../context/LocaleContext';
import AccountLanguageField from './AccountLanguageField';

const mocks = vi.hoisted(() => ({ updateUser: vi.fn(), refresh: vi.fn(), auth: { user: null as unknown } }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), updateUser: mocks.updateUser }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ user: mocks.auth.user, refresh: mocks.refresh }) }));

const account = { id: 'usr_1', tenantId: 'ten_1', email: 'a@b.c', firstName: 'Ada', lastName: null, isAdmin: false, isTenantAdmin: true, active: true, locale: 'fr' };

describe('AccountLanguageField', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mocks.auth.user = { tenant: null, user: account };
    mocks.updateUser.mockResolvedValue(account);
    mocks.refresh.mockResolvedValue(undefined);
  });

  it('shows the stored language and saves a new one without changing anything else', async () => {
    render(<LocaleProvider><AccountLanguageField /></LocaleProvider>);
    const select = screen.getByRole('combobox', { name: 'Your language' }) as HTMLSelectElement;
    expect(select.value).toBe('fr');
    fireEvent.change(select, { target: { value: 'de' } });
    await waitFor(() => expect(mocks.refresh).toHaveBeenCalled());
    expect(mocks.updateUser).toHaveBeenCalledWith('usr_1', { email: 'a@b.c', firstName: 'Ada', lastName: null, isAdmin: false, isTenantAdmin: true, active: true, locale: 'de' });
  });

  it('shows a refusal, and nothing for a session without a user', async () => {
    mocks.updateUser.mockRejectedValue(new Error('refused'));
    const view = render(<LocaleProvider><AccountLanguageField /></LocaleProvider>);
    fireEvent.change(screen.getByRole('combobox'), { target: { value: '' } });
    expect((await screen.findByRole('alert')).textContent).toBe('refused');
    view.unmount();
    mocks.auth.user = null;
    const { container } = render(<LocaleProvider><AccountLanguageField /></LocaleProvider>);
    expect(container.querySelector('select')).toBeNull();
  });
});
