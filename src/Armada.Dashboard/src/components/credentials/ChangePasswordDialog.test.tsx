import { fireEvent, render, screen, waitFor } from '@testing-library/react';

const api = vi.hoisted(() => ({ changePassword: vi.fn() }));
const pushToast = vi.hoisted(() => vi.fn());
vi.mock('armada-ai-client', () => ({ ...api, apiErrorMessage: (e: Error) => e.message }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text }) }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));

import ChangePasswordDialog from './ChangePasswordDialog';

describe('ChangePasswordDialog', () => {
  it('refuses a short or mistyped password, shows what the server says, and closes when the password is changed', async () => {
    const onClose = vi.fn();
    render(<ChangePasswordDialog onClose={onClose} />);
    const fill = (label: string, value: string) => fireEvent.change(screen.getByLabelText(label), { target: { value } });
    const save = () => fireEvent.submit(document.getElementById('change-password')!);
    fill('Current password', 'the-old-one'); fill('New password', 'short'); fill('Confirm new password', 'short'); save();
    expect(screen.getByRole('alert')).toHaveTextContent('at least 8 characters');
    fill('New password', 'a-better-one'); save();
    expect(screen.getByRole('alert')).toHaveTextContent('do not match');
    expect(api.changePassword).not.toHaveBeenCalled();
    fill('Confirm new password', 'a-better-one');
    api.changePassword.mockRejectedValueOnce(new Error('CurrentPassword is incorrect')); save();
    expect(await screen.findByText('CurrentPassword is incorrect')).toBeTruthy();
    api.changePassword.mockResolvedValueOnce({}); save();
    await waitFor(() => expect(onClose).toHaveBeenCalled());
    expect(api.changePassword).toHaveBeenLastCalledWith({ CurrentPassword: 'the-old-one', NewPassword: 'a-better-one' });
  });
});
