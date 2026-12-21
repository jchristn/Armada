/**
 * Links to places that are tabs of a hub, written the way the dashboard writes them (lib/navTargets): CLI Tool
 * Permissions is a tab of Settings, the Black Box of Missions, and Employees of Organization. Planning happens in a
 * conversation since 2.0.0 (conversationHref).
 */

type Params = Record<string, string | string[] | null | undefined>;

/** The executives: where a new conversation starts. */
export const EXECUTIVES_PATH = '/executives';

/** The Activity source that lists background jobs. */
export const JOBS_PATH = '/activity?source=jobs';

/** The Organization tab that lists the employees. */
export const EMPLOYEES_PATH = '/organization?tab=employees';

/** The page of one employee, by its id. */
export function employeePath(id: string): string {
  return `/employees/${encodeURIComponent(id)}`;
}

function first(value: string | string[] | null | undefined): string | undefined {
  const v = Array.isArray(value) ? value[0] : value;
  return v ? v : undefined;
}

function build(path: string, head: Record<string, string>, rest: Params, skip: string[]): string {
  const pairs: [string, string][] = Object.entries(head);
  for (const [key, value] of Object.entries(rest)) {
    if (skip.includes(key) || key in head) continue;
    const v = first(value);
    if (v !== undefined) pairs.push([key, v]);
  }
  // encodeURIComponent, not URLSearchParams: a space must travel as %20 (the router does not read '+' as a space).
  return `${path}?${pairs.map(([key, v]) => `${encodeURIComponent(key)}=${encodeURIComponent(v)}`).join('&')}`;
}

/** Link to the CLI Tool Permissions section of Settings, Security, optionally at one request or on a sub-section (requests | rules). */
export function cliPermissionsHref(options: { requestId?: string | null; section?: 'requests' | 'rules' } = {}): string {
  const head: Record<string, string> = { tab: 'security', part: 'cli-permissions' };
  if (options.section) head.section = options.section;
  if (options.requestId) head.request = options.requestId;
  return build('/server', head, {}, []);
}

/** Link to one conversation, optionally with a draft for its composer (`prompt`) and other query parameters. */
export function conversationHref(conversationId: string, extra: Params = {}): string {
  const path = `/conversations/${encodeURIComponent(conversationId)}`;
  const hasExtra = Object.values(extra).some((value) => first(value) !== undefined);
  return hasExtra ? build(path, {}, extra, []) : path;
}

/** The page of one standing order, as the server links to it. */
export function standingOrderPath(id: string): string {
  return `/standing-orders/${encodeURIComponent(id)}`;
}

/** One wake of a standing order: why it started, and what came of it. */
export function wakePath(id: string): string {
  return `/wakes/${encodeURIComponent(id)}`;
}

/** The briefs and reports of an executive, or with `reportId` one of them as a page (what the push of a brief opens). */
export function reportsPath(employeeId: string, reportId?: string | null): string {
  return build(`/executives/${encodeURIComponent(employeeId)}`, { tab: 'reports' }, { report: reportId }, []);
}

/** One artifact in its viewer. */
export function artifactPath(id: string): string {
  return `/artifacts/${encodeURIComponent(id)}`;
}
