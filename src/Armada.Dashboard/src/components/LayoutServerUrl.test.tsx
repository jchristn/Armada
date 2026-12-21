import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import { translateTemplate, type I18nCatalog } from '../i18n/runtime';

const base = vi.hoisted(() => ({ url: '' }));
const one = vi.hoisted(() => async () => ({ objects: [{}] }));

vi.mock('../lib/useAskUnreadCount', () => ({ useAskUnreadCount: () => 0 }));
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
  getClientBaseUrl: () => base.url,
  getHealth: () => new Promise(() => {}),
  listFleets: one,
  listVessels: one,
  listCaptains: one,
  getProxySessionContext: () => new Promise(() => {}),
  getUpgradeReport: () => new Promise(() => {}),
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

const CONFIGURED = 'https://armada.example.com:7890';

function renderLayout() {
  render(<MemoryRouter initialEntries={['/dashboard']}><Layout /></MemoryRouter>);
}

describe('Layout server URL', () => {
  beforeEach(() => { base.url = ''; });
  afterEach(() => { vi.unstubAllGlobals(); });

  it('sits directly after the collapse button and before the health link', () => {
    renderLayout();
    const group = screen.getByText(window.location.origin).parentElement;
    expect(group).toContainElement(screen.getByRole('button', { name: 'Copy server URL' }));
    expect(group?.previousElementSibling).toBe(screen.getByRole('button', { name: 'Collapse sidebar' }));
    expect(group?.nextElementSibling).toHaveClass('top-bar-health');
  });

  it('shows the configured base URL when one is set, with the full URL as its tooltip', () => {
    base.url = CONFIGURED;
    renderLayout();
    expect(screen.getByText(CONFIGURED)).toHaveAttribute('title', CONFIGURED);
    expect(screen.queryByText(window.location.origin)).not.toBeInTheDocument();
  });

  it('shows the page origin when no base URL is configured', () => {
    renderLayout();
    expect(screen.getByText(window.location.origin)).toHaveAttribute('title', window.location.origin);
  });

  it.each([['configured base URL', CONFIGURED], ['page origin', '']])('copies exactly the displayed value: %s', async (_name, url) => {
    base.url = url;
    const writeText = vi.fn().mockResolvedValue(undefined);
    vi.stubGlobal('navigator', { ...window.navigator, clipboard: { writeText } });
    renderLayout();
    const button = screen.getByRole('button', { name: 'Copy server URL' });
    const shown = button.previousElementSibling?.textContent;
    expect(shown).toBe(url || window.location.origin);
    fireEvent.click(button);
    expect(writeText.mock.calls).toEqual([[shown]]);
    await waitFor(() => expect(button).toHaveClass('copied'));
  });

  it('has the copy label in every locale', () => {
    const locales = Object.entries((JSON.parse(catalogSource) as I18nCatalog).locales ?? {});
    expect(locales).toHaveLength(8);
    expect(locales.filter(([, pack]) => !pack.phrases?.['Copy server URL']).map(([code]) => code)).toEqual([]);
  });
});
