/**
 * Walks every entry of the phone's menu drawer through the real route files and screens: each one must open a
 * working screen at its own address, not the RoutePlaceholder stand-in, not a redirect elsewhere, not the error
 * screen of a route that crashed.
 */
import { act, screen, userEvent, within } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ComponentType, ReactNode } from 'react';
import { View } from 'react-native';
import AskLayout from '../app/(app)/(ask)/_layout';
import AppTabsLayout from '../app/(app)/_layout';
import Index from '../app/index';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { allNavItems } from '../navigation/navItems';
import { matchRoute } from '../navigation/routeMatch';
import { SidebarPreferenceProvider } from '../navigation/SidebarPreferenceProvider';
import { TabStack } from '../navigation/TabStack';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider } from '../notifications/NotificationContext';
import { PushProvider } from '../push/PushContext';
import { SocketProvider } from '../socket/SocketContext';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => require('../test/mockClient').clientMockFactory());

const mockWindow = { width: 390, height: 844 };
jest.mock('react-native/Libraries/Utilities/useWindowDimensions', () => ({
  __esModule: true,
  default: () => ({ width: mockWindow.width, height: mockWindow.height, scale: 2, fontScale: 1 }),
}));

/** Places that are not dashboard routes: the app's own screens (and the Menu tab's first screen). */
const APP_ONLY_FILES: Record<string, string> = {
  '/more': '(app)/(more)/more.tsx',
  '/notification-center': 'notification-center.tsx',
  '/preferences': '(app)/(more)/preferences.tsx',
  '/profiles': '(app)/(more)/profiles.tsx',
};

function fileFor(to: string): string {
  const file = APP_ONLY_FILES[to] ?? matchRoute(to)?.route.file;
  if (!file) throw new Error(`No route file for ${to}`);
  return file;
}

/** The route module, wrapped so the test can see that this very file rendered something. */
function marked(to: string): ComponentType {
  const Real = (require(`../app/${fileFor(to)}`) as { default: ComponentType }).default;
  return function Marked() {
    return <View testID={`walk-${to}`} style={{ flex: 1 }}><Real /></View>;
  };
}

function Providers({ children }: { children: ReactNode }) {
  return (
    <ThemeProvider>
      <SidebarPreferenceProvider>
        <AuthProvider>
          <LocaleProvider serverUrl={null}>
            <SocketProvider serverUrl={null} token={null}>
              <NotificationProvider>
                <ApprovalsProvider enabled={false}><PushProvider>{children}</PushProvider></ApprovalsProvider>
              </NotificationProvider>
            </SocketProvider>
          </LocaleProvider>
        </AuthProvider>
      </SidebarPreferenceProvider>
    </ThemeProvider>
  );
}

function routes(): Record<string, ComponentType> {
  const table: Record<string, ComponentType> = {
    _layout: () => <Providers><Slot /></Providers>,
    index: Index,
    '(app)/_layout': AppTabsLayout,
    '(app)/(ask)/_layout': AskLayout,
    '(app)/(approvals)/_layout': TabStack,
    '(app)/(work)/_layout': TabStack,
    '(app)/(more)/_layout': TabStack,
    // The Menu tab's own first screen (Back from Settings returns to it).
    '(app)/(more)/more': marked('/more'),
  };
  for (const item of allNavItems()) table[fileFor(item.to).replace(/\.tsx$/, '')] = marked(item.to);
  return table;
}

async function settle() {
  for (let i = 0; i < 3; i++) await act(async () => { jest.runOnlyPendingTimers(); });
}

describe('every place in the menu drawer opens a working screen', () => {
  afterEach(() => { jest.useRealTimers(); });

  it.each(allNavItems().map((item) => [item.label, item.to]))('%s (%s)', async (_label, to) => {
    const result = renderRouter(routes(), { initialUrl: '/more' });
    await result;
    await settle();
    const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });
    await user.press(screen.getByTestId('tab-more'));
    await settle();
    const drawer = screen.getByTestId('nav-drawer');
    await user.press(within(drawer).getByTestId(`nav-${to}`));
    await settle();
    // Closed on selection, at the place's own address (no redirect), with the place's own route file on screen.
    expect(screen.queryByTestId('nav-drawer')).toBeNull();
    expect(result.getPathname()).toBe(to);
    const shown = screen.getByTestId(`walk-${to}`);
    expect(within(shown).queryAllByText(/\S/).length).toBeGreaterThan(0);
    expect(screen.queryByTestId('route-placeholder-title')).toBeNull();
  });
});
