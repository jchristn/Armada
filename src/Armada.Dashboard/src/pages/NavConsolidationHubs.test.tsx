import type { ReactElement } from 'react';
import { render, screen, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import DispatchHub from './DispatchHub';
import Activity from './Activity';
import ServerHub from './ServerHub';
import MissionsHub from './MissionsHub';
import { translateTemplate } from '../i18n/runtime';

const localeValue = { t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params) };
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const authValue = { isAdmin: true, isTenantAdmin: false };
vi.mock('../context/AuthContext', () => ({ useAuth: () => authValue }));

vi.mock('./Dispatch', () => ({ default: () => <div>dispatch panel</div> }));
vi.mock('./Objectives', () => ({ default: () => <div>backlog panel</div> }));
vi.mock('./History', () => ({ default: () => <div>history panel</div> }));
vi.mock('./RequestHistory', () => ({ default: () => <div>requests panel</div> }));
vi.mock('./Events', () => ({ default: () => <div>events panel</div> }));
vi.mock('./TokenUsage', () => ({ default: () => <div>tokens panel</div> }));
vi.mock('./Missions', () => ({ default: () => <div>missions panel</div> }));
vi.mock('./Voyages', () => ({ default: () => <div>voyages panel</div> }));
vi.mock('./MergeQueue', () => ({ default: () => <div>merge queue panel</div> }));
vi.mock('./BlackBox', () => ({ default: () => <div>black box panel</div> }));
vi.mock('./Server', () => ({ default: () => <div>server panel</div> }));
vi.mock('./Storage', () => ({ default: () => <div>storage panel</div> }));
vi.mock('./CliPermissions', () => ({ default: () => <div>cli permissions panel</div> }));
vi.mock('./Doctor', () => ({ default: () => <div>diagnostics panel</div> }));
vi.mock('./admin/Tenants', () => ({ default: () => <div>tenants panel</div> }));
vi.mock('./admin/Users', () => ({ default: () => <div>users panel</div> }));
vi.mock('./admin/Credentials', () => ({ default: () => <div>credentials panel</div> }));
vi.mock('./NotificationSettings', () => ({ default: () => <div>notifications panel</div> }));
vi.mock('./Guards', () => ({ default: () => <div>guards panel</div> }));

function renderAt(path: string, node: ReactElement) {
  return render(<MemoryRouter initialEntries={[path]}>{node}</MemoryRouter>);
}

function tabNames(label: string): string[] {
  return within(screen.getByRole('tablist', { name: label })).getAllByRole('tab').map((tab) => tab.textContent ?? '');
}

beforeEach(() => {
  authValue.isAdmin = true;
});

describe('v1.2.0 hub tabs', () => {
  it('Dispatch hosts Backlog; the retired Planning tab opens the executives or the session\'s conversation', () => {
    renderAt('/dispatch?tab=backlog', <DispatchHub />);
    expect(tabNames('Dispatch sections')).toEqual(['Dispatch', 'Backlog']);

    function Where() {
      const location = useLocation();
      return <div data-testid="where">{location.pathname}</div>;
    }
    for (const [from, to] of [['/dispatch?tab=planning&session=psn_1', '/conversations/psn_1'], ['/dispatch?tab=planning', '/executives']]) {
      const view = render(
        <MemoryRouter initialEntries={[from]}>
          <Routes>
            <Route path="/dispatch" element={<DispatchHub />} />
            <Route path="*" element={<Where />} />
          </Routes>
        </MemoryRouter>,
      );
      expect(screen.getByTestId('where')).toHaveTextContent(to);
      view.unmount();
    }
  });

  it('Missions hosts Voyages, the Merge Queue, and the Black Box, deep-linked by ?tab=blackbox', async () => {
    renderAt('/missions?tab=blackbox&bbtab=fingerprints', <MissionsHub />);
    expect(tabNames('Mission sections')).toEqual(['Missions', 'Voyages', 'Merge Queue', 'Feedback', 'Black Box']);
    expect(await screen.findByText('black box panel')).toBeInTheDocument();
    expect(screen.getByRole('tab', { name: 'Black Box' })).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByRole('tab', { name: 'Black Box' })).toHaveAttribute('title', 'Failure records for missions and voyages: where, how and why each failed, and how to recover');
  });

  it.each([['jobs', 'Jobs'], ['signals', 'Signals']])('Activity redirects a legacy %s link to Events', async (source, label) => {
    renderAt(`/activity?source=${source}`, <Activity />);
    expect(tabNames('Activity sources')).not.toContain(label);
    expect(await screen.findByText('events panel')).toBeInTheDocument();
  });

  it('Settings hosts Storage and CLI Tool Permissions as tabs', async () => {
    renderAt('/server?tab=cli-permissions&request=cpr_1', <ServerHub />);
    expect(tabNames('Settings sections')).toEqual(['Server', 'Storage', 'CLI Tool Permissions', 'Diagnostics', 'Tenants', 'Users', 'Access', 'Vault', 'Outside Agents', 'Chat', 'Guards', 'Auto-approve', 'Notifications']);
    expect(await screen.findByText('cli permissions panel')).toBeInTheDocument();
  });

  it('Settings opens Storage from ?tab=storage for global admins', async () => {
    renderAt('/server?tab=storage', <ServerHub />);
    expect(await screen.findByText('storage panel')).toBeInTheDocument();
  });

  it('CLI Tool Permissions, Access and Guards are visible to every user; Storage stays global-admin only', async () => {
    authValue.isAdmin = false;
    renderAt('/server?tab=storage', <ServerHub />);
    expect(tabNames('Settings sections')).toEqual(['Server', 'CLI Tool Permissions', 'Diagnostics', 'Access', 'Vault', 'Chat', 'Guards', 'Notifications']);
    // An unknown or hidden tab falls back to the default Server tab.
    expect(await screen.findByText('server panel')).toBeInTheDocument();
  });
});
