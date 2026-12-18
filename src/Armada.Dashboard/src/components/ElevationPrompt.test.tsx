import { act, fireEvent, render, screen } from '@testing-library/react';
import { configureClient, type ElevationAnswer } from 'armada-ai-client';
import ElevationPrompt from './ElevationPrompt';

vi.mock('armada-ai-client', () => ({ configureClient: vi.fn(), ELEVATION_REQUIRED_CODE: 'ElevationRequired', PERSON_ONLY_CODE: 'PersonOnly' }));
vi.mock('../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text }) }));

describe('ElevationPrompt', () => {
  it('asks, hands over the password, forgets it, and says why it asks again', async () => {
    render(<ElevationPrompt />);
    const { askPassword, refusalMessage } = vi.mocked(configureClient).mock.calls[0][0];
    let first: Promise<ElevationAnswer | null> | undefined;
    act(() => { first = askPassword!(null); });
    fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'secret' } });
    fireEvent.click(screen.getByRole('button', { name: 'Continue' }));
    expect(await first).toBe('secret');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

    let second: Promise<ElevationAnswer | null> | undefined;
    act(() => { second = askPassword!('wrong'); });
    expect(screen.getByRole('alert')).toHaveTextContent('The password is not right.');
    expect(screen.getByLabelText('Password')).toHaveValue('');
    fireEvent.click(screen.getByRole('button', { name: 'Cancel' }));
    expect(await second).toBeNull();
    expect(refusalMessage!('PersonOnly')).toMatch(/Sign in/);
    expect(refusalMessage!('Other')).toBeNull();
  });
});
