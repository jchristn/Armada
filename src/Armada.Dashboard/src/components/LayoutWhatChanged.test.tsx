import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';

const askUnread = { count: 0 };
const one = vi.hoisted(() => async () => ({ objects: [{}] }));
const getUpgradeReport = vi.hoisted(() => vi.fn());

vi.mock('../lib/useAskUnreadCount', () => ({ useAskUnreadCount: () => askUnread.count }));
vi.mock('../lib/useInboxCount', () => ({
  useInboxCount: () => ({ items: [], count: 0, hasCritical: false, hasWarning: false }),
}));
vi.mock('../context/LocaleContext', () => ({
  useLocale: () => ({
    t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  }),
}));
vi.mock('../context/AuthContext', () => ({
  useAuth: () => ({
    user: { user: { id: 'usr_1', email: 'a@b.c' }, tenant: { name: 'Default' } },
    isAdmin: false,
    isTenantAdmin: false,
    logout: vi.fn(),
  }),
}));
vi.mock('../context/ThemeContext', () => ({ useTheme: () => ({ darkMode: false, toggleTheme: vi.fn() }) }));
vi.mock('../context/WebSocketContext', () => ({ useWebSocket: () => ({ connected: true, subscribe: () => () => {} }) }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ toasts: [], dismissToast: vi.fn() }) }));
vi.mock('armada-ai-client', () => ({
  getClientBaseUrl: () => '',
  getHealth: () => new Promise(() => {}),
  listFleets: one,
  listVessels: one,
  listCaptains: one,
  getProxySessionContext: () => new Promise(() => {}),
  getUpgradeReport,
  clearProxySessionInstance: vi.fn(),
  logoutProxy: vi.fn(),
}));
vi.mock('./SetupWizard', () => ({
  default: () => null,
  isSetupComplete: () => true,
  clearSetupComplete: vi.fn(),
}));
vi.mock('./DefaultCredentialsBanner', () => ({ default: () => null }));
vi.mock('./shared/LanguageSelector', () => ({ default: () => null }));
vi.mock('./shared/NotificationBell', () => ({ default: () => null }));
vi.mock('./shared/BackgroundActivityIndicator', () => ({ default: () => null }));
vi.mock('./shared/CommandPalette', () => ({ default: () => null }));

import Layout from './Layout';

function Where() {
  const at = useLocation();
  return <output data-testid="where">{at.pathname + at.search}</output>;
}

describe('Layout and the What Changed page', () => {
  it.each([[true, '/server?tab=what-changed'], [false, '/dashboard']])('when the server says show is %s, the first page is %s', async (show, where) => {
    getUpgradeReport.mockResolvedValue({ report: show ? {} : null, show, restricted: false, harbors: [] });
    render(<MemoryRouter initialEntries={['/dashboard']}><Layout /><Where /></MemoryRouter>);
    await waitFor(() => expect(getUpgradeReport).toHaveBeenCalledWith('Dashboard'));
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent(where));
  });
});
