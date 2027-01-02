import { act, fireEvent, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { configureClient, type ElevationAnswer, type PasswordFailure } from 'armada-ai-client';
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

  function ask(failure: PasswordFailure | null) {
    const { askPassword } = vi.mocked(configureClient).mock.lastCall![0];
    let answer: Promise<ElevationAnswer | null> | undefined;
    act(() => { answer = askPassword!(failure); });
    return answer!;
  }

  it('has the shared form layout, with Cancel and Continue in the footer and the focus in the field', () => {
    render(<ElevationPrompt />);
    void ask(null);
    const dialog = screen.getByRole('dialog', { name: 'Enter your password again' });
    const field = screen.getByLabelText('Password');
    expect(dialog).toHaveClass('elevation-prompt');
    expect(dialog.parentElement).toHaveStyle({ zIndex: '12000' });
    expect(field).toHaveFocus();
    expect(field).toHaveAttribute('autocomplete', 'current-password');
    expect(field.closest('label')).toHaveClass('form-field');
    expect(field.closest('form')).toHaveClass('form-stack');
    const footer = dialog.querySelector<HTMLElement>('.dialog-shell-footer')!;
    expect(within(footer).getAllByRole('button').map((button) => button.textContent)).toEqual(['Cancel', 'Continue']);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it.each(['Enter', 'the footer button'])('submits with %s, and the event does not reach a form around it', async (way) => {
    const user = userEvent.setup();
    const outerSubmit = vi.fn();
    render(<div onSubmit={outerSubmit}><ElevationPrompt /></div>);
    const answer = ask(null);
    await user.type(screen.getByLabelText('Password'), way === 'Enter' ? 'secret{Enter}' : 'secret');
    if (way !== 'Enter') await user.click(screen.getByRole('button', { name: 'Continue' }));
    expect(await answer).toBe('secret');
    expect(outerSubmit).not.toHaveBeenCalled();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it.each(['Cancel', 'Close'])('answers null with %s, and stays open on a click on the backdrop', async (name) => {
    render(<ElevationPrompt />);
    const answer = ask(null);
    fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'secret' } });
    fireEvent.click(screen.getByRole('dialog').parentElement!);
    expect(screen.getByRole('dialog')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name }));
    expect(await answer).toBeNull();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it.each([
    ['wrong', 'The password is not right.'],
    ['locked', 'Too many failed sign-in attempts. Wait a few minutes and try again.'],
  ] as const)('warns above the field when the password was %s', (failure, text) => {
    render(<ElevationPrompt />);
    void ask(failure);
    const warning = screen.getByRole('alert');
    expect(warning).toHaveTextContent(text);
    expect(warning).toHaveClass('alert', 'alert-warning');
    expect(warning.nextElementSibling).toContainElement(screen.getByLabelText('Password'));
  });
});
