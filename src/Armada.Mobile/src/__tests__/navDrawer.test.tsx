import { act, screen, userEvent, within } from '@testing-library/react-native';
import { Slot, router } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import * as RN from 'react-native';
import AppTabsLayout from '../app/(app)/_layout';
import Index from '../app/index';
import { drawerWidth, isCloseSwipe, swipeCloses } from '../components/app/NavDrawer';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { navGroups } from '../navigation/navItems';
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
  '(app)/(work)/vessels/index': () => <RN.Text>Vessels screen</RN.Text>,
  '(app)/(more)/configuration': () => <RN.Text>Configuration screen</RN.Text>,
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

function setWindow(width: number, height: number) {
  mockWindow.width = width;
  mockWindow.height = height;
}

async function openFromTab() {
  const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });
  await user.press(screen.getByTestId('tab-more'));
  await settle();
  return user;
}

describe('the menu drawer (phones)', () => {
  beforeEach(() => setWindow(390, 844));
  afterEach(() => { jest.useRealTimers(); });

  it('the Menu tab opens the drawer over the current screen instead of switching tabs', async () => {
    const app = await renderApp('/home');
    expect(screen.getByText('Menu')).toBeTruthy();
    expect(screen.queryByTestId('nav-drawer')).toBeNull();
    await openFromTab();
    expect(screen.getByTestId('nav-drawer')).toBeTruthy();
    expect(app.getPathname()).toBe('/home');
  });

  it('the first Menu press after What Changed opened Settings in the Menu tab opens the drawer and keeps Settings', async () => {
    const app = await renderApp('/executives');
    // At sign-in or launch, useOpenWhatChanged can push Settings into the Menu tab, which is then the focused tab.
    await act(async () => { router.push('/server?tab=what-changed'); });
    await settle();
    expect(app.getPathname()).toBe('/server');
    await openFromTab();
    expect(screen.getByTestId('nav-drawer')).toBeTruthy();
    // The press on the focused tab does not also pop its stack back to the Menu page.
    expect(app.getPathname()).toBe('/server');
  });

  it('the menu button opens the drawer on its first press after a fresh mount', async () => {
    await renderApp('/executives');
    expect(screen.queryByTestId('nav-drawer')).toBeNull();
    const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });
    await user.press(screen.getByTestId('header-menu'));
    await settle();
    expect(screen.getByTestId('nav-drawer')).toBeTruthy();
  });

  it('lists every place, grouped and in the dashboard order, with the current place selected', async () => {
    await renderApp('/missions');
    await openFromTab();
    const drawer = within(screen.getByTestId('nav-drawer'));
    const rows = drawer.getAllByRole('link');
    expect(rows.map((row) => row.props.testID)).toEqual(navGroups().flatMap((g) => g.items).map((item) => `nav-${item.to}`));
    for (const group of navGroups()) if (group.label) expect(drawer.getByRole('header', { name: group.label })).toBeTruthy();
    expect(drawer.getByTestId('sign-out')).toBeTruthy();
    expect(drawer.getByTestId('nav-/missions')).toHaveProp('accessibilityState', { selected: true });
    expect(drawer.getByTestId('nav-/home')).toHaveProp('accessibilityState', { selected: false });
    // Screen readers stay inside it and start on its title.
    expect(screen.getByTestId('nav-drawer')).toHaveProp('accessibilityViewIsModal', true);
    expect(drawer.getByRole('header', { name: 'Menu' })).toBeTruthy();
  });

  it('choosing a place opens it and closes the drawer, across tabs too', async () => {
    const app = await renderApp('/executives');
    const user = await openFromTab();
    await user.press(screen.getByTestId('nav-/configuration'));
    await settle();
    expect(screen.queryByTestId('nav-drawer')).toBeNull();
    expect(app.getPathname()).toBe('/configuration');
    // The Menu tab's first screen is under it, so Back has somewhere to go.
    await act(async () => { router.back(); });
    await settle();
    expect(app.getPathname()).toBe('/more');
  });

  it('closes on the backdrop, on its close button, and on Android back', async () => {
    await renderApp('/home');
    const user = await openFromTab();
    // Screen readers skip the backdrop (the drawer is a modal view; its close button is the spoken way out).
    await user.press(screen.getByTestId('nav-drawer-backdrop', { includeHiddenElements: true }));
    expect(screen.queryByTestId('nav-drawer')).toBeNull();
    await openFromTab();
    await user.press(screen.getByTestId('nav-drawer-close'));
    expect(screen.queryByTestId('nav-drawer')).toBeNull();
    await openFromTab();
    // Android back (and the iOS accessibility escape) reach a Modal as onRequestClose.
    const [modal] = screen.container.queryAll((node) => typeof node.props.onRequestClose === 'function' && node.props.visible === true);
    await act(async () => { (modal.props.onRequestClose as () => void)(); });
    expect(screen.queryByTestId('nav-drawer')).toBeNull();
  });

  it('closes on a swipe to the left past a third of its width or on a quick flick; vertical drags scroll', () => {
    const width = drawerWidth(390);
    expect(width).toBe(320);
    expect(drawerWidth(300)).toBe(244);
    expect(isCloseSwipe(-20, 4)).toBe(true);
    expect(isCloseSwipe(-20, 30)).toBe(false);
    expect(isCloseSwipe(20, 0)).toBe(false);
    expect(swipeCloses(-width / 2, 0, width)).toBe(true);
    expect(swipeCloses(-20, -1.2, width)).toBe(true);
    expect(swipeCloses(-40, -0.1, width)).toBe(false);
  });

  it('the drawer follows a swipe to the left', async () => {
    await renderApp('/home');
    await openFromTab();
    const panel = screen.getByTestId('nav-drawer');
    expect(typeof panel.props.onResponderMove).toBe('function');
    expect(panel.props.onMoveShouldSetResponder).toBeDefined();
  });

  it('the first screen of each tab has the menu button at its top left; screens pushed on it keep their back button', async () => {
    const app = await renderApp('/home');
    const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });
    expect(screen.getByTestId('header-menu')).toHaveProp('accessibilityLabel', 'Menu');
    await user.press(screen.getByTestId('header-menu'));
    await settle();
    expect(screen.getByTestId('nav-drawer')).toBeTruthy();
    await user.press(screen.getByTestId('nav-/vessels'));
    await settle();
    expect(app.getPathname()).toBe('/vessels');
    expect(screen.queryByTestId('header-menu')).toBeNull();
    await user.press(screen.getByTestId('tab-approvals'));
    await settle();
    expect(screen.getByTestId('header-menu')).toBeTruthy();
  });

  it('rows are full touch targets and the labels stay within the chrome text cap', async () => {
    await renderApp('/home');
    await openFromTab();
    const drawer = within(screen.getByTestId('nav-drawer'));
    const row = drawer.getByTestId('nav-/organization');
    const style = RN.StyleSheet.flatten(typeof row.props.style === 'function' ? row.props.style({ pressed: false }) : row.props.style);
    expect(style.minHeight).toBeGreaterThanOrEqual(44);
    expect(drawer.getByText('Organization').props.maxFontSizeMultiplier).toBeGreaterThan(1);
  });
});

describe('tablets', () => {
  afterEach(() => { jest.useRealTimers(); });

  it('have the sidebar with the same places and no drawer or menu button', async () => {
    setWindow(1024, 1366);
    await renderApp('/home');
    expect(screen.getByTestId('sidebar')).toBeTruthy();
    expect(screen.queryByTestId('tab-more')).toBeNull();
    expect(screen.queryByTestId('header-menu')).toBeNull();
    const rows = within(screen.getByTestId('sidebar')).getAllByRole('link');
    expect(rows.map((row) => row.props.testID)).toEqual(navGroups().flatMap((g) => g.items).map((item) => `sidebar-${item.to}`));
  });
});
