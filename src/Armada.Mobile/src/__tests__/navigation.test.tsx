import fs from 'fs';
import path from 'path';
import { act, screen, userEvent } from '@testing-library/react-native';
import { Slot } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import type { ReactNode } from 'react';
import * as RN from 'react-native';
import { dashboardModelItem, navModelSections } from '@dashboard/lib/navModel';
import AppTabsLayout from '../app/(app)/_layout';
import Index from '../app/index';
import { notePendingLink, setSignedInForLinks, takePendingLink } from '../navigation/pendingLink';
import { AuthProvider } from '../auth/AuthContext';
import { LocaleProvider } from '../i18n/LocaleContext';
import { appPathFromLink, isRootLink } from '../navigation/deepLinks';
import { redirectSystemPath } from '../app/+native-intent';
import { DASHBOARD_ROUTES } from '../navigation/dashboardRoutes.generated';
import { cliPermissionsHref, conversationHref } from '../navigation/hubLinks';
import { NAV_SECTIONS, activeNavKey, allNavItems, navGroups } from '../navigation/navItems';
import { insightsRedirectTarget, planningRedirectTarget } from '../navigation/retiredRedirects';
import { matchRoute } from '../navigation/routeMatch';
import { SidebarPreferenceProvider } from '../navigation/SidebarPreferenceProvider';
import { TabStack } from '../navigation/TabStack';
import { COMPACT_MAX_WIDTH, layoutFor } from '../navigation/useLayout';
import { ApprovalsProvider } from '../notifications/ApprovalsContext';
import { NotificationProvider } from '../notifications/NotificationContext';
import { RoutePlaceholder } from '../screens/RoutePlaceholder';
import { MISSIONS_HUB_TABS } from '../screens/operations/MissionsHubScreen';
import { SocketProvider } from '../socket/SocketContext';
import { ThemeProvider } from '../theme/ThemeContext';
import { CHROME_MAX_FONT_SCALE } from '../theme/typography';

jest.mock('armada-ai-client', () => require('../test/mockClient').clientMockFactory());

// The window size drives the phone/tablet switch; tests set it per case.
const mockWindow = { width: 390, height: 844 };
jest.mock('react-native/Libraries/Utilities/useWindowDimensions', () => ({
  __esModule: true,
  default: () => ({ width: mockWindow.width, height: mockWindow.height, scale: 2, fontScale: 1 }),
}));

const APP_DIR = path.join(__dirname, '..', 'app');

describe('adaptive layout switch', () => {
  it('switches to the sidebar layout at 600 dp', () => {
    expect(layoutFor(COMPACT_MAX_WIDTH - 1, 1024).isTablet).toBe(false);
    expect(layoutFor(COMPACT_MAX_WIDTH, 1024).isTablet).toBe(true);
    expect(layoutFor(1180, 820).landscape).toBe(true);
  });
});

describe('navigation model mirrors the dashboard', () => {
  it('has the dashboard sections, in order, with the same items', () => {
    expect(NAV_SECTIONS.map((s) => s.label)).toEqual(navModelSections.map((s) => s.label));
    for (const [i, section] of navModelSections.entries()) {
      expect(NAV_SECTIONS[i].items.map((x) => x.label)).toEqual(section.items.filter((x) => !x.hidden && x.to !== '/inbox' && x.to !== '/insights').map((x) => x.label));
    }
  });

  it('reaches Black Box as a Missions tab, not a nav item, and keeps its entry route', () => {
    expect(NAV_SECTIONS.flatMap((s) => s.items).map((x) => x.to)).not.toContain('/blackbox');
    expect(MISSIONS_HUB_TABS.map((tab) => tab.key)).toEqual(['missions', 'voyages', 'merge-queue', 'blackbox']);
    expect(matchRoute('/blackbox/bbx_1')?.params).toEqual({ id: 'bbx_1' });
  });

  it('follows the v1.2.0 consolidation: Activity on Work, no ACTIVITY or DELIVERY section, hub tabs are not items', () => {
    expect(NAV_SECTIONS.map((s) => s.key)).not.toContain('activity');
    expect(NAV_SECTIONS.map((s) => s.key)).not.toContain('delivery');
    const all = allNavItems().map((x) => x.to);
    for (const gone of ['/jobs', '/storage', '/cli-permissions', '/planning']) expect(all).not.toContain(gone);
    // The Activity family is served from the Work tab's stack.
    for (const pattern of ['/activity', '/events/:id', '/requests/:id']) {
      expect(DASHBOARD_ROUTES.find((r) => r.pattern === pattern)?.tab).toBe('work');
    }
  });

  it('one list holds every place: the top items, every dashboard section in order, then the app section', () => {
    expect(navGroups().map((g) => g.key)).toEqual(['top', ...NAV_SECTIONS.map((s) => s.key), 'app']);
    expect(navGroups()[0].items.map((x) => x.to)).toEqual(['/executives', '/inbox', '/notification-center', '/home']);
    expect(navGroups().at(-1)?.items.map((x) => x.to)).toEqual(['/preferences', '/profiles']);
    expect(allNavItems().map((x) => x.to)).toEqual(expect.arrayContaining(['/activity', '/delivery', '/dispatch', '/configuration', '/server']));
  });

  it('every nav destination resolves to a screen', () => {
    for (const item of allNavItems()) {
      const known = matchRoute(item.to) || ['/notification-center', '/preferences', '/profiles'].includes(item.to);
      expect([item.to, !!known]).toEqual([item.to, true]);
    }
    expect(allNavItems().map((i) => i.to)).toEqual(expect.arrayContaining(['/executives', '/inbox', '/home']));
    expect(dashboardModelItem.to).toBe('/');
  });

  it('highlights the closest nav item for a path', () => {
    expect(activeNavKey('/missions/msn_1')).toBe('/missions');
    expect(activeNavKey('/conversations/thr_1')).toBe('executives');
    expect(activeNavKey('/executives/emp_1')).toBe('executives');
    expect(activeNavKey('/nowhere')).toBeNull();
  });
});

describe('routes that became hub tabs', () => {
  it('builds the new tab links', () => {
    expect(cliPermissionsHref()).toBe('/server?tab=security&part=cli-permissions');
    expect(cliPermissionsHref({ requestId: 'cpr_1', section: 'requests' })).toBe('/server?tab=security&part=cli-permissions&section=requests&request=cpr_1');
    expect(conversationHref('psn 1')).toBe('/conversations/psn%201');
    expect(conversationHref('cnv_1', { prompt: 'a b', empty: '', none: null })).toBe('/conversations/cnv_1?prompt=a%20b');
  });

  it('keeps redirects only for the addresses 2.0.0 retires', () => {
    // /ask/:conversationId redirects too, to /conversations/:conversationId, which its screen works out from the link.
    expect(DASHBOARD_ROUTES.filter((r) => r.redirect).map((r) => r.pattern)).toEqual(['/ask', '/personas', '/signals', '/signals/:id']);
    for (const gone of ['/cli-permissions', '/blackbox', '/jobs', '/voyages', '/backlog', '/storage', '/admin/users', '/settings']) expect([gone, matchRoute(gone)]).toEqual([gone, null]);
    expect(matchRoute('/organization')?.route.tab).toBe('work');
    expect(matchRoute('/employees/emp_1')?.params).toEqual({ id: 'emp_1' });
  });

  it('opens the numbers behind an Insights link, which has no page on the phone', () => {
    expect(insightsRedirectTarget({ tab: 'cost', range: '7d' })).toBe('/activity?source=tokens');
    expect(insightsRedirectTarget({ tab: 'capacity' })).toBe('/activity?source=usage-limits');
    expect(insightsRedirectTarget({ from: '2026-12-07' })).toBe('/organization?tab=chart');
  });

  it('maps old /planning addresses to the executives or the conversation the session became', () => {
    expect(planningRedirectTarget({})).toBe('/executives');
    expect(planningRedirectTarget({ new: '1', vesselId: 'vsl_1' })).toBe('/executives');
    expect(planningRedirectTarget({ id: 'psn_1', prompt: 'Hi there' })).toBe('/conversations/psn_1?prompt=Hi%20there');
    expect(planningRedirectTarget({ session: 'ors_1' })).toBe('/conversations/ors_1');
  });

  it('server links to the new locations resolve to their hubs', () => {
    expect(matchRoute(appPathFromLink('/server?tab=cli-permissions&request=cpr_1') ?? '')?.route.pattern).toBe('/server');
    expect(matchRoute(appPathFromLink('/dashboard/dispatch?tab=planning&session=pls_1') ?? '')?.route.pattern).toBe('/dispatch');
    expect(matchRoute(appPathFromLink('armada://activity?source=jobs') ?? '')?.route.pattern).toBe('/activity');
  });
});

describe('deep links and dashboard paths', () => {
  it.each([
    ['armada://missions/msn_1', '/missions/msn_1'],
    ['armada:///missions/msn_1?tab=log', '/missions/msn_1?tab=log'],
    ['https://admiral.example:7890/dashboard/vessels/vsl_1/history', '/vessels/vsl_1/history'],
    ['https://admiral.example/dashboard', '/home'],
    ['armada://', '/home'],
    ['/dashboard/ask/thr_9', '/ask/thr_9'],
    ['missions/', '/missions'],
  ])('%s opens %s', (link, expected) => {
    expect(appPathFromLink(link)).toBe(expected);
  });

  it.each(['javascript:alert(1)', 'file:///etc/passwd', 'armada://missions/../server', '', 'armada://a\u0000b'])('rejects %j', (link) => {
    expect(appPathFromLink(link)).toBeNull();
  });

  it('a link that names no page opens the app without becoming a pending link', () => {
    setSignedInForLinks(false);
    expect(isRootLink('armada://')).toBe(true);
    expect(isRootLink('/')).toBe(true);
    expect(isRootLink('armada://missions')).toBe(false);
    expect(redirectSystemPath({ path: '/', initial: true })).toBe('/');
    expect(redirectSystemPath({ path: 'armada://', initial: true })).toBe('/');
    expect(takePendingLink()).toBeNull();
  });

  it('links to unknown screens are ignored; links to real pages are remembered for after sign-in', () => {
    setSignedInForLinks(false);
    expect(redirectSystemPath({ path: 'armada://expo-development-client/?url=x', initial: true })).toBeNull();
    expect(takePendingLink()).toBeNull();
    expect(redirectSystemPath({ path: 'armada://missions/msn_1', initial: true })).toBe('/missions/msn_1');
    expect(takePendingLink()).toBe('/missions/msn_1');
    expect(redirectSystemPath({ path: 'armada://profiles', initial: false })).toBe('/profiles');
    takePendingLink();
  });

  it('encoded traversal, malformed percent-encoding, and oversized links never reach a screen or the router', () => {
    setSignedInForLinks(false);
    for (const link of [
      'armada://missions/..%2Fusers%2Fusr_x',
      'armada://missions/%2E%2E',
      'armada://missions/a%5Cb',
      'https://admiral.example/dashboard/missions/msn_1%2F..%2F..%2Fusers',
      '/missions/%E0%A4%A',
      'armada://missions?tab=%E0%A4%A',
      `armada://missions/msn_1?x=${'%E0%A4'.repeat(40)}%`,
      `armada://missions/msn_1?x=${'a'.repeat(3000)}`,
    ]) {
      expect(appPathFromLink(link)).toBeNull();
      expect(redirectSystemPath({ path: link, initial: true })).toBeNull();
    }
    expect(takePendingLink()).toBeNull();
    expect(matchRoute('/missions/..%2Fusers%2Fusr_x')).toBeNull();
    expect(matchRoute('/missions/%E0%A4%A')).toBeNull();
  });

  it('static segments win over parameters', () => {
    expect(matchRoute('/voyages/create')?.route.pattern).toBe('/voyages/create');
    expect(matchRoute('/voyages/vyg_1')?.route.pattern).toBe('/voyages/:id');
    expect(matchRoute('/releases/new')?.route.pattern).toBe('/releases/new');
    expect(matchRoute('/missions/msn%201')?.params).toEqual({ id: 'msn 1' });
  });

  it('every dashboard route has a screen file, and redirects resolve to a route', () => {
    for (const route of DASHBOARD_ROUTES) {
      expect([route.pattern, fs.existsSync(path.join(APP_DIR, route.file))]).toEqual([route.pattern, true]);
      if (route.redirect) {
        const target = appPathFromLink(route.redirect);
        expect([route.pattern, !!target && !!matchRoute(target)]).toEqual([route.pattern, true]);
      }
    }
  });
});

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
  '(app)/(work)/missions/[id]': () => <RoutePlaceholder pattern="/missions/:id" />,
  '(app)/(more)/_layout': TabStack,
  '(app)/(more)/more': () => <RN.Text>More screen</RN.Text>,
};

function setWindow(width: number, height: number) {
  mockWindow.width = width;
  mockWindow.height = height;
}

async function renderApp(initialUrl: string) {
  // RNTL 14 renders asynchronously: renderRouter returns the pending render with the router helpers attached.
  const result = renderRouter(ROUTES, { initialUrl });
  await result;
  await act(async () => { jest.runOnlyPendingTimers(); });
  return { getPathname: () => result.getPathname() };
}

describe('adaptive shell', () => {
  afterEach(() => {
    jest.restoreAllMocks();
    jest.useRealTimers();
  });

  it('phones get bottom tabs and no sidebar', async () => {
    setWindow(390, 844);
    await renderApp('/executives');
    expect(screen.getByTestId('tab-ask')).toBeTruthy();
    expect(screen.getByTestId('tab-approvals')).toBeTruthy();
    expect(screen.getByTestId('tab-work')).toBeTruthy();
    expect(screen.getByTestId('tab-more')).toBeTruthy();
    expect(screen.queryByTestId('sidebar')).toBeNull();
  });

  it('tab labels grow with the text size only up to the chrome cap, so large text does not cut them off', async () => {
    setWindow(390, 844);
    await renderApp('/executives');
    for (const label of ['Executives', 'Needs You', 'Work', 'Menu']) {
      expect(screen.getByText(label).props.maxFontSizeMultiplier).toBe(CHROME_MAX_FONT_SCALE);
    }
    expect(screen.getByTestId('tab-ask').props.accessibilityLabel).toBe('Executives');
  });

  it('tablets get the dashboard sidebar instead of the tab bar', async () => {
    setWindow(1024, 1366);
    await renderApp('/executives');
    expect(screen.getByTestId('sidebar')).toBeTruthy();
    expect(screen.queryByTestId('tab-ask')).toBeNull();
    for (const section of NAV_SECTIONS) expect(screen.getByText(section.label)).toBeTruthy();
  });

  it('an iPad mini in portrait (744 dp) gets the icon rail, not the phone tab bar', async () => {
    setWindow(744, 1133);
    await renderApp('/executives');
    expect(screen.getByTestId('sidebar')).toBeTruthy();
    expect(screen.queryByTestId('tab-ask')).toBeNull();
    // Icons only: the section headings and item labels are not drawn, the items keep their spoken names.
    expect(screen.queryByText(NAV_SECTIONS[0].label)).toBeNull();
    expect(screen.getByLabelText('Needs You')).toBeTruthy();
    expect(screen.getByTestId('sidebar-toggle')).toHaveProp('accessibilityLabel', 'Expand sidebar');
  });

  it('a phone in landscape gets the rail beside the content instead of the tab bar', async () => {
    setWindow(956, 440);
    await renderApp('/executives');
    expect(screen.getByTestId('sidebar')).toBeTruthy();
    expect(screen.queryByTestId('tab-ask')).toBeNull();
  });

  it('the sidebar toggle expands the rail and collapses the sidebar', async () => {
    setWindow(744, 1133);
    await renderApp('/executives');
    const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });
    await user.press(screen.getByTestId('sidebar-toggle'));
    expect(screen.getByText(NAV_SECTIONS[0].label)).toBeTruthy();
    expect(screen.getByTestId('sidebar-toggle')).toHaveProp('accessibilityLabel', 'Collapse sidebar');
    await user.press(screen.getByTestId('sidebar-toggle'));
    expect(screen.queryByText(NAV_SECTIONS[0].label)).toBeNull();
  });

  it('a deep link opens the matching screen with its parameters', async () => {
    setWindow(390, 844);
    const app = await renderApp('/missions/msn_42');
    expect(app.getPathname()).toBe('/missions/msn_42');
    expect(screen.getByTestId('route-placeholder-title')).toHaveTextContent('Mission');
    expect(screen.getByTestId('route-placeholder-workstream')).toHaveTextContent('Coming in W2.2');
    expect(screen.getByText('msn_42')).toBeTruthy();
  });

  it('the app opens into the executives', async () => {
    setWindow(390, 844);
    const app = await renderApp('/');
    expect(app.getPathname()).toBe('/executives');
  });

  it('a link that arrived before sign-in opens once the session is ready', async () => {
    setWindow(390, 844);
    setSignedInForLinks(false);
    notePendingLink('/missions/msn_7');
    const app = await renderApp('/');
    expect(app.getPathname()).toBe('/missions/msn_7');
    // Consumed: the next launch opens the executives again.
    const again = await renderApp('/');
    expect(again.getPathname()).toBe('/executives');
  });

  it('the sidebar navigates between tabs', async () => {
    setWindow(1024, 1366);
    const app = await renderApp('/executives');
    const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });
    await user.press(screen.getByTestId('sidebar-/inbox'));
    await act(async () => { jest.runOnlyPendingTimers(); });
    expect(app.getPathname()).toBe('/inbox');
  });
});
