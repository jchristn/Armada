import { dashboardModelItem, navModelSections, type NavModelSection } from '@dashboard/lib/navModel';
import type { IconName } from '../components/ui/Icon';

/**
 * The mobile navigation, built from the dashboard's shared nav model (lib/navModel.ts) so both clients list the
 * same destinations in the same groups: Executives, Needs You, Notifications, then AGENTS, WORK, INSIGHTS (with
 * Activity) and SETUP. Tablets list them all in the sidebar and phones in the menu drawer (the Menu tab, or the
 * menu button at the top left of each tab's first screen). Jobs, Storage, and CLI Tool Permissions are hub tabs
 * (Activity, Settings), not nav items.
 */
export interface MobileNavItem {
  key: string;
  /** App path (dashboard paths, except '/' which is '/home'). */
  to: string;
  label: string;
  icon: IconName;
  tooltip?: string;
}

export interface MobileNavSection {
  key: string;
  label: string;
  items: MobileNavItem[];
}

/** Dashboard nav icon keys (navIcons.tsx) to Ionicons glyphs. Unknown keys fall back to a neutral glyph. */
const ICONS: Record<string, IconName> = {
  dashboard: 'grid-outline',
  ask: 'chatbubbles-outline',
  needsYou: 'file-tray-outline',
  dispatch: 'paper-plane-outline',
  fleetActions: 'flash-outline',
  missions: 'document-text-outline',
  delivery: 'download-outline',
  vessels: 'list-outline',
  organization: 'git-network-outline',
  employees: 'person-outline',
  captains: 'person-outline',
  configuration: 'options-outline',
  activity: 'globe-outline',
  cliPermissions: 'shield-checkmark-outline',
  apiExplorer: 'search-outline',
  server: 'server-outline',
  blackBox: 'cube-outline',
  blackbox: 'cube-outline',
};

export function iconFor(key: string): IconName {
  return ICONS[key] ?? 'ellipse-outline';
}

/** Dashboard path to app path ('/' is the Home screen at '/home'). */
export function appPathFor(dashboardPath: string): string {
  return dashboardPath === '/' ? '/home' : dashboardPath;
}

const NEEDS_YOU_PATH = '/inbox';

/** Insights is a page of charts for a desk. The phone shows its numbers where the work is (mobile/parity.json). */
const DESK_PATH = '/insights';

function fromSection(section: NavModelSection): MobileNavSection {
  return {
    key: section.key,
    label: section.label,
    // Needs You is its own tab (and a top-level item of the dashboard), so a section never lists it.
    items: section.items.filter((item) => !item.hidden && item.to !== NEEDS_YOU_PATH && item.to !== DESK_PATH).map((item) => ({
      key: item.to,
      to: appPathFor(item.to),
      label: item.label,
      icon: iconFor(item.icon),
      tooltip: item.tooltip,
    })),
  };
}

export const EXECUTIVES_ITEM: MobileNavItem = { key: 'executives', to: '/executives', label: 'Executives', icon: 'chatbubbles-outline', tooltip: 'Talk to the agents that answer, plan and send out work for you' };
export const NEEDS_YOU_ITEM: MobileNavItem = { key: 'inbox', to: NEEDS_YOU_PATH, label: 'Needs You', icon: 'file-tray-outline', tooltip: 'Reviews, failures, and stalls awaiting your attention' };
export const NOTIFICATIONS_ITEM: MobileNavItem = { key: 'notifications', to: '/notification-center', label: 'Notifications', icon: 'notifications-outline' };
export const HOME_ITEM: MobileNavItem = { key: 'home', to: appPathFor(dashboardModelItem.to), label: dashboardModelItem.label, icon: iconFor(dashboardModelItem.icon), tooltip: dashboardModelItem.tooltip };
export const PREFERENCES_ITEM: MobileNavItem = { key: 'preferences', to: '/preferences', label: 'Preferences', icon: 'color-palette-outline' };
export const PROFILES_ITEM: MobileNavItem = { key: 'profiles', to: '/profiles', label: 'Servers', icon: 'swap-horizontal-outline' };

/** Every dashboard nav section, in dashboard order. */
export const NAV_SECTIONS: MobileNavSection[] = navModelSections.map(fromSection);

/** The app's own section after the dashboard's: its settings on this device and the saved servers. */
export const APP_SECTION: MobileNavSection = { key: 'app', label: 'APP', items: [PREFERENCES_ITEM, PROFILES_ITEM] };

/**
 * The whole navigation in order, as the tablet sidebar, the phone's menu drawer and the Menu page list it: the
 * dashboard's top items (Executives, Needs You, Notifications, Dashboard) with no heading, every dashboard section,
 * then the app's own section. Account portal links and Sign out follow the APP items wherever this is drawn.
 */
export function navGroups(): MobileNavSection[] {
  return [{ key: 'top', label: '', items: [EXECUTIVES_ITEM, NEEDS_YOU_ITEM, NOTIFICATIONS_ITEM, HOME_ITEM] }, ...NAV_SECTIONS, APP_SECTION];
}

/** Every item reachable from the navigation (for the tablet sidebar, the phone drawer and tests). */
export function allNavItems(): MobileNavItem[] {
  return navGroups().flatMap((group) => group.items);
}

/** The nav item to highlight for a path: the longest item path that equals or prefixes it. */
export function activeNavKey(pathname: string, items: MobileNavItem[] = allNavItems()): string | null {
  if (pathname.startsWith('/conversations/')) return EXECUTIVES_ITEM.key;
  let best: MobileNavItem | null = null;
  for (const item of items) {
    if (pathname === item.to || pathname.startsWith(item.to + '/')) {
      if (!best || item.to.length > best.to.length) best = item;
    }
  }
  return best?.key ?? null;
}
