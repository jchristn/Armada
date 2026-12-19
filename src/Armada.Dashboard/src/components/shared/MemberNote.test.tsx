import { render, screen, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { MemberContext } from '../../context/MemberContext';
import ActionMenu from './ActionMenu';
import AdminOnly from './AdminOnly';
import MemberNote from './MemberNote';

vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text }) }));

function show(member: boolean, path = '/missions') {
  return render(
    <MemoryRouter>
      <MemberContext.Provider value={member}>
        <MemberNote path={path} />
        <AdminOnly><button>+ Mission</button></AdminOnly>
        <ActionMenu id="m" items={[{ label: 'View Log', onClick: () => {} }, { label: 'Purge', adminOnly: true, onClick: () => {} }]} />
      </MemberContext.Provider>
    </MemoryRouter>,
  );
}

describe('what a person without administrator rights is offered', () => {
  it('a member gets a reason and an executive in place of the buttons the server refuses', () => {
    show(true);
    expect(screen.getByRole('note')).toHaveTextContent('You see only what is yours here.');
    expect(screen.getByRole('link', { name: 'Ask an executive' })).toHaveAttribute('href', '/executives');
    expect(screen.queryByText('+ Mission')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Actions' }));
    expect(screen.getByText('View Log')).toBeTruthy();
    expect(screen.queryByText('Purge')).toBeNull();
  });

  it('an administrator gets the buttons and no note, and a member no note on pages that show everybody the same', () => {
    const admin = show(false);
    expect(screen.queryByRole('note')).toBeNull();
    expect(screen.getByText('+ Mission')).toBeTruthy();
    admin.unmount();
    show(true, '/organization');
    expect(screen.queryByRole('note')).toBeNull();
  });
});
