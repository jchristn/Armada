import { act, screen } from '@testing-library/react-native';
import { Slot, router } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import * as RN from 'react-native';
import AppTabsLayout from '../app/(app)/_layout';
import Index from '../app/index';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { SidebarPreferenceProvider } from '../navigation/SidebarPreferenceProvider';
import { TabStack } from '../navigation/TabStack';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider } from '../notifications/NotificationContext';
import { SocketProvider } from '../socket/SocketContext';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('armada-ai-client', () => require('../test/mockClient').clientMockFactory());

const mockWindow = { width: 390, height: 844 };
jest.mock('react-native/Libraries/Utilities/useWindowDimensions', () => ({
  __esModule: true,
  default: () => ({ width: mockWindow.width, height: mockWindow.height, scale: 2, fontScale: 1 }),
}));

function Providers({ children }: { children: ReactNode }) {
  return (
    <ThemeProvider>
      <SidebarPreferenceProvider>
        <AuthProvider>
          <LocaleProvider serverUrl={null}>
            <SocketProvider serverUrl={null} token={null}>
              <NotificationProvider>
                <ApprovalsProvider enabled={false}>{children}</ApprovalsProvider>
              </NotificationProvider>
            </SocketProvider>
          </LocaleProvider>
        </AuthProvider>
      </SidebarPreferenceProvider>
    </ThemeProvider>
  );
}

const ROUTES = {
  _layout: () => <Providers><Slot /></Providers>,
  index: Index,
  '(app)/_layout': AppTabsLayout,
  '(app)/(ask)/_layout': TabStack,
  '(app)/(ask)/executives/index': () => <RN.Text>Executives screen</RN.Text>,
  '(app)/(approvals)/_layout': TabStack,
  '(app)/(approvals)/inbox': () => <RN.Text>Needs You screen</RN.Text>,
  '(app)/(work)/_layout': TabStack,
  '(app)/(work)/home': () => <RN.Text>Work screen</RN.Text>,
  '(app)/(work)/missions/index': () => <RN.Text>Missions screen</RN.Text>,
  '(app)/(more)/_layout': TabStack,
  '(app)/(more)/more': () => <RN.Text>More screen</RN.Text>,
  '(app)/(more)/server': () => <RN.Text>Settings screen</RN.Text>,
};

async function renderApp(initialUrl: string) {
  const result = renderRouter(ROUTES, { initialUrl });
  await result;
  await act(async () => { jest.runOnlyPendingTimers(); });
  return { getPathname: () => result.getPathname() };
}

async function settle() {
  await act(async () => { jest.runOnlyPendingTimers(); });
}

describe('a link into a tab that has not been shown yet', () => {
  afterEach(() => { jest.useRealTimers(); });

  it('keeps the tab root under the screen, so Settings has a way back (What Changed at sign-in)', async () => {
    const app = await renderApp('/executives');
    // useOpenWhatChanged pushes this from the Executives tab at the first sign-in after an upgrade.
    await act(async () => { router.push('/server?tab=what-changed'); });
    await settle();
    expect(app.getPathname()).toBe('/server');
    expect(router.canGoBack()).toBe(true);
    await act(async () => { router.back(); });
    await settle();
    expect(app.getPathname()).toBe('/more');
  });

  it('opening the root of an unvisited tab still shows just that root', async () => {
    const app = await renderApp('/executives');
    await act(async () => { router.push('/home'); });
    await settle();
    expect(app.getPathname()).toBe('/home');
    await act(async () => { router.push('/missions'); });
    await settle();
    await act(async () => { router.back(); });
    await settle();
    expect(app.getPathname()).toBe('/home');
    expect(screen.getByText('Work screen')).toBeTruthy();
  });
});
