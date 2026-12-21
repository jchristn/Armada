import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../i18n/runtime';

const askUnread = { count: 0 };
const none = vi.hoisted(() => async () => ({ objects: [] }));
const who = vi.hoisted(() => ({ isTenantAdmin: false }));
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
    isTenantAdmin: who.isTenantAdmin,
    logout: vi.fn(),
  }),
}));
vi.mock('../context/ThemeContext', () => ({ useTheme: () => ({ darkMode: false, toggleTheme: vi.fn() }) }));
vi.mock('../context/WebSocketContext', () => ({ useWebSocket: () => ({ connected: true, subscribe: () => () => {} }) }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ toasts: [], dismissToast: vi.fn() }) }));
vi.mock('armada-ai-client', () => ({
  getClientBaseUrl: () => '',
  getHealth: () => new Promise(() => {}),
  listFleets: none,
  listVessels: none,
  listCaptains: none,
  getProxySessionContext: () => new Promise(() => {}),
  getUpgradeReport,
  clearProxySessionInstance: vi.fn(),
  logoutProxy: vi.fn(),
}));
vi.mock('./SetupWizard', () => ({
  default: () => <p>The wizard</p>,
  isSetupComplete: () => false,
  clearSetupComplete: vi.fn(),
}));
vi.mock('./DefaultCredentialsBanner', () => ({ default: () => null }));
vi.mock('./shared/LanguageSelector', () => ({ default: () => null }));
vi.mock('./shared/NotificationBell', () => ({ default: () => null }));
vi.mock('./shared/BackgroundActivityIndicator', () => ({ default: () => null }));
vi.mock('./shared/CommandPalette', () => ({ default: () => null }));

import Layout from './Layout';

describe('Layout and the setup wizard', () => {
  it.each([[true], [false]])('an empty list opens the wizard only for an administrator (%s)', async (admin) => {
    who.isTenantAdmin = admin;
    getUpgradeReport.mockResolvedValue({ report: null, show: false, restricted: false, harbors: [] });
    render(<MemoryRouter initialEntries={['/dashboard']}><Layout /></MemoryRouter>);
    if (admin) {
      expect(await screen.findByText('The wizard')).toBeInTheDocument();
    } else {
      await waitFor(() => expect(getUpgradeReport).toHaveBeenCalled());
      expect(screen.queryByText('The wizard')).toBeNull();
    }
  });
});
