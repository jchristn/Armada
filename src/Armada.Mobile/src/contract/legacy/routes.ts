/**
 * What works against an Admiral on 1.x: Needs You with approve and deny, the status of missions and voyages, pushes,
 * and the app's own screens. Every other screen says it needs a 2.0 Admiral. Route names as the tab stacks use them.
 */
export const LEGACY_ROUTES: readonly string[] = [
  'approvals',
  'inbox',
  'missions/index',
  'missions/[id]',
  'voyages/[id]',
  'more',
  'preferences',
  'profiles',
];

/** The Missions hub tabs that show status. */
export const LEGACY_MISSION_TABS: readonly string[] = ['missions', 'voyages'];

/** Where the app opens, and where a link to a screen that needs 2.0 ends up. */
export const LEGACY_HOME = '/inbox';

/** What the Work tab shows in place of Home. */
export const LEGACY_WORK = '/missions';

/** Pure: whether a route of the tab stacks works against a 1.x Admiral. */
export function legacyRouteWorks(routeName: string): boolean {
  return LEGACY_ROUTES.includes(routeName);
}

/** Pure: whether an app path (with or without a query) opens a screen that works against a 1.x Admiral. */
export function legacyPathWorks(path: string): boolean {
  const pathname = path.split(/[?#]/)[0].replace(/\/+$/, '');
  if (pathname === '/notification-center') return true;
  if (pathname === '/voyages/create') return false;
  return LEGACY_ROUTES.some((route) => new RegExp(`^/${route.replace(/\/index$/, '').replace(/\[\w+\]/g, '[^/]+')}$`).test(pathname));
}
