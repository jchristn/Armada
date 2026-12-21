/**
 * URLs of destinations that became hub tabs in the v1.2.0 nav consolidation. Pure strings (no router), so shared
 * modules can link to them. The old addresses open Not Found since 2.0.0, except /planning (now the executives) and /signals.
 */
import { settingsHref } from './settingsLayout';

/** Settings section (on the Security tab) that hosts CLI Tool Permissions. */
export const CLI_PERMISSIONS_PATH = '/server?tab=security&part=cli-permissions';

/** Event log for background task outcomes; work is followed in its owning workflow. */
export const BACKGROUND_ACTIVITY_PATH = '/activity?source=events';

/** Settings section (on the Diagnostics tab) that hosts Storage (global admins). */
export const STORAGE_PATH = '/server?tab=diagnostics&part=storage';

/** Missions tab that hosts the Black Box (its own Entries, Fingerprints, ... sections live in `?bbtab=`). */
export const BLACKBOX_PATH = '/missions?tab=blackbox';

/** Query parameter of the Black Box tab's inner sections (the Missions hub owns `?tab=`). */
export const BLACKBOX_SECTION_PARAM = 'bbtab';

/**
 * Link to the Black Box tab of the Missions page, optionally on one section (entries, fingerprints, hotspots,
 * recovery, retention) with Entries filters such as `fingerprint`, `path` or `vesselId`.
 */
export function blackBoxHref(section?: string | null, filters: Record<string, string | null | undefined> = {}): string {
  const params = new URLSearchParams({ tab: 'blackbox' });
  if (section) params.set(BLACKBOX_SECTION_PARAM, section);
  for (const [key, value] of Object.entries(filters)) {
    if (value && key !== 'tab' && key !== BLACKBOX_SECTION_PARAM) params.set(key, value);
  }
  return `/missions?${params.toString()}`;
}

/** Link to the CLI Tool Permissions section of Settings, Security, optionally at one request or on the Rules section. */
export function cliPermissionsHref(options: { requestId?: string | null; section?: 'requests' | 'rules' } = {}): string {
  return settingsHref('cli-permissions', { section: options.section, request: options.requestId });
}

/** The document that lists every page, its address, and where the addresses of older versions went. */
export const NAVIGATION_MAP_URL = 'https://github.com/jchristn/Armada/blob/main/docs/DASHBOARD_NAVIGATION.md';
