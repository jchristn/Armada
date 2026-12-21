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
vi.mock('./Vault', () => ({ default: () => <div>vault panel</div> }));
vi.mock('./StandingApprovals', () => ({ default: () => <div>auto-approve panel</div> }));
vi.mock('./ChatSettings', () => ({ default: () => <div>chat panel</div> }));
vi.mock('./A2ASettings', () => ({ default: () => <div>outside agents panel</div> }));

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

  function SettingsAt({ path }: { path: string }) {
    function Where() {
      const location = useLocation();
      return <div data-testid="where">{location.pathname + location.search}</div>;
    }
    return <MemoryRouter initialEntries={[path]}><ServerHub /><Where /></MemoryRouter>;
  }

  it('Settings has five tabs; an old tab address opens its section on the new tab and keeps its other values', async () => {
    render(<SettingsAt path="/server?tab=cli-permissions&request=cpr_1" />);
    expect(await screen.findByText('cli permissions panel')).toBeInTheDocument();
    expect(tabNames('Settings sections')).toEqual(['Server', 'Access', 'Security', 'Integrations', 'Diagnostics']);
    expect(screen.getByRole('tab', { name: 'Security' })).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByTestId('where')).toHaveTextContent('/server?tab=security&request=cpr_1&part=cli-permissions');
    // The other sections of the tab are there too, under an index of links, not a second tab strip.
    expect(screen.getByText('vault panel')).toBeInTheDocument();
    expect(screen.getByText('guards panel')).toBeInTheDocument();
    const index = screen.getByRole('navigation', { name: 'Sections on this tab' });
    expect(within(index).getAllByRole('link').map((link) => link.textContent)).toEqual(['Vault', 'CLI Tool Permissions', 'Auto-approve', 'Guards']);
    expect(within(index).getByRole('link', { name: 'CLI Tool Permissions' })).toHaveAttribute('aria-current', 'location');
  });

  it.each([
    ['/server?tab=storage', '/server?tab=diagnostics&part=storage', 'storage panel'],
    ['/server?tab=guards&view=limits', '/server?tab=security&view=limits&part=guards', 'guards panel'],
    ['/server?tab=budgets', '/server?tab=security&part=guards&view=budgets', 'guards panel'],
    ['/server?tab=chat', '/server?tab=integrations&part=chat', 'chat panel'],
    ['/server?tab=users', '/server?tab=access&part=users', 'users panel'],
    ['/server?tab=credentials', '/server?tab=access', 'credentials panel'],
    ['/server?tab=diagnostics', '/server?tab=diagnostics', 'diagnostics panel'],
  ])('Settings opens the old address %s at %s', async (from, to, text) => {
    render(<SettingsAt path={from} />);
    expect(await screen.findByText(text)).toBeInTheDocument();
    expect(screen.getByTestId('where')).toHaveTextContent(to);
  });

  it('Access, Security and Integrations are there for every user; the admin sections and Storage are not', async () => {
    authValue.isAdmin = false;
    render(<SettingsAt path="/server?tab=storage" />);
    expect(await screen.findByText('diagnostics panel')).toBeInTheDocument();
    expect(tabNames('Settings sections')).toEqual(['Server', 'Access', 'Security', 'Integrations', 'Diagnostics']);
    expect(screen.queryByText('storage panel')).toBeNull();
    // With one section left the tab has no index.
    expect(screen.queryByRole('navigation', { name: 'Sections on this tab' })).toBeNull();
  });
});
