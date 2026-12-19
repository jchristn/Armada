import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';

const api = vi.hoisted(() => ({ enumerateExecutives: vi.fn(), getExecutive: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1' } }, isAdmin: false, isTenantAdmin: false }) }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('./AskArmada', () => ({ default: ({ executiveId, onUnknownExecutive }: { executiveId: string | null; onUnknownExecutive: () => void }) => <div>conversations of {executiveId ?? 'nobody'}<button onClick={onUnknownExecutive}>unreadable</button></div> }));
vi.mock('../components/executives/ExecutiveDesk', () => ({ default: ({ executive }: { executive: { name: string } }) => <div>desk of {executive.name}</div> }));
vi.mock('../components/executives/ExecutiveMembers', () => ({ default: ({ executive }: { executive: { name: string } }) => <div>members of {executive.name}</div> }));
vi.mock('../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc }) };
});

import Executives from './Executives';

const ARMADA = { id: 'emp_a', name: 'Armada', title: null, isBuiltIn: true };
const CFO = { id: 'emp_c', name: 'Cora', title: 'Finance', isBuiltIn: false };

function Where() {
  const location = useLocation();
  return <output data-testid="where">{location.pathname + location.search}</output>;
}

const open = (path: string) => render(
  <MemoryRouter initialEntries={[path]}>
    <Routes>
      {['/executives', '/executives/:executiveId', '/conversations/:conversationId'].map((route) => <Route key={route} path={route} element={<Executives />} />)}
    </Routes>
    <Where />
  </MemoryRouter>,
);

describe('Executives', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    api.enumerateExecutives.mockResolvedValue({ objects: [CFO, ARMADA], totalRecords: 2, totalPages: 1 });
  });

  it('opens the built-in executive first and keeps the query', async () => {
    open('/executives?prompt=hello');
    expect(await screen.findByText('conversations of emp_a')).toBeInTheDocument();
    expect(screen.getByTestId('where')).toHaveTextContent('/executives/emp_a?prompt=hello');
  });

  it('opens the executive the person opened last', async () => {
    localStorage.setItem('armada_last_executive:usr_1', 'emp_c');
    open('/executives');
    expect(await screen.findByText('conversations of emp_c')).toBeInTheDocument();
  });

  it('switches executive and tab, keeping the tab', async () => {
    open('/executives/emp_a?tab=desk');
    expect(await screen.findByText('desk of Armada')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Desk' })).toHaveAttribute('aria-current', 'page');
    await userEvent.selectOptions(screen.getByLabelText('Executive'), 'emp_c');
    expect(await screen.findByText('desk of Cora')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('link', { name: 'Members' }));
    expect(await screen.findByText('members of Cora')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open employee page' })).toHaveAttribute('href', '/employees/emp_c');
  });

  it('shows the usual conversations when the open one cannot be read', async () => {
    open('/conversations/ath_gone');
    expect(await screen.findByText('conversations of nobody')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'unreadable' }));
    expect(await screen.findByText('conversations of emp_a')).toBeInTheDocument();
  });

  it('says what went wrong instead of loading forever, and tries again', async () => {
    api.getExecutive.mockRejectedValueOnce(new Error('')).mockResolvedValue({ ...CFO, id: 'emp_old', name: 'Olga' });
    open('/executives/emp_old?tab=desk');
    expect(await screen.findByRole('alert')).toBeInTheDocument();
    expect(screen.queryByText('Loading...')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByText('desk of Olga')).toBeInTheDocument();
  });

  it('says so when the executive does not exist', async () => {
    const { ApiError } = await import('armada-ai-client');
    api.getExecutive.mockRejectedValue(new ApiError('gone', 404, null));
    open('/executives/emp_x');
    expect(await screen.findByText('Executive not found.')).toBeInTheDocument();
  });

  it('offers to create one when there are none', async () => {
    api.enumerateExecutives.mockResolvedValue({ objects: [], totalRecords: 0, totalPages: 0 });
    open('/executives');
    expect(await screen.findByText('No executives yet')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/executives'));
  });
});
